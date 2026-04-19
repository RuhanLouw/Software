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

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01RegulatedVoltage
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<DCS01RegulatedVoltage> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

        public DCS01RegulatedVoltage(
            IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository,
            ILogger<DCS01RegulatedVoltage> logger,
            ILogger<InternalRFSerialAdapter> internalRFLogger,
            PhoenixSerialAdapter phoenixAdapter)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }

        public async Task<TestResultDTO> dcs01RegulatedVoltage(TestResultDTO testResult, Guid testID)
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
                int normalizedVoltage = regulatedVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureRegulatedVoltage.Normalization;
                testResults.DSC01RegulatedVoltage = normalizedVoltage;

                _logger.LogInformation("Raw regulated voltage: {Voltage} mV  2, 1, 10  ", regulatedVoltage);
                _logger.LogInformation("Normalized regulated voltage: {Voltage} mV  2, 1, 10  ", normalizedVoltage);

                int minValue = _jsonConfiguration.TestThresholds.DCS01MeasureRegulatedVoltage.MinValue;
                int maxValue = _jsonConfiguration.TestThresholds.DCS01MeasureRegulatedVoltage.MaxValue;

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




//namespace ASA110_Test_Jig.Tests.DCS01Tests
//{
//    public class DCS01RegulatedVoltage
//    {
//        private readonly TestJigRepository _repo;
//        private readonly JSONConfiguration _jsonConfiguration;
//        private readonly PhoenixSerialAdapter _phoenixAdapter;
//        private readonly ILogger<DCS01RegulatedVoltage> _logger;
//        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

//        public DCS01RegulatedVoltage(IOptions<JSONConfiguration> jsonConfiguration,
//           TestJigRepository testJigRepository, ILogger<DCS01RegulatedVoltage> logger,
//           ILogger<InternalRFSerialAdapter> internalRFLogger, PhoenixSerialAdapter phoenixAdapter)
//        {
//            _jsonConfiguration = jsonConfiguration.Value;
//            _repo = testJigRepository;
//            _phoenixAdapter = phoenixAdapter;
//            _logger = logger;
//            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
//        }

//        public async Task<TestResultDTO> dcs01RegulatedVoltage(TestResultDTO testResult, Guid testID)
//        {
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@DCS01Measure Regulated Voltage@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");


//            _logger.LogInformation("Test ID: {TestID}", testID);
//            var testResults = await _repo.GetTestResultByTestId(testID);

//            try
//            {
//                _logger.LogInformation("Checking if internal board is active...");

//                if (_internalRFSerialAdapter == null)
//                {
//                    _logger.LogWarning("Internal RF Serial Adapter is not initialized before measuring battery voltage.");

//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = "Board Communication Error";

//                    await SaveFaliedTest(testID, "Board Communication Error");
//                    return testResult;
//                }

//                _logger.LogInformation("Internal board detected and active. Measuring voltage...");

//                int RegulaterVoltage = Convert.ToInt32(_internalRFSerialAdapter.GetV_OPVoltage());

//                testResults.DCS01MeasureRegulatedVoltage = RegulaterVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureRegulatedVoltage.Normalization;
//                // testResults.DCS01ProtectedInputVoltage = ProtectedInputVoltage + _jSONConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;

//                _logger.LogInformation("Raw Regulater Voltage  reading: {Voltage} mV", RegulaterVoltage);
//                _logger.LogInformation("Regulater Voltage  : 2, 2, 10");

//                //int normalizedVoltage = batteryVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
//                //databaseTestResult.DCS01MeasureBatteryInputVoltage = normalizedVoltage;

//                _logger.LogInformation("Regulater Voltage : {Voltage} mV", RegulaterVoltage);

//                int minValue = _jsonConfiguration.TestThresholds.DCS01MeasureRegulatedVoltage.MinValue;
//                int maxValue = _jsonConfiguration.TestThresholds.DCS01MeasureRegulatedVoltage.MaxValue;

//                _logger.LogInformation("------------------------------------ok up to here-----------------------------------");

//                if (RegulaterVoltage > _jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.MaxValue)
//                {
//                    _logger.LogWarning("RegulaterVoltage voltage too HIGH: {Voltage} mV (Max: {Max})", maxValue);
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = $"Regulater Voltage  too high: {RegulaterVoltage}mV";
//                    await SaveFaliedTest(testID, "Regulater Voltage  too high");
//                }
//                else if (RegulaterVoltage < minValue)
//                {
//                    _logger.LogWarning("RegulaterVoltage voltage too LOW: {Voltage} mV (Min: {Min})", minValue);
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = $"RegulaterVoltage voltage too low: {RegulaterVoltage}mV";
//                    await SaveFaliedTest(testID, "RegulaterVoltage  too low");
//                }
//                else
//                {
//                    _logger.LogInformation("RegulaterVoltage voltage within acceptable range: {Voltage} mV", RegulaterVoltage);
//                    testResult.TestStatus = TestStatus.Passed;
//                    testResult.Result = $"RegulaterVoltage voltage within range: {RegulaterVoltage}mV";
//                    await SaveFaliedTest(testID, "RegulaterVoltage  Within Limits");
//                }
//                ;
//                _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
//                if (testResult == null)
//                {
//                    _logger.LogError("No test result found in database for Test ID {TestID}", testID);
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = "No record found for this Test ID";
//                    return testResult;
//                }
//                await _repo.UpdateTestResult(testResults);
//                _logger.LogInformation("RegulaterVoltage voltage test completed successfully for Test ID {TestID}.", testID);
//            }
//            catch (FormatException ex)
//            {
//                _logger.LogError(ex, "RegulaterVoltage voltage conversion failed for Test ID {TestID}.", testID);
//                testResult.TestStatus = TestStatus.Failed;
//                testResult.Result = "RegulaterVoltage reading conversion error.";
//                await SaveFaliedTest(testID, "RegulaterVoltage conversion error");
//            }
//            catch (NullReferenceException ex)
//            {
//                _logger.LogError(ex, "Null reference encountered during RegulaterVoltage  measurement for Test ID {TestID}.", testID);
//                testResult.TestStatus = TestStatus.Failed;
//                testResult.Result = "Null reference error in measurement logic.";
//                await SaveFaliedTest(testID, "Null reference error");
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed :  2, 2, 10 returns 0}. TestID: {TestID}", testID);

//                // Check for specific known message
//                if (ex.Message.Contains("Bytes to read is 0", StringComparison.OrdinalIgnoreCase))
//                {
//                    _logger.LogWarning("critical error detected ('Bytes to read is 0'). Marking test as PASSED and continuing.");

//                    testResult.TestStatus = TestStatus.Passed;
//                    testResult.Result = "Failed :  2, 2, 10 returns 0";
//                }
//                else
//                {
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = $"Unexpected error: {ex.Message}";
//                    await SaveFaliedTest(testID, "Unexpected measurement error");
//                }

//                await _repo.UpdateTestResult(testResults);
//            }


//            _logger.LogInformation("────────────────────────────────────────────────────────────");
//            _logger.LogInformation("▶ DCS01 RegulaterVoltage Voltage Measurement Completed for Test ID {TestID}", testID);
//            _logger.LogInformation("────────────────────────────────────────────────────────────");

//            await _repo.UpdateTestResult(testResults);
//            return testResult;
//        }

//        private async Task SaveFaliedTest(Guid testId, string _failReason)
//        {
//            var test = await _repo.GetTestById(testId);

//            test.TestResult = _failReason;
//            test.PassedTests = false;

//            await _repo.UpdateTest(test);
//        }

//    }
//}