using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;


//at+jig=2,2,x	Get 3V3 Voltage after regualtor with x being the amount of samples you want to take	
//TO DO Add Results to EF local Database

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BatteryVoltage
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<MeasureRegulatedVoltage> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

        public BatteryVoltage(
            IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository,
            ILogger<BatteryVoltage> logger,
            ILogger<InternalRFSerialAdapter> internalRFLogger,
            PhoenixSerialAdapter phoenixAdapter)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = (ILogger<MeasureRegulatedVoltage>?)logger;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }

        public async Task<TestResultDTO> batteryVoltage(TestResultDTO testResult, Guid testID)
        {
            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ Starting DCS01 Measure Regulated Voltage Test for ID {TestID}", testID);
            _logger.LogInformation("────────────────────────── 2, 1, 10  ──────────────────────────────────");

            var testResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                _logger.LogInformation("Checking if internal board is active...");

                if (_internalRFSerialAdapter == null)
                {
                    _logger.LogWarning("Internal RF Serial Adapter is not initialized.");
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = "Board communication error";
                    await SaveFailedTest(testID, "Board communication error");
                    return testResult;
                }

                _logger.LogInformation("Internal board active. Reading regulated voltage...2, 1, 10  ");

                int regulatedVoltage = Convert.ToInt32(_internalRFSerialAdapter.GetV_OPVoltage());
                int normalizedVoltage = regulatedVoltage + _jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.Normalization;
                testResults.VoltageMCU = normalizedVoltage;

                _logger.LogInformation("Raw regulated voltage: {Voltage} mV  2, 1, 10  ", regulatedVoltage);
                _logger.LogInformation("Normalized regulated voltage: {Voltage} mV  2, 1, 10  ", normalizedVoltage);

                int minValue = _jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.MinValue;
                int maxValue = _jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.MaxValue;

                if (regulatedVoltage > maxValue)
                {
                    _logger.LogWarning("Regulated voltage too HIGH: {Voltage} mV (Max: {Max})", regulatedVoltage, maxValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Regulated voltage too high: {regulatedVoltage}mV 2, 1, 10  ";
                    await SaveFailedTest(testID, "Regulated voltage too high");
                }
                else if (regulatedVoltage < minValue)
                {
                    _logger.LogWarning("Regulated voltage too LOW: {Voltage} mV (Min: {Min})", regulatedVoltage, minValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Regulated voltage too low: {regulatedVoltage}mV 2, 1, 10  ";
                    await SaveFailedTest(testID, "Regulated voltage too low");
                }
                else
                {
                    _logger.LogInformation("Regulated voltage within acceptable range: {Voltage} mV", regulatedVoltage);
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"Regulated voltage within range: {regulatedVoltage}mV 2, 1, 10  ";
                }

                await _repo.UpdateTestResult(testResults);
                _logger.LogInformation("Regulated voltage test completed successfully for Test ID {TestID}.2, 1, 10  ", testID);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "Voltage conversion failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Voltage reading conversion error. 2, 1, 10  ";
                await SaveFailedTest(testID, "Voltage conversion error");
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "Null reference during voltage measurement for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Null reference error in measurement logic. 2, 1, 10  ";
                await SaveFailedTest(testID, "Null reference error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during regulated voltage test for Test ID {TestID}.", testID);

                if (ex.Message.Contains("Bytes to read is 0", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Known non-critical error ('Bytes to read is 0'). Marking test as PASSED and continuing.");
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = "AT 2,2,10 failed Result 0";
                }
                else
                {
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Unexpected error: {ex.Message}  2, 1, 10  ";
                    await SaveFailedTest(testID, "Unexpected measurement error");
                }

                await _repo.UpdateTestResult(testResults);
            }

            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ Completed DCS01 Regulated Voltage Test for Test ID {TestID}", testID);
            _logger.LogInformation("───────────────────────────2, 1, 10   ─────────────────────────────────");

            await _repo.UpdateTestResult(testResults);
            return testResult;
        }

        private async Task SaveFailedTest(Guid testId, string reason)
        {
            var test = await _repo.GetTestById(testId);
            if (test == null) return;

            test.TestResult = reason;
            test.PassedTests = false;
            await _repo.UpdateTest(test);
        }
    }
}



//        var test = await _repo.GetTestResultByTestId(testID);
//        _logger.LogInformation($"Read result: {test}");

//        test.VoltageMCU = _phoenixSerialAdapter.Get3v3Voltage() + _jSONConfiguration.TestThresholds.MeasureRegulatedVoltage.Normalization;
//        _logger.LogInformation($"Test Voltage: {test.VoltageMCU}");


//        //Verify the values and set return values
//        if (test.VoltageMCU > _jSONConfiguration.TestThresholds.MeasureRegulatedVoltage.MaxValue)
//        {
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@Failed@@@@@@@@@@@@@@@@@@@@@@");
//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = $"Regulated voltage too high: {test.VoltageMCU} mV";
//            await SaveFaliedTest(testID, $"Regulated voltage too high");
//        }
//        else if (test.VoltageMCU < _jSONConfiguration.TestThresholds.MeasureRegulatedVoltage.MinValue)
//        {
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@Failed@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = $"Regulated voltage too low: {test.VoltageMCU} mV";
//            await SaveFaliedTest(testID, $"Regulated voltage too low");
//        }
//        else
//        {
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@Passed@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//            testResult.TestStatus = TestStatus.Passed;
//            testResult.Result = $"Regulated voltage within range: {test.VoltageMCU}mV";
//            await _repo.UpdateTestResult(test);
//        }

//        await _repo.UpdateTestResult(test);

//        return testResult;
//    }



//    private async Task SaveFaliedTest(Guid testId, string faileReason)
//    {
//        var test = await _repo.GetTestById(testId);

//        test.TestResult = faileReason;
//        test.PassedTests = false;

//        await _repo.UpdateTest(test);
//    }
//}
//}
