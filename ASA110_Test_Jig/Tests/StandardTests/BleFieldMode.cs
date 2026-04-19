using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
using CliBle = CliWrap.Cli;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BleFieldMode
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<BleFieldMode> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;

        public BleFieldMode(
            TestJigRepository repo,
            ILogger<BleFieldMode> logger,
            IOptions<JSONConfiguration> jsonConfiguration,
            GPIOOrchestrator gpioOrchestrator,
            STLinkHelper stlinkHelper)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
            _jsonConfiguration = jsonConfiguration.Value;
            _stlinkHelper = stlinkHelper;
        }

        public async Task<TestResultDTO> bleFieldMode(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@Start Of BLE Field Mode @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                _logger.LogInformation("Starting BLE Field Mode process...");

                var pythonCmd = "python3";
                var args = "/home/testjig/svr-test-jig/program.py -r -t6";
                bool completed = false;
                var retryCnt = 0;

                while (!completed && (retryCnt < 3))
                {
                    if (retryCnt > 0)
                    {
                        args = "/home/testjig/svr-test-jig/program.py -r -t7";
                        Thread.Sleep(500);
                    }

                    _logger.LogInformation("{retryCnt}. BLE field mode command: {arg}", retryCnt, args);

                    var modeResult = await CliBle.Wrap(pythonCmd)
                        .WithArguments(args)
                        .WithValidation(CommandResultValidation.None)
                        .ExecuteBufferedAsync();
                    
                    string rawOutput = modeResult.StandardOutput ?? string.Empty;
                    _logger.LogInformation("Raw hibernate output: {Output}", rawOutput);

                    if (modeResult.ExitCode != 0)
                    {
                        _logger.LogInformation(
                            "program.py exited with code {ExitCode}. Error: {Error}",
                            modeResult.ExitCode,
                            modeResult.StandardError);

                        test.Result = $"Python error: {modeResult.StandardError}";
                        test.TestStatus = TestStatus.Failed;

                        await SaveFaliedTest(testID, "BLE Field Mode script failed");
                        await _repo.UpdateTestResult(newtestResults);

                        // re-flash test firmware to allow a re-test
                        await FlashTestFirmware();

                        return test;
                    }

                    // Extract response
                    var modeMatch = System.Text.RegularExpressions.Regex.Match(
                        rawOutput,
                        "SUCCESS: Sigfox ID="
                    );


                    if (!modeMatch.Success)
                    {
                        _logger.LogInformation("{count}. BLE Field Mode did NOT complete successfully.", retryCnt);
                        completed = false;
                        retryCnt++;
                    }
                    else
                    {
                        var modeSerialRegex = new Regex(@"\b[a-fA-F0-9]{8}\b");
                        var modeSerialMatch = modeSerialRegex.Match(rawOutput);
                        _logger.LogInformation("BLE Field Mode completed successfully: {id}", modeSerialMatch.Value);
                        completed = true;
                    }
                }

                if (!completed)
                {
                    test.Result = "BLE Field Mode did not complete successfully.";
                    test.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "BLE Field Mode Error");
                }
                else
                {
                    test.Result = "BLE Field Mode Enabled";
                    test.TestStatus = TestStatus.Passed;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while entering BLE field mode.");
                test.Result = $"BLE field mode Exception: {ex.Message}";
                test.TestStatus = TestStatus.Failed;
                await SaveFaliedTest(testID, "Exception entering BLE field mode");
            }

            // re-flash test firmware to allow a re-test
            if (test.TestStatus == TestStatus.Failed)
            {
                await FlashTestFirmware();
            }

            await _repo.UpdateTestResult(newtestResults);
            return test;
        }

        private async Task SaveFaliedTest(Guid testId, string _failReason)
        {
            var test = await _repo.GetTestById(testId);

            test.TestResult = _failReason;
            test.PassedTests = false;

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

