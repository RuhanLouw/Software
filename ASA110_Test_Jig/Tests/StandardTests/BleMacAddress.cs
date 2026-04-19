using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Logging;
using System;
using System.Text.RegularExpressions;

//Read Bluetooth Mac Address
//--read-mac', action = 'store_true', help = "Read mac address")


namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BlEMacAddress
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<BlEMacAddress> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public BlEMacAddress(TestJigRepository repo,
            ILogger<BlEMacAddress> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> bLEMacAddress(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@ Start Of Read MAC ADDRESS @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            var newtestResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                _gpioOrchestrator.EnableExternalRFPower();
                _gpioOrchestrator.EnableStLink();

                var pythonCmd = "python3"; // or "python" depending on your environment
                var args = "/home/testjig/svr-test-jig/program.py -r --read-mac";
                _logger.LogInformation("Starting Bluetooth MAC address read process: {cmd}", args);

                var result = await Cli.Wrap(pythonCmd)
                    .WithArguments(args)
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                //newtestResults.BleMacAddress = result.StandardOutput.Trim();
                _logger.LogInformation($"Mac Address Result   {result}   ", result.StandardOutput.Trim());


                if (result.ExitCode != 0)
                {
                    _logger.LogInformation("program.py exited with code {ExitCode}. Error: {Error}", result.ExitCode, result.StandardError);
                    test.Result = $"BLE MAC address Python error: {result.StandardError}";
                    test.TestStatus = TestStatus.Failed;
                    await _repo.UpdateTestResult(newtestResults);
                    await SaveFaliedTest(testID, "Program.pf failed to execute");
                    return test;
                }

                string macOutput = result.StandardOutput.Trim();
                _logger.LogInformation("Raw MAC output: {Output}", macOutput);

                // Basic MAC validation
                var macRegex = new Regex(@"([0-9A-Fa-f]{2}[:-]){5}([0-9A-Fa-f]{2})");
                var match = macRegex.Match(macOutput);
                _logger.LogInformation($"MacRegex = {macRegex}     var Match {match}   ");
                string macAddress = match.Value;
                newtestResults.BleMacAddress = macAddress;

                if (!match.Success)
                {
                    _logger.LogInformation("No valid MAC address found in output: {Output}", macOutput);
                    test.Result = "Invalid MAC address format returned.";
                    test.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "No valid MAC Accress found");
                }
                else
                {
                    _logger.LogInformation("MAC Address successfully read: {Mac}", macAddress);
                    test.Result = macAddress;
                    test.TestStatus = TestStatus.Passed;
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation("Failed to read BLE MAC address");
                test.Result = $"BLE MAC address failure: {ex.Message}";
                test.TestStatus = TestStatus.Failed;
                await _repo.UpdateTestResult(newtestResults);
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

