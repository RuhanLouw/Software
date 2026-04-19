using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Logging;
using System;
using System.Text.RegularExpressions;

//Read Bluetooth Key Address
//--read-key', action = 'store_true', help = "Read key address")


namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class ReadBLEKey
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<ReadBLEKey> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public ReadBLEKey(TestJigRepository repo,
            ILogger<ReadBLEKey> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> readBLEKey(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@Start Of Read KEY ADDRESS @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            var newtestResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                _logger.LogInformation("Starting Bluetooth Key address read process...");

                var pythonCmd = "python3"; // or "python" depending on your environment

                //var args = "/home/testjig/TestJig/App/program.py --read-key";
                var args = "/home/testjig/svr-test-jig/program.py -r --read-key";
                //var args = "./program.py --read-key";

                var result = await Cli.Wrap(pythonCmd)
                    .WithArguments(args)
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();
                
                _logger.LogInformation($"Key Address Result   {result}   ", result.StandardOutput.Trim());


                if (result.ExitCode != 0)
                {
                    _logger.LogInformation("program.py exited with code {ExitCode}. Error: {Error}", result.ExitCode, result.StandardError);
                    test.Result = $"Python error: {result.StandardError}";
                    test.TestStatus = TestStatus.Failed;
                    await _repo.UpdateTestResult(newtestResults);
                    await SaveFaliedTest(testID, "Program.pf failed to execute");
                    return test;
                }

                string rawOutput = result.StandardOutput ?? string.Empty;
                _logger.LogInformation("Raw Key output: {Output}", rawOutput);

                // Extract 32-character hex key
                var match = System.Text.RegularExpressions.Regex.Match(
                    rawOutput,
                    @"\b[a-fA-F0-9]{32}\b"
                );

                string KeyOutput = match.Success ? match.Value : null;
                newtestResults.BleKey = KeyOutput;
                _logger.LogInformation("Extracted Key = {Key}", KeyOutput);


                if (string.IsNullOrWhiteSpace(KeyOutput))
                {
                    _logger.LogInformation("No valid Key found in output: {Output}", KeyOutput);
                    test.Result = "InvalidKey format returned.";
                    test.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "No valid Keys found");
                }
                else
                {
                    _logger.LogInformation("Key successfully read: {Key}", KeyOutput);
                    test.Result = KeyOutput; // "Key Read and Saved";
                    test.TestStatus = TestStatus.Passed;
                }

            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "Exception occurred while reading BLE Key.");
                test.Result = $"BLE KEY Exception: {ex.Message}";
                test.TestStatus = TestStatus.Failed;
                await _repo.UpdateTestResult(newtestResults);
            }

           
            await _repo.UpdateTestResult(newtestResults);
            await SaveFaliedTest(testID, "newtestResults");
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
