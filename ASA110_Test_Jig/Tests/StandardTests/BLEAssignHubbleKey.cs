using ASA110_Test_Jig.Models;
using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.Constants;
using Core.Repositories;
using System.Text.RegularExpressions;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BLEAssignHubbleKey
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<BLEAssignHubbleKey> _logger;

        public BLEAssignHubbleKey(
            TestJigRepository repo,
            ILogger<BLEAssignHubbleKey> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        public async Task<TestResultDTO> bleAssignHubbleKey(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@ Start Of BLE Assign Hubble Key @@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            var newTest = await _repo.GetTestById(testID);
            //var testInfo = await _repo.GetTestById(testID);            

            try
            {
                _logger.LogInformation("Starting BLE Assign Hubble Key process...");

                var pythonCmd = "python3";
                var argsGet = "/home/testjig/svr-test-jig/program.py -r --read-hubble-key";

                // 1. Check if hubble key has already been assigned

                string oldKey = newtestResults.BLEEncryptionKey = await MatchTagResponse(argsGet);

                /*_logger.LogInformation("BLE get hubble command: {arg}", argsGet);
                var keyHubbleResult = await Cli.Wrap(pythonCmd)
                    .WithArguments(argsGet)
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                string rawHubbOutput = keyHubbleResult.StandardOutput.Trim() ?? string.Empty;
                _logger.LogInformation("Get old hubble raw: {raw}", rawHubbOutput);

                Match oldKeyMatch = Regex.Match(rawHubbOutput, @"([A-Za-z0-9+/=]+)$");
                newtestResults.BLEEncryptionKey = oldKeyMatch.Value;
                _logger.LogInformation("Old Key = {Key}", oldKeyMatch.Value);*/
                
                bool blankKey = String.Equals(oldKey, "AAAAAAAAAAAAAAAAAAAAAA==");
                if (!blankKey)
                {
                    _logger.LogInformation("Using existing Key = {Key}", oldKey);
                    test.TestStatus = TestStatus.Passed;
                    test.Result = oldKey;
                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }


                // 2. Get next available key
                //string newKey = "48cb57fa18ca38066e35dfa816d0648c"; // TODO
                var nextKey = await _repo.GetNextSerialNumber();                

                if (nextKey == null)
                {
                    //SharedStates.SerializedTestRunning = false;
                    //No more serial numbers are available
                    _logger.LogInformation("No more hubble keys available");
                    test.Result = "No more hubble keys available";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }

                // Update hubble key status in DB
                nextKey.SerialNumberFetched = true;
                await _repo.UpdateSerialNumber(nextKey);
                _logger.LogInformation("Hubble key to assign: {key}", nextKey.SerialNo);


                // 3. Assign new key
                var argsSet = $"/home/testjig/svr-test-jig/program.py -r --hubble-key {nextKey.SerialNo}";
                _logger.LogInformation("BLE set hubble command: {arg}", argsSet);
                var keyExResult = await Cli.Wrap(pythonCmd)
                    .WithArguments(argsSet)
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                if (keyExResult.ExitCode != 0)
                {
                    _logger.LogInformation(
                        "program.py exited with code {ExitCode}. Error: {Error}",
                        keyExResult.ExitCode,
                        keyExResult.StandardError);

                    test.Result = $"Python error: {keyExResult.StandardError}";
                    test.TestStatus = TestStatus.Failed;

                    await SaveFaliedTest(testID, "BLE assign Hubble key script failed");
                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }

                // Extract response
                string rawOutput = keyExResult.StandardOutput ?? string.Empty;
                var matchH = System.Text.RegularExpressions.Regex.Match(
                    rawOutput,
                    "Using given hubble key:"
                );

                string hubbleOutput = matchH.Success ? matchH.Value : null;

                // 🔍 Look for "Complete"                
                //var keyExRegex = new Regex(@"SUCCESS: Key=", RegexOptions.IgnoreCase);Start Current Measurement
                /*var keyExRegex = new Regex(@"Using given hubble key:", RegexOptions.IgnoreCase);
                string output = keyExResult.StandardOutput.Trim();
                var keyExMatch = keyExRegex.Match(output);*/

                //if (!keyExMatch.Success)
                if (string.IsNullOrWhiteSpace(hubbleOutput))
                {
                    _logger.LogInformation("BLE Hubble Key not assiged. Output: {Output}", hubbleOutput);
                    test.Result = "BLE Hubble Key assignment failed";
                    test.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "BLE Hubble Key Assignment error");
                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }
                else
                {
                    _logger.LogInformation("BLE get hubble command: {arg}", argsGet);
                    var keyHubbleResult = await Cli.Wrap(pythonCmd)
                        .WithArguments(argsGet)
                        .WithValidation(CommandResultValidation.None)
                        .ExecuteBufferedAsync();

                    string rawHubbOutput = keyHubbleResult.StandardOutput.Trim() ?? string.Empty;
                    _logger.LogInformation("Get hubble raw: {raw}", rawHubbOutput);

                    Match newKeyMatch = Regex.Match(rawHubbOutput, @"([A-Za-z0-9+/=]+)$");
                    newtestResults.BLEEncryptionKey = newKeyMatch.Value;
                    _logger.LogInformation("Hubble Key = {Key}", newKeyMatch.Value);

                    if (!newKeyMatch.Success)
                    {
                        test.Result = "BLE Hubble Key assignment mismatch";
                        test.TestStatus = TestStatus.Failed;
                        await SaveFaliedTest(testID, "BLE Hubble Key Assignment mismatch");
                        await _repo.UpdateTestResult(newtestResults);
                        return test;
                    }

                    //Validate
                    if (newKeyMatch.Value == nextKey.SerialNo)
                    {
                        _logger.LogInformation("BLE Hubble Key assignment success: {key}", newKeyMatch.Value);
                        test.Result = newKeyMatch.Value;
                        test.TestStatus = TestStatus.Passed;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while executing BLE Hubble key assignment.");
                test.Result = $"Exception: {ex.Message}";
                test.TestStatus = TestStatus.Failed;
                await SaveFaliedTest(testID, "Exception during BLE Hubble key assignment");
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

        public async Task<string> MatchTagResponse(string miniTagCmd)
        {
            var pythonCmd = "python3";
            
            _logger.LogInformation("MiniTag command: {arg}", miniTagCmd);
            var tagResult = await Cli.Wrap(pythonCmd)
                .WithArguments(miniTagCmd)
                .WithValidation(CommandResultValidation.None)
                .ExecuteBufferedAsync();

            string rawOutput = tagResult.StandardOutput.Trim() ?? string.Empty;
            _logger.LogInformation("Minitag raw: {raw}", rawOutput);

            Match tagMatch = Regex.Match(rawOutput, @"([A-Za-z0-9+/=]+)$");
            string matchValue = tagMatch.Value;
            _logger.LogInformation("Match = {Key}", matchValue);
            return matchValue;
        }
    }
}
