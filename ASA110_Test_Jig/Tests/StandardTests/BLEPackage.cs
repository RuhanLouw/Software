using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BLEPackage
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<BLEPackage> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private TestResults newtestResults;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;

        public BLEPackage(TestJigRepository repo, ILogger<BLEPackage> logger, GPIOOrchestrator gpioOrchestrator, InternalRFSerialAdapter internalRFSerialAdapter, IOptions<JSONConfiguration> jsonConfiguration)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _jsonConfiguration = jsonConfiguration.Value;
        }

        public async Task<TestResultDTO> bLEPackage(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@  BT Suite, 3 TestS @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newTestResults = await _repo.GetTestResultByTestId(testID);

            _gpioOrchestrator.EnableExternalRFPower();
            _gpioOrchestrator.ToggleExternalRFPower();
            Thread.Sleep(1000);
            _gpioOrchestrator.EnableStLink();

            try
            {
                var pythonCmd = "python3";
                var retryCount = 0;
                bool completedRSSI = false;
                int beaconRssi = 0;
                int bleBeaconCurrent = 0;

                /* ============================================================
                * 1. READ MAC ADDRESS
                * ============================================================*/
                /*_logger.LogInformation("Reading MAC address...");

                var readMacResult = await Cli.Wrap(pythonCmd)
                    .WithArguments("/home/testjig/svr-test-jig/program.py -r --read-mac")
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                var macRegex = new Regex(@"([0-9A-Fa-f]{2}[:-]){5}([0-9A-Fa-f]{2})");
                var macMatch = macRegex.Match(readMacResult.StandardOutput);

                if (!macMatch.Success)
                {
                    _logger.LogInformation("MAC read failed. Output: {Output}", readMacResult.StandardOutput);
                    test.Result = "MAC Address Failed";
                    return await Fail(test, testID, newTestResults, "MAC read failed");
                }

                string macAddress = macMatch.Value;*/

                string macAddress = newTestResults.BleMacAddress;
                _logger.LogInformation("Testing MAC address: {Mac}", macAddress);

                while (!completedRSSI && (retryCount < 2))
                {
                    /* ============================================================
                     * 2. BEACON TEST
                     * ============================================================*/
                    _logger.LogInformation("{cnt}. Starting Beacon test...", retryCount);

                    var beaconResult = await Cli.Wrap(pythonCmd)
                        .WithArguments("/home/testjig/svr-test-jig/program.py -r -t4")
                        .WithValidation(CommandResultValidation.None)
                        .ExecuteBufferedAsync();

                    string rawOutput = beaconResult.StandardOutput ?? string.Empty;
                    _logger.LogInformation("Raw Beacon output: {Output}", rawOutput);

                    // Extract response
                    var match = System.Text.RegularExpressions.Regex.Match(
                        rawOutput,
                        "Start Current Measurement"
                    );

                    // get beacon current
                    bleBeaconCurrent = Convert.ToInt32(_internalRFSerialAdapter.GetSlowCurrentMeasurement()) + _jsonConfiguration.TestThresholds.BleBeaconCurrent.Normalization;
                    _logger.LogInformation("Beacon Current: {current} uA", bleBeaconCurrent);
                    newTestResults.BleAdvertiseCurrent = bleBeaconCurrent;

                    string beaconOutput = match.Success ? match.Value : null;

                    if (string.IsNullOrWhiteSpace(beaconOutput))
                    {
                        _logger.LogInformation("No valid beacon output found: {Output}", beaconOutput);
                        test.Result = "Failed to enter BLE beacon mode";
                        test.TestStatus = TestStatus.Failed;
                        await SaveFaliedTest(testID, "Failed to enter BLE beacon mode");
                        retryCount++;
                        continue;
                        //return test;
                    }
                    else
                    {
                        _logger.LogInformation("Beacon output: {Output}", beaconOutput);
                    }

                    if (bleBeaconCurrent > _jsonConfiguration.TestThresholds.BleBeaconCurrent.MaxValue)
                    {
                        _logger.LogInformation("BLE Beacon current too high: {Output}", beaconOutput);
                        test.Result = $"BLE Beacon current too high: {bleBeaconCurrent}";
                        test.TestStatus = TestStatus.Failed;
                        await SaveFaliedTest(testID, "BLE Beacon current too high");
                        retryCount++;
                        continue;
                        //return test;
                    }

                    /* ============================================================
                     * 3. RSSI TEST
                     * ============================================================*/
                    _logger.LogInformation("Running RSSI test...");

                    var rssiResult = await Cli.Wrap(pythonCmd)
                        .WithArguments($"/home/testjig/svr-test-jig/ble_simple_tool.py avg --seconds 0.2 --samples 5 --mac {macAddress}")
                        .WithValidation(CommandResultValidation.None)
                        .ExecuteBufferedAsync();

                    string rssiOutput = rssiResult.StandardOutput ?? string.Empty;
                    _logger.LogInformation("RSSI raw output: {Output}", rssiOutput);

                    // Expected: "15.9, 78:49:46:D0:0C:03"
                    var parts = rssiOutput.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                    if (parts.Length != 2)
                    {
                        test.Result = "RSSI Invalid";
                        retryCount++;
                        continue;
                        //return await Fail(test, testID, newTestResults, "Invalid RSSI output format");
                    }

                    string rssiValueRaw = parts[0];
                    string returnedMac = parts[1];

                    if (!returnedMac.Equals(macAddress, StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogInformation("MAC mismatch. Expected {Expected}, got {Actual}", macAddress, returnedMac);
                        test.Result = "RSSI Invalid";
                        retryCount++;
                        continue;
                        //return await Fail(test, testID, newTestResults, "MAC mismatch in RSSI test");
                    }

                    if (!double.TryParse(rssiValueRaw, out double rssi) || double.IsNaN(rssi))
                    {
                        _logger.LogInformation("Invalid RSSI value: {Value}", rssiValueRaw);
                        test.Result = "RSSI Invalid";
                        retryCount++;
                        continue;
                        //return await Fail(test, testID, newTestResults, "RSSI returned NaN");
                    }

                    beaconRssi = Convert.ToInt32(rssi) + _jsonConfiguration.TestThresholds.BLETransmissionPower.BLETransmissionNormalizationValue;
                    newTestResults.BleAdvertiseRSSI = beaconRssi;
                    
                    if (beaconRssi < _jsonConfiguration.TestThresholds.BLETransmissionPower.BLETransmissionMinTxPowerLevels)
                    {
                        _logger.LogInformation("BLE Beacon RSSI too low: {Output}", beaconOutput);
                        test.Result = "BLE Beacon RSSI too low";
                        test.TestStatus = TestStatus.Failed;
                        await SaveFaliedTest(testID, "BLE Beacon RSSI too low");
                        retryCount++;
                        continue;
                        //return test;
                    }

                    /* ============================================================
                     * 4. SUCCESS
                     * ============================================================*/
                    _logger.LogInformation("BT test PASSED | RSSI: {RSSI} - MAC: {MAC} | Current: {curr} uA", beaconRssi, macAddress, bleBeaconCurrent);

                    completedRSSI = true;
                }


                // newTestResults.ReadBTTestSuiteRSSI = rssi;
                newTestResults.BleAdvertiseRSSI = beaconRssi;
                newTestResults.BleAdvertiseCurrent = bleBeaconCurrent;
                test.Result = $"RSSI: {beaconRssi} dBm,   Ave. Current: {bleBeaconCurrent} uA";
                test.TestStatus = TestStatus.Passed;
                await _repo.UpdateTestResult(newTestResults);
                return test;
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "Exception during BLE beacon test");
                test.Result = $"BLE beacon test execption: {ex.Message}";
                return await Fail(test, testID, newTestResults, "Exception during BLE beacon test");

            }

        }

        private async Task SaveFaliedTest(Guid testId, string _failReason)
        {
            var test = await _repo.GetTestById(testId);

            test.TestResult = _failReason;
            test.PassedTests = false;

            await _repo.UpdateTest(test);
        }

        private async Task<TestResultDTO> Fail(TestResultDTO test, Guid testId, TestResults testResults, string reason)
        {
            test.Result = reason;
            test.TestStatus = TestStatus.Failed;

            await SaveFaliedTest(testId, reason);
            await _repo.UpdateTestResult(testResults);

            return test;
        }

    }
}
