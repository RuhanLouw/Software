using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Text.RegularExpressions;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BleFirmWareBuild
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly ILogger<BleFirmWareBuild> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;


        public BleFirmWareBuild(
            TestJigRepository repo,
            IOptions<JSONConfiguration> jSONConfiguration,
            ILogger<BleFirmWareBuild> logger,
            GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _jsonConfiguration = jSONConfiguration.Value;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> ReadBleFirmwareBuild(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ Starting BLE Firmware Build Read test for Test ID {TestID}", testID);
            _logger.LogInformation("────────────────────────────────────────────────────────────");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            _gpioOrchestrator.EnableExternalRFPower();
            _gpioOrchestrator.ToggleExternalRFPower();
            Thread.Sleep(1000);
            _gpioOrchestrator.EnableStLink();

            //try
            //{
            _logger.LogInformation("Starting Bluetooth firmware flash process...");
                var pythonCmd = "python3"; // or "python" depending on your environment

                //// **************** 1. Program MiniTag Firmware ********************
                ///
                var argsP = "/home/testjig/svr-test-jig/program.py -p --image-filename /home/testjig/svr-test-jig/FactoryTestPlusDriveWell.elf --clear-all-flash";
                _logger.LogInformation("BLE flash command: {arg}", argsP);
                var resultP = await Cli.Wrap(pythonCmd)
                   .WithArguments(argsP)
                   .WithValidation(CommandResultValidation.None)
                   .ExecuteBufferedAsync();

                string rawOutput = resultP.StandardOutput ?? string.Empty;
                _logger.LogInformation("Raw flash output: {Output}", rawOutput);
    
                var matchP = System.Text.RegularExpressions.Regex.Match(
                    rawOutput,
                    "Done programming."
                );

                string flashOutput = matchP.Success ? matchP.Value : null;

                if (string.IsNullOrWhiteSpace(flashOutput))
                {
                    _logger.LogInformation("BLE firmware flash failed: {Output}", flashOutput);
                    test.Result = "BLE firmware flash failed";
                    test.TestStatus = TestStatus.Failed;
                    await _repo.UpdateTestResult(newtestResults);
                    await SaveFaliedTest(testID, "BLE firmware flash failed");
                    return test;
                }
                else
                {
                    _logger.LogInformation("BLE firmware flash: {Output}", flashOutput);
                }

            //// **************** 2. Read Build Version ********************    

            _gpioOrchestrator.EnableExternalRFPower();
            _gpioOrchestrator.ToggleExternalRFPower();
            Thread.Sleep(1000);
            _gpioOrchestrator.EnableStLink();

            try 
                {
                    Thread.Sleep(1000);
                    _logger.LogInformation("Starting Bluetooth build extraction process...");

                    var argsB = "/home/testjig/svr-test-jig/program.py -r -t1";

                    var resultB = await Cli.Wrap(pythonCmd)
                        .WithArguments(argsB)
                        .WithValidation(CommandResultValidation.None)
                        .ExecuteBufferedAsync();

                    string rawOutputB = resultB.StandardOutput ?? string.Empty;
                    _logger.LogInformation("Raw build output: {Output}", rawOutputB);

                    // Extract response
                    var matchB = System.Text.RegularExpressions.Regex.Match(
                        rawOutputB,
                        @"Slot1 Version:\s*([0-9]+\.[0-9]+b[0-9]+)"
                    );

                    string buildOutput = matchB.Success ? matchB.Value : null;

                    if (string.IsNullOrWhiteSpace(buildOutput))
                    {
                        _logger.LogInformation("Extract BLE build failed: {Output}", buildOutput);
                        test.Result = "Extract BLE build failed";
                        test.TestStatus = TestStatus.Failed;
                        await _repo.UpdateTestResult(newtestResults);
                        await SaveFaliedTest(testID, "Extract BLE build failed");
                        return test;
                    }
                    else
                    {
                        string buildVersion = matchB.Groups[1].Value;
                        newtestResults.BleFirmWareBuild = buildVersion;
                        _logger.LogInformation("Build Version: {Version}", buildVersion);

                        if (buildVersion == _jsonConfiguration.JigConfiguration.BleBuildVersion)
                        {
                            test.Result = buildVersion;
                            test.TestStatus = TestStatus.Passed;
                        }
                        else
                        {
                            test.Result = "BLE Build Version mismatch";
                            test.TestStatus = TestStatus.Failed;
                            await SaveFaliedTest(testID, "BLE Build Version mismatch");
                            await _repo.UpdateTestResult(newtestResults);
                            return test;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "BLE firmware build read FAILED for Test ID {TestID}", testID);

                    test.TestStatus = TestStatus.Failed;
                    test.Result = $"BLE firmware build read failed: {ex.Message}";

                    await SaveFaliedTest(testID, ex.Message);
                }
            //}
            //catch (Exception ex)
            //{
            //    _logger.LogError(ex, "BLE firmware build read FAILED for Test ID {TestID}", testID);

            //    test.TestStatus = TestStatus.Failed;
            //    test.Result = $"BLE firmware flash failed: {ex.Message}";

            //    await SaveFaliedTest(testID, ex.Message);
            //}

            _logger.LogInformation("▶ Completed BLE Firmware Build Read test for Test ID {TestID}", testID);
            _logger.LogInformation("────────────────────────────────────────────────────────────");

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
    }
}
