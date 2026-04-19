//using ASA110_Test_Jig.Orchestrator_s;
//using CliWrap;
//using CliWrap.Buffered;
//using Core.Classes;
//using Core.Constants;
//using Core.Repositories;
//using EFDataAccessLibrary.Models;
//using Microsoft.Extensions.Logging;
//using System.Text.RegularExpressions;

//namespace ASA110_Test_Jig.Tests.StandardTests
//{
//    public class ReadBLEMACandKeyAddress
//    {
//        private readonly TestJigRepository _repo;
//        private readonly ILogger<ReadBLEMACandKeyAddress> _logger;
//        private readonly GPIOOrchestrator _gpioOrchestrator;

//        public ReadBLEMACandKeyAddress(
//            TestJigRepository repo,
//            ILogger<ReadBLEMACandKeyAddress> logger,
//            GPIOOrchestrator gpioOrchestrator)
//        {
//            _repo = repo;
//            _logger = logger;
//            _gpioOrchestrator = gpioOrchestrator;
//        }

//        public async Task<TestResultDTO> readBLEMACandKeyAddress(TestResultDTO test, Guid testID)
//        {
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@ Start BT MAC + KEY Read @@@@@@@@@@@@@@@@@@@@@@@");
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

//            var newTestResults = await _repo.GetTestResultByTestId(testID);

//            try
//            {
//                const string pythonCmd = "python3";
//                const string workingDir = "/home/testjig/TestJig/App";

//                /* ============================================================
//                 * 1. READ BLUETOOTH MAC ADDRESS
//                 * ============================================================*/
//                _logger.LogInformation("Starting Bluetooth MAC address read...");

//                var macResult = await Cli.Wrap(pythonCmd)
//                    .WithArguments("program.py --read-mac")
//                    .WithWorkingDirectory(workingDir)
//                    .WithValidation(CommandResultValidation.None)
//                    .ExecuteBufferedAsync();

//                if (macResult.ExitCode != 0)
//                {
//                    test.Result = $"Python error (read-mac): {macResult.StandardError}";
//                    test.TestStatus = TestStatus.Failed;
//                    await SaveFaliedTest(testID, "program.py --read-mac failed");
//                    await _repo.UpdateTestResult(newTestResults);
//                    return test;
//                }

//                var macOutput = macResult.StandardOutput.Trim();
//                _logger.LogInformation("Raw MAC output: {Output}", macOutput);

//                var macRegex = new Regex(@"([0-9A-Fa-f]{2}[:-]){5}([0-9A-Fa-f]{2})");
//                var macMatch = macRegex.Match(macOutput);

//                if (!macMatch.Success)
//                {
//                    test.Result = "Invalid MAC address returned.";
//                    test.TestStatus = TestStatus.Failed;
//                    await SaveFaliedTest(testID, "Invalid MAC address format");
//                    await _repo.UpdateTestResult(newTestResults);
//                    return test;
//                }

//                var macAddress = macMatch.Value;
//                _logger.LogInformation("MAC Address read successfully: {Mac}", macAddress);
//                newTestResults.BleMacAddress = macAddress;

//                //oxo
//                /* ============================================================
//                 * 2. READ BLUETOOTH KEY
//                 * ============================================================*/
//                _logger.LogInformation("Starting Bluetooth KEY read...");

//                var keyResult = await Cli.Wrap(pythonCmd)
//                    .WithArguments("program.py --read-key")
//                    .WithWorkingDirectory(workingDir)
//                    .WithValidation(CommandResultValidation.None)
//                    .ExecuteBufferedAsync();

//                if (keyResult.ExitCode != 0)
//                {
//                    test.Result = $"Python error (read-key): {keyResult.StandardError}";
//                    test.TestStatus = TestStatus.Failed;
//                    await SaveFaliedTest(testID, "program.py --read-key failed");
//                    await _repo.UpdateTestResult(newTestResults);
//                    return test;
//                }

//                var keyOutput = keyResult.StandardOutput.Trim();
//                _logger.LogInformation("Raw KEY output: {Output}", keyOutput);

//                var keyMatch = Regex.Match(keyOutput, @"\b[0-9A-Fa-f]{16,128}\b");
//                if (!keyMatch.Success)
//                {
//                    test.Result = "No valid Bluetooth key found.";
//                    test.TestStatus = TestStatus.Failed;
//                    await SaveFaliedTest(testID, "Invalid BT key format");
//                    await _repo.UpdateTestResult(newTestResults);
//                    return test;
//                }

//                var btKey = keyMatch.Value;
//                _logger.LogInformation("Bluetooth KEY read successfully");
                                               
//                newTestResults.BleKey = btKey;
//                test.TestStatus = TestStatus.Passed;

//                await _repo.UpdateTestResult(newTestResults);
//                return test;
//                /* ============================================================
//                 * 3. COMBINE MAC + KEY
//                 * ============================================================*/
//                //var combined = $"{macAddress} -- {btKey}";
//                //_logger.LogInformation("Combined BT Address: {Combined}", combined);

//                //test.Result = combined;
//                //test.TestStatus = TestStatus.Passed;

//                //await _repo.UpdateTestResult(newTestResults);
//                //return test;
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Exception during BT MAC + KEY read");
//                test.Result = $"Exception: {ex.Message}";
//                test.TestStatus = TestStatus.Failed;
//                await _repo.UpdateTestResult(newTestResults);
//                return test;
//            }
//        }

//        private async Task SaveFaliedTest(Guid testId, string failReason)
//        {
//            var test = await _repo.GetTestById(testId);
//            test.TestResult = failReason;
//            test.PassedTests = false;
//            await _repo.UpdateTest(test);
//        }
//    }
//}

