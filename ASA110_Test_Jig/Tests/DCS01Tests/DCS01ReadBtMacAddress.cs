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
//After Mac retrievel, read the Key 
//Combine the MAC and key eg : AA:AA:AA:AA:AA:AA -- 1234567890AA1234567890




namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01EnableDisableReadBtMacAddress
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<DCS01EnableDisableReadBtMacAddress> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public DCS01EnableDisableReadBtMacAddress(TestJigRepository repo, 
            ILogger<DCS01EnableDisableReadBtMacAddress> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dcs01EnableDisableReadBtMacAddress(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@Start Of Read MAC ADDRESS @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            var newtestResults = await _repo.GetTestResultByTestId(testID);
            
            try
            {
                _logger.LogInformation("Starting Bluetooth MAC address read process...");

                var pythonCmd = "python3"; // or "python" depending on your environment

                var args = "/home/testjig/TestJig/App/program.py --read-mac";
                //var args = "./program.py --read-mac";

                var result = await Cli.Wrap(pythonCmd)
                    .WithArguments(args)
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                newtestResults.DSC01ReadBtMacAddress = result.StandardOutput.Trim();
                _logger.LogInformation($"Mac Address Result   {result}   ", result.StandardOutput.Trim());


                if (result.ExitCode != 0)
                {
                    _logger.LogInformation("program.py exited with code {ExitCode}. Error: {Error}", result.ExitCode, result.StandardError);
                    test.Result = $"Python error: {result.StandardError}";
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


                if (!match.Success)
                {
                    _logger.LogInformation("No valid MAC address found in output: {Output}", macOutput);
                    test.Result = "Invalid MAC address format returned.";
                    test.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "No valid MAC Accress found");
                }
                else
                {
                    string macAddress = match.Value;
                    _logger.LogInformation("MAC Address successfully read: {Mac}", macAddress);
                    test.Result = macAddress;
                    test.TestStatus = TestStatus.Passed;
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "Exception occurred while reading MAC address.");
                test.Result = $"Exception: {ex.Message}";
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
