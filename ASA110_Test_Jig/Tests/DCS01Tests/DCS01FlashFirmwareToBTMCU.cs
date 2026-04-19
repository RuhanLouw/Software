using ASA110_Test_Jig.Orchestrator_s;
using ASA110_Test_Jig.Tests.StandardTests;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;

//NOTE - Ref comment code below
//All logins removed and logic retained

// 1 parser.add_argument('--clear-all-flash', action='store_true', help="Clear all flash before programming.")
// 2 "DCS01EnableDisableFlashFirmwareToBTMCU": true, //  "(new" "MiniTag",  "firmware",  "sudo" "./program.py",  "-p)": null,

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01FlashFirmwareToBTMCU
    {
        private readonly TestJigRepository _repo;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly ILogger<FlashFirmwareToDevice> _logger;

        public DCS01FlashFirmwareToBTMCU(
            ExternalRFSerialAdapter externalRFSerialAdapter,
            TestJigRepository repo,
            STLinkHelper stlinkHelper,
            IOptions<JSONConfiguration> jsonConfiguration,
            GPIOOrchestrator gpioOrchestrator,
            ILogger<FlashFirmwareToDevice> logger)
        {
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _repo = repo;
            _stlinkHelper = stlinkHelper;
            _jsonConfiguration = jsonConfiguration.Value;
            _gpioOrchestrator = gpioOrchestrator;
            _logger = logger;
        }

        public async Task<TestResultDTO> dcS01FlashFirmwareToBTMCU(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("******************************************************************************************************");
            _logger.LogInformation("**************************************  DCS01  Flash Firmware to Device***********************************");
            _logger.LogInformation("******************************************************************************************************");

            bool optionBytesSetFlag = false;
            bool isConnected = false;

           // oxo var newTestResult = await _repo.GetTestResultByTestId(testID);
            isConnected = await _stlinkHelper.IsConnectedAsync();

            if (!isConnected)
            {
                _logger.LogInformation("FlashDevice  *****DEVICE NOT CONNECTED*****************");
            }
            else
            {
                _logger.LogInformation("FlashDevice********DEVICE CONNECTED");
            }


            if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.DeviceFirmware, "0x08000000"))
            {
                _logger.LogInformation("Saved serial number: {Serial}", test.SerialNumber);

                // --- Temp/failed serial path ---
                if (test.SerialNumber.StartsWith("DEADBEE") || test.SerialNumber.StartsWith("F"))
                {
                    _stlinkHelper.GenerateTempSerialBinaryFile(test.SerialNumber, _jsonConfiguration.FilePaths.TempSerialNumberFile);

                    if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FilePaths.DeviceFirmware))
                    {
                        optionBytesSetFlag = await RetryCheckOptionBytesAsync();

                        if (!optionBytesSetFlag)
                        {
                            _logger.LogWarning("Option bytes not set correctly");
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Option bytes not set correctly";
                        }
                        else
                        {
                            _externalRFSerialAdapter.RestoreDeviceToFactoryDefaults();
                            Thread.Sleep(1500);
                            _gpioOrchestrator.ToggleExternalRFReset();

                            _logger.LogInformation("New firmware was written and option bytes set");
                            test.TestStatus = TestStatus.Passed;
                            test.Result = "New firmware was written and option bytes set";
                        }
                    }
                    else
                    {
                        _logger.LogInformation("Unable to rewrite serial number");
                        test.TestStatus = TestStatus.Failed;
                        test.Result = "Unable to rewrite serial number";
                    }
                }
                // --- Legitimate serial path ---
                else
                {
                    var configuration = _stlinkHelper.GenerateConfigurationData(0, 0);
                    _stlinkHelper.GenerateSerializationFile(test.SerialNumber, test.Pac, test.Key, configuration, _jsonConfiguration.FilePaths.TempSerialNumberFile);

                    if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                    {
                        optionBytesSetFlag = await RetryCheckOptionBytesAsync();

                        if (!optionBytesSetFlag)
                        {
                            _logger.LogWarning("Option bytes not set correctly");
                            test.TestStatus = TestStatus.Failed;
                            test.Result = "Option bytes not set correctly";
                        }
                        else
                        {
                            _externalRFSerialAdapter.RestoreDeviceToFactoryDefaults();
                            Thread.Sleep(1500);
                            _gpioOrchestrator.ToggleExternalRFReset();

                            _logger.LogInformation("New firmware was written and option bytes set");
                            test.TestStatus = TestStatus.Passed;
                            test.Result = "New firmware was written and option bytes set";
                        }
                    }
                    else
                    {
                        _logger.LogInformation("Unable to rewrite serial number");
                        test.TestStatus = TestStatus.Failed;
                        test.Result = "Unable to rewrite serial number";
                    }
                }
            }
            else
            {
                _logger.LogInformation("Unable to write firmware to flash");
                test.TestStatus = TestStatus.Failed;
                test.Result = "Unable to write firmware to flash";
            }

         //oxo   await _repo.UpdateTestResult(newTestResult);
            return test;
        }

        /// <summary>
        /// Retries up to 3 times to power-cycle and check option bytes status.
        /// </summary>
        private async Task<bool> RetryCheckOptionBytesAsync()
        {
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    //oxo                    
                    // _gpioOrchestrator.ToggleInternalUSBPower();
                    _logger.LogInformation("RetryCheckOptionBytesAsync  *****RetryCheckOptionBytesAsync****DisconnectSTLink");
                    _ = _stlinkHelper.DisconnectStLinkAsync();

                    _logger.LogInformation("RetryCheckOptionBytesAsync  *****RetryCheckOptionBytesAsync****ToggleExternalRFPower");
                    _gpioOrchestrator.ToggleExternalRFPower();
                    await Task.Delay(1500);

                    // commented out below - Simon  unnessary code - fixes Option byte error on jig

                    //_logger.LogInformation("FlashFirmwreToDevice  *****RetryCheckOptionBytesAsync****ToggleExternalRFReset");
                    //_gpioOrchestrator.ToggleExternalRFReset();
                    //Thread.Sleep(1500);

                    //_logger.LogInformation("FlashFirmwreToDevice  *****RetryCheckOptionBytesAsync****ToggleExternalRFReset");

                    /* bool isConnected = false;

                     isConnected = await _stlinkHelper.IsConnectedAsync();
                     if (!isConnected)
                     {
                         _logger.LogInformation("RetryCheckOptionBytesAsync  *****DEVICE NOT CONNECTED*****************");
                     }
                     else
                     {
                         _logger.LogInformation("RetryCheckOptionBytesAsync********DEVICE CONNECTED");
                     }

                     _logger.LogInformation("FlashFirmwreToDevice  *****RetryCheckOptionBytesAsync****ToggleExternalRFReset before OTP AT command");
                     _gpioOrchestrator.ToggleExternalRFReset();
                     await Task.Delay(3500);*/

                    var status = _externalRFSerialAdapter.GetOptionBytesSetStatus();
                    if (status.Equals("0"))
                    {
                        _logger.LogInformation("Attempt {Attempt}: Option bytes set", attempt, status);
                        return true;
                    }

                    _logger.LogWarning("Attempt {Attempt}: Option bytes not set (status={Status})", attempt, status);
                }
                catch (Exception ex)
                {
                    _logger.LogInformation(ex, "Attempt {Attempt}: Exception while checking option bytes", attempt);
                }
            }

            return false;
        }
    }
}
