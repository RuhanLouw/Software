using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;

//Read the SigFox serial Number from the device

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class SFXSerialNumber
    {
        private readonly TestJigRepository _repo;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly ILogger<SFXSerialNumber> _logger;

        public SFXSerialNumber(ExternalRFSerialAdapter externalRFSerialAdapter, 
            TestJigRepository repo, STLinkHelper stlinkHelper, 
            IOptions<JSONConfiguration> jsonConfiguration, 
            GPIOOrchestrator gpioOrchestrator, 
            ILogger<SFXSerialNumber> logger)
        {
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _repo = repo;
            _stlinkHelper = stlinkHelper;
            _jsonConfiguration = jsonConfiguration.Value;
            _gpioOrchestrator = gpioOrchestrator;
            _logger = logger;
        }
        public async Task<TestResultDTO> sFXSerialNumber(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@Read SigFox Serial Number @@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");


            bool OptionBytesSetFlag = false;
            bool ProductionModeFlag = false;

            var newTestResult = await _repo.GetTestResultByTestId(testID);

            string password = PasswordProvider.GeneratePassword(test.SerialNumber);

            if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.DeviceFirmware, "0x08000000"))
            {
                _logger.LogInformation("Saved serial number: " + test.SerialNumber);
                //Firmware has been flashed
                if (test.SerialNumber.StartsWith($"DEADBEE") || test.SerialNumber.StartsWith($"F"))
                {
                    //Rewrite temp or failed serial
                    _stlinkHelper.GenerateTempSerialBinaryFile(test.SerialNumber, _jsonConfiguration.FilePaths.TempSerialNumberFile);

                    if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                    {
                        //Implement a retry for login and to check if the option bytes have been set
                        for (int i = 0; i < 3; i++)
                        {
                            try
                            {
                                //Power cycle the device
                                _gpioOrchestrator.ToggleExternalRFPower();
                                Thread.Sleep(1500);
                                _gpioOrchestrator.ToggleExternalRFReset();
                                if (UUTLoginHelper.LoginAndEnterProductionMode(password, _externalRFSerialAdapter))
                                {
                                    ProductionModeFlag = true;
                                    if (_externalRFSerialAdapter.GetOptionBytesSetStatus().Equals("0"))
                                    {
                                        OptionBytesSetFlag = true;
                                        break;
                                    }
                                }
                                else
                                {
                                    //Because a retry is implemented the production mode status has to be checked each time to ensure the device is actually in production mode every time
                                    //and not just the first time
                                    ProductionModeFlag = false;
                                }
                            }
                            catch
                            {
                            }
                        }

                        if (ProductionModeFlag == false)
                        {
                            //Unable to enter production mode
                            _logger.LogError("Unable to enter production mode");
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Unable to enter production mode";
                        }
                        else if (OptionBytesSetFlag == false)
                        {
                            //The option bytes have not been set
                            _logger.LogInformation("Option bytes not set correctly");
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Option bytes not set correctly";
                        }
                        else
                        {
                            //New firmware has been written temp/failed serial number has been assigned and successfully logged into production mode
                            _externalRFSerialAdapter.RestoreDeviceToFactoryDefaults();

                            //Wait for the device to reset
                            Thread.Sleep(1500);
                            _gpioOrchestrator.ToggleExternalRFReset();

                            if (UUTLoginHelper.LoginAndEnterProductionMode(password, _externalRFSerialAdapter))
                            {
                                _logger.LogInformation("New firmware was written and device in production mode");
                                test.TestStatus = TestStatus.Passed;
                                test.Result = "New firmware was written and device in production mode";
                            }
                            else
                            {
                                _logger.LogInformation("Device not in production mode");
                                test.TestStatus = TestStatus.Failed;
                                test.Result = "Device not int production mode";
                            }
                        }
                    }
                    else
                    {
                        //Unable to rewrite serial number
                        _logger.LogError("Unable to rewrite serial number");
                        test.TestStatus = TestStatus.Failed;
                        test.Result = "Unable to rewrite serial number";
                    }
                }
                else
                {
                    //Rewrite legitimate serial
                    var configuration = _stlinkHelper.GenerateConfigurationData(0, 0);

                    //Generate a new password based on the serial number
                    _stlinkHelper.GenerateSerializationFile(test.SerialNumber, test.Pac, test.Key, configuration, _jsonConfiguration.FilePaths.TempSerialNumberFile);

                    if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            try
                            {
                                _gpioOrchestrator.ToggleExternalRFPower();
                                Thread.Sleep(1500);
                                _gpioOrchestrator.ToggleExternalRFReset();
                                if (UUTLoginHelper.LoginAndEnterProductionMode(password, _externalRFSerialAdapter))
                                {
                                    ProductionModeFlag = true;
                                    if (_externalRFSerialAdapter.GetOptionBytesSetStatus().Equals("0"))
                                    {
                                        OptionBytesSetFlag = true;
                                        break;
                                    }
                                }
                                else
                                {
                                    //Because a retry is implemented the production mode status has to be checked each time to ensure the device is actually in production mode every time
                                    //and not just the first time
                                    ProductionModeFlag = false;
                                }
                            }
                            catch { }
                        }

                        if (ProductionModeFlag == false)
                        {
                            //Unable to enter production mode
                            _logger.LogError("Unable to enter production mode");
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Unable to enter production mode";
                        }
                        else if (OptionBytesSetFlag == false)
                        {
                            //The option bytes have not been set
                            _logger.LogInformation("Option bytes not set correctly");
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Option bytes not set correctly";
                        }
                        else
                        {
                            //New firmware has been written temp/failed serial number has been assigned and successfully logged into production mode
                            _externalRFSerialAdapter.RestoreDeviceToFactoryDefaults();

                            //Wait for the device to reset
                            Thread.Sleep(1500);
                            _gpioOrchestrator.ToggleExternalRFReset();

                            if (UUTLoginHelper.LoginAndEnterProductionMode(password, _externalRFSerialAdapter))
                            {
                                _logger.LogInformation("New firmware was written and device in production mode");
                                test.TestStatus = TestStatus.Passed;
                                test.Result = "New firmware was written and device in production mode";
                            }
                            else
                            {
                                _logger.LogInformation("Device not in production mode");
                                test.TestStatus = TestStatus.Failed;
                                test.Result = "Device not int production mode";
                            }
                        }
                    }
                    else
                    {
                        //Unable to rewrite serial number
                        _logger.LogError("Unable to rewrite serial number");
                        test.TestStatus = TestStatus.Failed;
                        test.Result = "Unable to rewrite serial number";
                    }

                }
            }
            else
            {
                //Unable to write firmware
                _logger.LogError("Unable to write firmware to flash");
                test.TestStatus = TestStatus.Failed;
                test.Result = "Unable to write firmware to flash";
            }

            await _repo.UpdateTestResult(newTestResult);
            return test;
        }
    }
}

