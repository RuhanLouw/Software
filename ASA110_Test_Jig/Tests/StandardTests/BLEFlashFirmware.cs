using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.Constants;
using Core.Repositories;
using MathNet.Numerics.RootFinding;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;


//WARNING THIS USES PROGRAM.PY
//WARNING ENSURe THAT THE PROGRAM.PY DO HAVe THE CORRECT BIN FILE ON IT

//after programming this should b scanned for to verify      Done Programming

//Wait for RUBEN 2026/02/16

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BLEFlashFirmware
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<BLEFlashFirmware> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public BLEFlashFirmware(
            TestJigRepository repo,
            ILogger<BLEFlashFirmware> logger,
            GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

       public async Task<TestResultDTO> bLEFlashFirmware(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@Start Of BLE Flash Firmware @@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                _logger.LogInformation("Starting BLE firmware flash process...");

                var pythonCmd = "python3";
                var args = "/home/testjig/svr-test-jig/program.py --r -p";

                var result = await Cli.Wrap(pythonCmd)
                    .WithArguments(args)
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                _logger.LogInformation("BLE Flash StdOut: {Output}", result.StandardOutput);
                _logger.LogInformation("BLE Flash StdErr: {Error}", result.StandardError);

                if (result.ExitCode != 0)
                {
                    _logger.LogInformation(
                        "program.py exited with code {ExitCode}. Error: {Error}",
                        result.ExitCode,
                        result.StandardError);

                    test.Result = $"Python error: {result.StandardError}";
                    test.TestStatus = TestStatus.Failed;

                    await SaveFaliedTest(testID, "BLE firmware flash failed");
                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }

                string flashOutput = result.StandardOutput.Trim();

                // 🔍 Look for "Done Programming"
                var doneRegex = new Regex(@"Done\s+Programming", RegexOptions.IgnoreCase);
                var match = doneRegex.Match(flashOutput);

                if (!match.Success)
                {
                    _logger.LogInformation(
                        "Firmware flash did NOT complete successfully. Output: {Output}",
                        flashOutput);

                    test.Result = "BLE firmware flash did not complete successfully.";
                    test.TestStatus = TestStatus.Failed;

                    await SaveFaliedTest(testID, "BLE firmware flash did not complete");
                }
                else
                {
                    _logger.LogInformation("BLE firmware flash completed successfully.");

                    test.Result = "BLE firmware flashed successfully";
                    test.TestStatus = TestStatus.Passed;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while flashing BLE firmware.");

                test.Result = $"Exception: {ex.Message}";
                test.TestStatus = TestStatus.Failed;

                await SaveFaliedTest(testID, "Exception during BLE firmware flash");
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
    }
}

