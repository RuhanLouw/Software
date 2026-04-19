using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Exceptions;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class AssignSerialNumber
    {
        //Set to false to prevent serial number from being written to otp
        private const bool SetProductionMode = true;
        private readonly ILogger<AssignSerialNumber> _logger;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly STLinkHelper _stlinkHelper;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public AssignSerialNumber(TestJigRepository repo, IOptions<JSONConfiguration> options, STLinkHelper stlinkHelper, ExternalRFSerialAdapter externalRFSerialAdapter, ILogger<AssignSerialNumber> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _jsonConfiguration = options.Value;
            _stlinkHelper = stlinkHelper;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> AssignSerial(TestResultDTO test, Guid testID)
        {
            SharedStates.SerializedTestRunning = true;
            var newTest = await _repo.GetTestById(testID);
            var newtestResults = await _repo.GetTestResultByTestId(testID);
            var testInfo = await _repo.GetTestById(testID);

            if (test.SerialNumber.StartsWith($"DEADBEE") || test.SerialNumber.StartsWith($"F") || test.SerialNumber.Equals(DefaultValues.DefaultSerialNumber))
            {
                _logger.LogInformation("Assign new serial number");

                // Old behavior retained for traceability:
                // the code fetched two "next" rows, then wrote one key to the unit and a different key to the DB.
                // var newSerialNumber = await _repo.GetNextSerialNumber();
                // var newKeyNumber = await _repo.GetNextSerialNumber();
                var newSerialNumber = await _repo.GetNextSerialNumberOrNull();

                if (newSerialNumber == null)
                {
                    SharedStates.SerializedTestRunning = false;
                    //No more serial numbers are available
                    test.Result = "No more serial numbers available";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }

                //Device has not been serialized previously
                newSerialNumber.SerialNumberFetched = true;
                await _repo.UpdateSerialNumber(newSerialNumber);

                var configurationData = _stlinkHelper.GenerateConfigurationData(newtestResults.RFFrequencyCorrection, newtestResults.RFRSSICorrection);

                _stlinkHelper.GenerateSerializationFile(newSerialNumber.SerialNo, newSerialNumber.Pac, newSerialNumber.Key, configurationData, _jsonConfiguration.FilePaths.SerilizeDeviceFile);

                // Old behavior retained for traceability:
                // if (!_stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.SerilizeDeviceFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress).Result)
                if (!await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.SerilizeDeviceFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                {
                    //Unable to write serial number to flash
                    test.Result = "Error occured while writing serial number to flash";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }

                testInfo.SerialNumber = newSerialNumber.SerialNo;
                testInfo.Pac = newSerialNumber.Pac;
                // Old behavior retained for traceability:
                // testInfo.Key = newKeyNumber.Key;
                testInfo.Key = newSerialNumber.Key;

                try
                {
                    _gpioOrchestrator.ToggleExternalRFReset();
                    if (UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(newSerialNumber.SerialNo), _externalRFSerialAdapter))
                    {
                        _externalRFSerialAdapter.SetProductionModeStatus();

                        //Power cycle the device
                        _gpioOrchestrator.ToggleExternalRFPower();

                        //Wait for the device to finish booting up
                        Thread.Sleep(1500);
                        _gpioOrchestrator.ToggleExternalRFReset();

                        if (File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
                        {
                            File.Delete(_jsonConfiguration.FilePaths.StLinkOutputFile);
                        }

                        // Old behavior retained for traceability:
                        // _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.OTPSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile).Wait();
                        await _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.OTPSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile);

                        if (!File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
                        {
                            throw new FileNotFoundException(_jsonConfiguration.FilePaths.StLinkOutputFile);
                        }

                        var readSerial = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile).SerialNumber;

                        if (readSerial.Equals(newSerialNumber.SerialNo))
                        {
                            //Successfully written the serial number to OTP and verified it has been written there
                            testInfo.SerialNumber = newSerialNumber.SerialNo;
                            testInfo.Pac = newSerialNumber.Pac;
                            testInfo.Key = newSerialNumber.Key;
                            await _repo.UpdateTest(testInfo);

                            newSerialNumber.SerialNumberWrittenToOTP = true;
                            await _repo.UpdateSerialNumber(newSerialNumber);

                            //Power cycle the device
                            //_gpioOrchestrator.ToggleExternalRFPower();
                            //Thread.Sleep(2000);
                            _gpioOrchestrator.ToggleExternalRFReset();
                            if (UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(newSerialNumber.SerialNo), _externalRFSerialAdapter))
                            {
                                _externalRFSerialAdapter.EnableReadOutProtection();

                                SharedStates.SerializedTestRunning = false;
                                test.Result = $"Serial number written to OTP: {newSerialNumber.SerialNo} and read out protection enabled";
                                test.TestStatus = TestStatus.Passed;
                                return test;
                            }
                            else
                            {
                                SharedStates.SerializedTestRunning = false;
                                //Unable to enter production mode
                                test.Result = "Unable to set read out protection, device not logged in";
                                test.TestStatus = TestStatus.Failed;
                                return test;
                            }
                        }
                        else
                        {
                            SharedStates.SerializedTestRunning = false;
                            test.Result = $"Serial number written to flash: {newSerialNumber.SerialNo} and retrieved serial number from OTP :{readSerial} do not match";
                            test.TestStatus = TestStatus.Failed;
                            return test;
                        }
                    }
                    else
                    {
                        SharedStates.SerializedTestRunning = false;
                        //Unable to enter production mode
                        test.Result = "Unable to set production mode status serial number will remain in flash, device not logged in";
                        test.TestStatus = TestStatus.Failed;
                        return test;
                    }
                }
                catch (DeviceNotLoggedInException)
                {
                    SharedStates.SerializedTestRunning = false;
                    //Unable to enter production mode
                    test.Result = "Unable to set production mode status serial number will remain in flash, device not logged in";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }
                catch (Exception ex)
                {
                    SharedStates.SerializedTestRunning = false;
                    _logger.LogCritical($"Serialization error: {ex.ToString()}");

                    //Unable to set production mode status
                    test.Result = "An unknown error occurred";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }
            }
            else
            {
                //Serial number found in otp copy to flash
                _logger.LogInformation("Copy serial number from OTP to flash");
                try
                {
                    var configuration = _stlinkHelper.GenerateConfigurationData(newtestResults.RFFrequencyCorrection, newtestResults.RFRSSICorrection);

                    if (File.Exists(_jsonConfiguration.FilePaths.SerilizeDeviceFile))
                    {
                        File.Delete(_jsonConfiguration.FilePaths.SerilizeDeviceFile);
                    }

                    _stlinkHelper.GenerateSerializationFile(test.SerialNumber, test.Pac, test.Key, configuration, _jsonConfiguration.FilePaths.SerilizeDeviceFile);


                    // Old behavior retained for traceability:
                    // if (_stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.SerilizeDeviceFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress).Result)
                    if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.SerilizeDeviceFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                    {
                        //Serial number copied to flash. Read the serial number back to verify it was the correct one written
                        if (File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
                        {
                            File.Delete(_jsonConfiguration.FilePaths.StLinkOutputFile);
                        }

                        // Old behavior retained for traceability:
                        // _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.FlashSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile).Wait();
                        await _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.FlashSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile);
                        var readSerial = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile).SerialNumber;

                        if (readSerial.Equals(test.SerialNumber))
                        {
                            _gpioOrchestrator.ToggleExternalRFReset();
                            if (UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter))
                            {
                                //Serial number in flash matches the one in OTP. Enable read out protection
                                _externalRFSerialAdapter.SetProductionModeStatus();
                                _externalRFSerialAdapter.EnableReadOutProtection();

                                var existingSerialNo = await _repo.GetSerialNumber(test.SerialNumber);

                                if (existingSerialNo != null)
                                {
                                    existingSerialNo.SerialNumberFetched = true;
                                    existingSerialNo.SerialNumberWrittenToOTP = true;

                                    await _repo.UpdateSerialNumber(existingSerialNo);
                                }

                                SharedStates.SerializedTestRunning = false;
                                test.Result = "Serial number in flash matches the serial number in otp";
                                test.TestStatus = TestStatus.Passed;
                                return test;
                            }
                            else
                            {
                                SharedStates.SerializedTestRunning = false;
                                //Unable to enter production mode
                                test.Result = "Unable to set production mode status, device not logged in";
                                test.TestStatus = TestStatus.Failed;
                                return test;
                            }
                        }
                        else
                        {
                            SharedStates.SerializedTestRunning = false;
                            //Serial number in flash does not match the one in OTP
                            test.Result = "Serial number in flash does not match the serial number in otp";
                            test.TestStatus = TestStatus.Failed;
                            return test;
                        }
                    }
                    else
                    {
                        SharedStates.SerializedTestRunning = false;
                        //Unable to write file to the flash
                        test.Result = "Unable to copy serial number to flash from otp";
                        test.TestStatus = TestStatus.Failed;
                        return test;
                    }
                }
                catch (DeviceNotLoggedInException)
                {
                    SharedStates.SerializedTestRunning = false;
                    //Unable to enter production mode
                    test.Result = "Unable send command, device not logged in";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }
            }
        }
    }
}
