using ASA110_Test_Jig.Orchestrator_s;
using ASA110_Test_Jig.Tests.StandardTests;
using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Logging;
using System;
using System.Text.RegularExpressions;

//--read-key', action = 'store_true', help = "Read key")

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01ReadBtKey
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<DCS01ReadBtKey> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public DCS01ReadBtKey(TestJigRepository repo,
            ILogger<DCS01ReadBtKey> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dcs01ReadBtKey(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@Start Of Read Key @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("Start Read KEY");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                var pythonCmd = "python3";
                var args = "./program.py --read-key";

                var result = await Cli.Wrap(pythonCmd)
                    .WithArguments(args)
                    .WithWorkingDirectory("/home/testjig/TestJig/App")
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                _logger.LogInformation("program.py exit code {ExitCode}", result.ExitCode);
                _logger.LogInformation("StdOut: {Out}", result.StandardOutput);
                _logger.LogInformation("StdErr: {Err}", result.StandardError);

                if (result.ExitCode != 0)
                {
                    test.Result = $"Python error: {result.StandardError}";
                    test.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "program.py failed to read key");
                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }

                var output = result.StandardOutput.Trim();

                // try to extract a hex key (example lengths: 16/32/64 hex chars)
                var keyMatch = System.Text.RegularExpressions.Regex.Match(output, @"\b[0-9A-Fa-f]{16,128}\b");
                if (!keyMatch.Success)
                {
                    test.Result = "No valid key found in output.";
                    test.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "No key returned");
                }
                else
                {
                    var key = keyMatch.Value;
                    test.Result = key;
                    test.TestStatus = TestStatus.Passed;

                    // store the key into TestResults object (adjust property name)
                    newtestResults.DSC01ReadBtKey = key;
                }

                await _repo.UpdateTestResult(newtestResults);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while reading key");
                test.Result = $"Exception: {ex.Message}";
                test.TestStatus = TestStatus.Failed;
                await _repo.UpdateTestResult(newtestResults);
            }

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
