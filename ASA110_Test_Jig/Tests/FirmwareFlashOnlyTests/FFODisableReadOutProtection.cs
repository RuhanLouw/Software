using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests
{
    public class FFODisableReadOutProtection
    {

        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly ILogger<FFODisableReadOutProtection> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public FFODisableReadOutProtection(IOptions<JSONConfiguration> jSONConfiguration, TestJigRepository repo, STLinkHelper stlinkHelper, ExternalRFSerialAdapter externalRFSerialAdapter, ILogger<FFODisableReadOutProtection> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _jsonConfiguration = jSONConfiguration.Value;
            _repo = repo;
            _stlinkHelper = stlinkHelper;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> DisableReadOutProtection(TestResultDTO test, Guid testID)
        {
            try
            {
                var newtestResults = await _repo.GetTestResultByTestId(testID);

                if (await _stlinkHelper.IsConnectedAsync())
                {
                    //Read and extract the serial number from OTP

                    if (File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
                    {
                        File.Delete(_jsonConfiguration.FilePaths.StLinkOutputFile);
                    }
                    await _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.OTPSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile);

                    if (!File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
                    {
                        throw new FileNotFoundException(_jsonConfiguration.FilePaths.StLinkOutputFile);
                    }

                    var deviceInfo = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile);
                    _logger.LogInformation($"Read serial number: {deviceInfo.SerialNumber}");

                    if (!await _stlinkHelper.IsConnectedAsync())
                    {
                        throw new Exception("Stlink is not connected");
                    }

                    _logger.LogInformation("Serial number found in OTP");

                    #region Serial number found in OTP
                    if (deviceInfo.SerialNumber.Equals($"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}"))
                    {
                        //Device has been serialized previously but has a temp serial number in its OTP
                        _logger.LogError("Temporary serial number found in OTP");
                        test.Result = "Temporary serial number found in OTP please contact Amber IoT";
                        test.TestStatus = TestStatus.Failed;
                    }
                    else if (deviceInfo.SerialNumber.StartsWith($"F{_jsonConfiguration.JigConfiguration.JigNumber}"))
                    {
                        //Device was serialized with a failed serial number
                        _logger.LogError("Failed serial number found in OTP");
                        test.Result = "Failed serial number found in OTP please contact Amber IoT";
                        test.TestStatus = TestStatus.Failed;
                    }
                    else
                    {
                        //Serial number found in OTP
                        test.SerialNumber = deviceInfo.SerialNumber;
                        test.Pac = deviceInfo.Pac;
                        test.Key = deviceInfo.Key;

                        await writeRealSerialNumberToDatabase(newtestResults.TestId, deviceInfo);

                        //Attempt to login and enter production mode
                        for (int i = 0; i < 3; i++)
                        {
                            try
                            {
                                //Ek weet die is 'n shitty manier om die te doen maar party versions van firmware het die reset en power cycle nodig, Johan moenie hierdie verander nie!
                                _gpioOrchestrator.ToggleExternalRFPower();
                                Thread.Sleep(1500);
                                _gpioOrchestrator.ToggleExternalRFReset();
                                if (UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter))
                                {
                                    if (_externalRFSerialAdapter.GetReadoutProtectionValue().Equals("0"))
                                    {
                                        _logger.LogInformation("Read out protection is disabled erasing flash");
                                        await _stlinkHelper.EraseFlashAsync();
                                        _gpioOrchestrator.ToggleExternalRFPower();
                                    }
                                    else
                                    {
                                        _logger.LogInformation("Disable read out protection");
                                        _externalRFSerialAdapter.DisableReadOutProtection();
                                        //Wait for the device to finish erasing its flash
                                        Thread.Sleep(1000);

                                        //Reset the unit under test and internal usb power to reset the stlink
                                        _gpioOrchestrator.ToggleInternalUSBPower();
                                        _gpioOrchestrator.ToggleExternalRFPower();
                                    }


                                    _logger.LogInformation("Read out protection disabled and device erased");
                                    test.Result = $"{deviceInfo.SerialNumber}";
                                    test.TestStatus = TestStatus.Passed;
                                    break;
                                }
                                else
                                {
                                    _logger.LogInformation("Unable to enter production mode and disable read out protection");
                                    test.Result = $"Serial number found in OTP. Unable to enter production mode {deviceInfo.SerialNumber}";
                                    test.TestStatus = TestStatus.Failed;
                                }
                            }
                            catch (Exception ex)
                            {
                                //No firmware is on the device so a timeout exception occurs
                                _logger.LogError(ex.ToString());
                                if (await _stlinkHelper.EraseFlashAsync())
                                {
                                    _logger.LogInformation("Read out protection was not enabled and device has been erased");
                                    test.Result = $"{deviceInfo.SerialNumber} Read out protection was not enabled and flash erased";
                                    test.TestStatus = TestStatus.Passed;
                                }
                                else
                                {
                                    _logger.LogError("Unable to disable read out protection");
                                    test.Result = "Unable to disable read out protection";
                                    test.TestStatus = TestStatus.Failed;
                                }
                            }
                        }
                    }
                    #endregion
                }
                else
                {
                    _logger.LogError("Device not connected to st link");
                    test.Result = "St link cannot find the device";
                    test.TestStatus = TestStatus.Failed;
                }

                await _repo.UpdateTestResult(newtestResults);
                return test;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.ToString());
                test.Result = "Exception thrown";
                test.TestStatus = TestStatus.Failed;
                return test;
            }
        }

        private async Task writeFailedSerialNumberToDatabase(Guid testID, string failedSerialNumber)
        {
            var test = await _repo.GetTestById(testID);
            test.FailedSerialNumber = failedSerialNumber;

            await _repo.UpdateTest(test);
        }

        private async Task writeRealSerialNumberToDatabase(Guid testID, DeviceInformation deviceInfo)
        {
            var test = await _repo.GetTestById(testID);
            test.SerialNumber = deviceInfo.SerialNumber;
            test.Key = deviceInfo.Key;
            test.Pac = deviceInfo.Pac;

            await _repo.UpdateTest(test);
        }
    }
}
