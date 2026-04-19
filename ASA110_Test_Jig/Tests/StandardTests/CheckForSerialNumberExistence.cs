using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;
using RtlSdrManager.Types;
using System.Data.SqlTypes;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class CheckForSerialNumberExistence
    {

        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly ILogger<CheckForSerialNumberExistence> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public CheckForSerialNumberExistence(IOptions<JSONConfiguration> jSONConfiguration, TestJigRepository repo, STLinkHelper stlinkHelper, ExternalRFSerialAdapter externalRFSerialAdapter, ILogger<CheckForSerialNumberExistence> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _jsonConfiguration = jSONConfiguration.Value;
            _repo = repo;
            _stlinkHelper = stlinkHelper;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> CheckForSerialNumber(TestResultDTO test, Guid testID)
        {            
            _logger.LogInformation("*****************************************************************");
            _logger.LogInformation("****************CheckForSerialNumberExistence********************");
            _logger.LogInformation("*****************************************************************");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            for (int retry = 0; retry < 3; retry++)
            {
                _logger.LogInformation("SFX Serial check: {retry}", retry);
                try
                {
                    _gpioOrchestrator.EnableExternalRFPower();
                    _gpioOrchestrator.EnableStLink();
                    Thread.Sleep(500);

                    //for (int retry = 0; retry < 3; retry++)
                    {
                        newtestResults.SFXSerialNumber = _externalRFSerialAdapter.GetSerialNumber();
                        test.SerialNumber = newtestResults.SFXSerialNumber;

                        string inValidSerial1 = "DEADBEE";
                        string inValidSerial2 = "F";
                        string inValidSerial3 = "02222AD7";
                        bool serialCheckTemp = newtestResults.SFXSerialNumber.Contains(inValidSerial1);
                        bool serialCheckFail = newtestResults.SFXSerialNumber.StartsWith(inValidSerial2);
                        bool serialCheckTest = newtestResults.SFXSerialNumber.Contains(inValidSerial3);
                        if (serialCheckTemp || serialCheckFail || serialCheckTest)
                        {
                            _logger.LogInformation("{retry}. Invalid SFX Serial: {SFXSerialNumber}", retry, newtestResults.SFXSerialNumber);
                            test.Result = "Invalid SFX Serial";
                            test.TestStatus = TestStatus.Failed;
                            await _repo.UpdateTestResult(newtestResults);
                            return test;
                        }
                    }

                    _logger.LogInformation("SFX Serial: {SFXSerialNumber}", newtestResults.SFXSerialNumber);
                    test.Result = $"{newtestResults.SFXSerialNumber}";
                    test.TestStatus = TestStatus.Passed;
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex.ToString());
                    test.Result = $"SFX serial number read failed: {ex.Message}";
                    test.TestStatus = TestStatus.Failed;

                    if (ex.Message.Contains("The port is closed"))
                    {
                        _gpioOrchestrator.DisableExternalRFUnitPower();
                        _gpioOrchestrator.DisableStLink();
                        Thread.Sleep(300);
                        _gpioOrchestrator.ToggleInternalUSBPower();
                        Thread.Sleep(300);
                        _gpioOrchestrator.EnableStLink();
                        _gpioOrchestrator.EnableExternalRFPower();
                        _logger.LogInformation("Toggle Internal USB Power due to closed serial port");
                        Thread.Sleep(300);
                    }
                    
                    // Ensure that test firmware is loaded
                    if (retry == 0)
                    {
                        _logger.LogInformation("Re-flash test firmware due to failed serial comms");
                        await FlashTestFirmware();
                        _gpioOrchestrator.ToggleExternalRFPower();
                        Thread.Sleep(300);
                    }
                    //return test;
                }
            }

            await _repo.UpdateTestResult(newtestResults);
            return test;
        }

        private async Task<bool> RewriteSerialNumber(string serialNo)
        {
            try
            {
                await _stlinkHelper.WriteFailedSerialNumber(serialNo);
                return true;
            }
            catch
            {
                _logger.LogError("Unable to rewrite serial number");
                return false;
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
        private async Task FlashTestFirmware()
        {
            // Ensure that MCU is awake and can be connected to
            _gpioOrchestrator.DisableStLink();
            Thread.Sleep(1000);
            _gpioOrchestrator.EnableStLink();
            _gpioOrchestrator.ToggleExternalRFReset();
            Thread.Sleep(500);

            _logger.LogInformation("Reloading test FW: {Fw} @ {Add}", _jsonConfiguration.FilePaths.TestFirmware, _jsonConfiguration.FlashLocations.SVRBinProgrammAddress);

            if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TestFirmware, _jsonConfiguration.FlashLocations.SVRBinProgrammAddress))
            {
                _logger.LogInformation("Test Firmware flashed to device");
            }
            else
            {
                _logger.LogInformation("Test Firmware flash failed!");
            }
        }
    }


}

