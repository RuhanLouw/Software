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
    public class FFOFlashFirmwareToDevice
    {
        private readonly TestJigRepository _repo;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly ILogger<FFOFlashFirmwareToDevice> _logger;

        public FFOFlashFirmwareToDevice(ExternalRFSerialAdapter externalRFSerialAdapter, TestJigRepository repo, STLinkHelper stlinkHelper, IOptions<JSONConfiguration> jsonConfiguration, GPIOOrchestrator gpioOrchestrator, ILogger<FFOFlashFirmwareToDevice> logger)
        {
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _repo = repo;
            _stlinkHelper = stlinkHelper;
            _jsonConfiguration = jsonConfiguration.Value;
            _gpioOrchestrator = gpioOrchestrator;
            _logger = logger;
        }

        public async Task<TestResultDTO> FlashDevice(TestResultDTO test, Guid testID)
        {
            bool OptionBytesSetFlag = false;
            bool ProductionModeFlag = false;

            //Power cycle the device
            _gpioOrchestrator.ToggleExternalRFPower();
            var newTestResult = await _repo.GetTestResultByTestId(testID);

            string password = PasswordProvider.GeneratePassword(test.SerialNumber);

            if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.DeviceFirmware, "0x08000000"))
            {
                _logger.LogInformation("Firmware has been written to flash, login will now be attempted");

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
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Exception occurred while attempting to login");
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

