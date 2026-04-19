using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Classes;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Security.Cryptography;
using System.Text.RegularExpressions;


//This class is for 3 test at once,
//1 do bbt beacon, scan for SUCCESS, if found
//Run Ruhan's script immediatly - must use the found MAC addres. 
//Verify the MAC addresss from Ruan's script
//Read the RSSI value, if nan found, means error and test fail

//"(sudo" "./program.py", -r -t4,
//"(sudo" "./ pythble_simple_tool.py avg --mac 78:49:46:D0:0C:03 - the MAC is from the read Mac function

//"DCS01EnableDisableReadBTTestSuite": true, //   "(sudo" "./program.py",   "-t)": null,

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DSC01ReadBTTestSuite
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<DSC01ReadBTTestSuite> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private TestResults newtestResults;

        public DSC01ReadBTTestSuite(TestJigRepository repo, ILogger<DSC01ReadBTTestSuite> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dsc01ReadBTTestSuite(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@  BT Suite, 3 TestS @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            var newTestResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                const string pythonCmd = "python3";

                /* ============================================================
                 * 1. BEACON TEST
                 * ============================================================*/
                _logger.LogInformation("Starting Beacon test...");

                var beaconResult = await Cli.Wrap(pythonCmd)
                    .WithArguments("/home/testjig/TestJig/App/program.py -r t4")
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                if (beaconResult.ExitCode != 0 ||
                    !beaconResult.StandardOutput.Contains("SUCCESS", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogError("Beacon failed. Output: {Output}", beaconResult.StandardOutput);
                    return await Fail(test, testID, newTestResults, "Beacon test failed");
                }

                _logger.LogInformation("Beacon test SUCCESS");

                /* ============================================================
                 * 2. READ MAC ADDRESS
                 * ============================================================*/
                _logger.LogInformation("Reading MAC address...");

                var readMacResult = await Cli.Wrap(pythonCmd)
                    .WithArguments("/home/testjig/TestJig/App/program.py --read-mac")
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                var macRegex = new Regex(@"([0-9A-Fa-f]{2}[:-]){5}([0-9A-Fa-f]{2})");
                var macMatch = macRegex.Match(readMacResult.StandardOutput);

                if (!macMatch.Success)
                {
                    _logger.LogError("MAC read failed. Output: {Output}", readMacResult.StandardOutput);
                    return await Fail(test, testID, newTestResults, "MAC read failed");
                }

                string macAddress = macMatch.Value;
                _logger.LogInformation("MAC address read: {Mac}", macAddress);

                /* ============================================================
                 * 3. RSSI TEST
                 * ============================================================*/
                _logger.LogInformation("Running RSSI test...");

                var rssiResult = await Cli.Wrap(pythonCmd)
                    .WithArguments($"/home/testjig/TestJig/App/pythble_simple_tool.py avg --mac {macAddress}")
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                string rssiOutput = rssiResult.StandardOutput.Trim();
                _logger.LogInformation("RSSI raw output: {Output}", rssiOutput);

                // Expected: "15.9, 78:49:46:D0:0C:03"
                var parts = rssiOutput.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                if (parts.Length != 2)
                {
                    return await Fail(test, testID, newTestResults, "Invalid RSSI output format");
                }

                string rssiValueRaw = parts[0];
                string returnedMac = parts[1];

                if (!returnedMac.Equals(macAddress, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogError("MAC mismatch. Expected {Expected}, got {Actual}", macAddress, returnedMac);
                    return await Fail(test, testID, newTestResults, "MAC mismatch in RSSI test");
                }

                if (!double.TryParse(rssiValueRaw, out double rssi) || double.IsNaN(rssi))
                {
                    _logger.LogError("Invalid RSSI value: {Value}", rssiValueRaw);
                    return await Fail(test, testID, newTestResults, "RSSI returned NaN");
                }

                /* ============================================================
                 * 4. SUCCESS
                 * ============================================================*/
                _logger.LogInformation("BT test PASSED | RSSI: {RSSI}", rssi);

                newTestResults.DSC01ReadBTTestSuiteRSSI = rssi;
                await _repo.UpdateTestResult(newTestResults);

                test.Result = $"RSSI: {rssi}";
                test.TestStatus = TestStatus.Passed;
                return test;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during BT test suite");
                return await Fail(test, testID, newTestResults, "Exception during BT test");

            }
        }

        private async Task SaveFaliedTest(Guid testId, string _failReason)
        {
            var test = await _repo.GetTestById(testId);

            test.TestResult = _failReason;
            test.PassedTests = false;

            await _repo.UpdateTest(test);
        }

        private async Task<TestResultDTO> Fail(TestResultDTO test,  Guid testId,  TestResults testResults, string reason)
        {
            test.Result = reason;
            test.TestStatus = TestStatus.Failed;

            await SaveFaliedTest(testId, reason);
            await _repo.UpdateTestResult(testResults);

            return test;
        }

    }
}
