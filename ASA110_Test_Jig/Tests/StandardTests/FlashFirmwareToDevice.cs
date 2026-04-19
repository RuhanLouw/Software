//SFXFlashFirWare


using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class FlashFirmwareToDevice
    {
        private readonly TestJigRepository _repo;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly ILogger<FlashFirmwareToDevice> _logger;

        public FlashFirmwareToDevice(ExternalRFSerialAdapter externalRFSerialAdapter, TestJigRepository repo, STLinkHelper stlinkHelper, IOptions<JSONConfiguration> jsonConfiguration, GPIOOrchestrator gpioOrchestrator, ILogger<FlashFirmwareToDevice> logger)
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
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@ Flash Firmware to Device @@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newTestResult = await _repo.GetTestResultByTestId(testID);

            /*_gpioOrchestrator.ToggleExternalRFReset();
            string versionPre = _externalRFSerialAdapter.GetFirmwareVersion();
            _logger.LogInformation("Test Firmware Version: {SFXFirmwareVersion}", versionPre);*/
            _logger.LogInformation("Saved serial number: " + test.SerialNumber);

            // Ensure that MCU is awake and can be connected to
            _gpioOrchestrator.DisableStLink();
            Thread.Sleep(1000);
            _gpioOrchestrator.EnableStLink();
            _gpioOrchestrator.ToggleExternalRFReset();
            Thread.Sleep(500);

            _logger.LogInformation("Loading FW Version: {Fw} @ {Add}", _jsonConfiguration.FilePaths.DeviceFirmware, _jsonConfiguration.FlashLocations.SVRBinProgrammAddress);

            if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.DeviceFirmware, _jsonConfiguration.FlashLocations.SVRBinProgrammAddress))
            {
                _logger.LogInformation("Firmware flashed to device: " + test.SerialNumber);

                //Power cycle the device
                _gpioOrchestrator.ToggleExternalRFPower();
                Thread.Sleep(500);

                //Firmware has been flashed
                
                {
                    // Blank credentials in NVM memory @0x0803f000 to allow firmware to correct missing temperature calibration data
                    if (await _stlinkHelper.EraseCredentialFlashAsync())
                    {
                        ChangeBaudRate(19200);

                        // Restore factory defaults
                        _gpioOrchestrator.ToggleExternalRFPower();
                        Thread.Sleep(1);
                        _externalRFSerialAdapter.RestoreDeviceToFactoryDefaults();

                        // Set sigfox radio power to 14 dBm
                        _gpioOrchestrator.ToggleExternalRFPower();
                        Thread.Sleep(1);
                        _externalRFSerialAdapter.SetSfxPowerLevels(14);

                        // Validate firmware version
                        _gpioOrchestrator.ToggleExternalRFPower();
                        Thread.Sleep(1);
                        var readFirmwareVersion = _externalRFSerialAdapter.GetFirmwareVersion();
                        _logger.LogError($"Firmware version read: {readFirmwareVersion}");

                        if (readFirmwareVersion != _jsonConfiguration.JigConfiguration.FirmwareVersion)
                        {
                            ChangeBaudRate(115200);
                            _logger.LogError("Firmware version validation failed");
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Firmware version validation failed";
                            await _repo.UpdateTestResult(newTestResult);
                            return test;
                        }
                        else
                        /*if (test.SerialNumber.StartsWith($"DEADBEE") || test.SerialNumber.StartsWith($"F"))
                        {
                            _logger.LogInformation("Invalid SFX serial #: " + test.SerialNumber);
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Invalid SFX serial #";
                        }
                        else*/
                        {
                            ChangeBaudRate(115200);
                            //Rewrite legitimate serial
                            /*var configuration = _stlinkHelper.GenerateConfigurationData(0, 0);

                            //Generate a new password based on the serial number
                            _stlinkHelper.GenerateSerializationFile(test.SerialNumber, test.Pac, test.Key, configuration, _jsonConfiguration.FilePaths.TempSerialNumberFile);

                            if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))*/
                            //{
                            _gpioOrchestrator.ToggleExternalRFReset();
                            Thread.Sleep(500);
                            _logger.LogInformation("New SFX firmware flashed");
                            test.TestStatus = TestStatus.Passed;
                            test.Result = $"New SFX firmware flashed: v{_jsonConfiguration.JigConfiguration.FirmwareVersion}";
                        }
                    }
                    //}
                    else
                    {
                        //Unable to rewrite serial number
                        _logger.LogError("Unable to rewrite SFX credentials");
                        test.TestStatus = TestStatus.Failed;
                        test.Result = "Unable to rewrite SFX credentials";
                    }

                }
            }
            else
            {
                //Unable to write firmware
                _logger.LogError("Unable to write SFX firmware to flash");
                test.TestStatus = TestStatus.Failed;
                test.Result = "Unable to write SFX firmware to flash";
            }

            await _repo.UpdateTestResult(newTestResult);
            return test;
        }

        private void ChangeBaudRate(int newBaud)
        {
            try
            {
                // 2. Change baud rate while the port is open
                _externalRFSerialAdapter.SetBaud(newBaud);

                // 3. IMPORTANT: Clear buffers to remove garbage data due to baud rate transition
                _externalRFSerialAdapter.FlushBuffer();
            }
            catch (Exception ex)
            {
                // Fallback for drivers that don't support live changes
                _externalRFSerialAdapter.Close();
                _externalRFSerialAdapter.SetBaud(newBaud);
                _externalRFSerialAdapter.Open();
            }
        }
    }
}

