using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;


//"DCS01ProtInpVoltage": true, //  "(" [ "VoltageProtection" ] ")",: null,
namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class MeasureProtectedInputVoltage
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly ILogger<MeasureProtectedInputVoltage> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public MeasureProtectedInputVoltage(IOptions<JSONConfiguration> jsonConfiguration,
           TestJigRepository testJigRepository, 
           ILogger<MeasureProtectedInputVoltage> logger,
           InternalRFSerialAdapter internalRFSerialAdapter,
           GPIOOrchestrator gpioOrchestrator)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> MeasureProtectedVoltage(TestResultDTO testResult, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@DCS01Measure Protected Input Voltage     2, 2,10 @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            _logger.LogInformation($" Test ID --------------------------------------------------- {testID}  ");
            _logger.LogInformation("Test ID: {TestID}", testID);
            var testResults = await _repo.GetTestResultByTestId(testID);

            _gpioOrchestrator.EnableInternalUSBPower();
            _gpioOrchestrator.EnableExternalRFPower();

            try
            {
                _logger.LogInformation("Checking if internal board is active...");

                if (_internalRFSerialAdapter == null)
                {
                    _logger.LogWarning("Internal RF Serial Adapter is not initialized before measuring battery voltage.");

                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = "Board Communication Error";

                    await SaveFaliedTest(testID, "Board Communication Error");
                    return testResult;
                }

                _logger.LogInformation("Internal board detected and active. Measuring voltage... 2, 2, 10");

                int ProtectedVoltage = Convert.ToInt32(_internalRFSerialAdapter.GetV_OPVoltage());

                testResults.VoltageProtection = ProtectedVoltage + _jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.Normalization;


                _logger.LogInformation("Raw Protected voltage reading: {Voltage} mV", ProtectedVoltage);
                _logger.LogInformation("Protected Voltage : 2, 1, 10");


                _logger.LogInformation("Protected voltage: {Voltage} mV", ProtectedVoltage);

                int minValue = _jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MinValue;
                int maxValue = _jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MaxValue;

                _logger.LogInformation("------------------------------------ok up to here-----------------------------------");

                if (ProtectedVoltage > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
                {
                    _logger.LogWarning("Protected voltage too HIGH: {Voltage} mV (Max: {Max})", maxValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Protected voltage too high: {ProtectedVoltage}mV       2,1,10 ";
                    await SaveFaliedTest(testID, "Protected voltage too high");
                }
                else if (ProtectedVoltage < minValue)
                {
                    _logger.LogWarning("Protected voltage too LOW: {Voltage} mV (Min: {Min})", minValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Protected voltage too low: {ProtectedVoltage}mV       2,1,10 ";
                    await SaveFaliedTest(testID, "Protected voltage too low");
                }
                else
                {
                    _logger.LogInformation("Protected voltage within acceptable range: {Voltage} mV", ProtectedVoltage);
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"Protected voltage: {ProtectedVoltage} mV";
                    await SaveFaliedTest(testID, "Protected Voltage Within Limits");
                }
                ;
                _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
                if (testResult == null)
                {
                    _logger.LogError("No test result found in database for Test ID {TestID}", testID);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Protected voltage: No record found for Test ID: {testResult}";
                    return testResult;
                }
                await _repo.UpdateTestResult(testResults);
                _logger.LogInformation("Protected voltage test completed successfully for Test ID {TestID}.", testID);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "Protected voltage conversion failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Protected voltage reading conversion error: {ex.Message}";
                await SaveFaliedTest(testID, "Voltage conversion error");
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "Null reference encountered during Protected voltage measurement for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Protected voltage reading Null reference error: {ex.Message}";
                await SaveFaliedTest(testID, "Null reference error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while measuring Protected voltage for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Protected voltage reading failed: {ex.Message}";
                await SaveFaliedTest(testID, "Unexpected measurement error");
            }


            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ DCS01 Protected  Voltage Measurement Completed for Test ID {TestID}", testID);
            _logger.LogInformation("────────────────────────────────────────────────────────────");

            await _repo.UpdateTestResult(testResults);
            return testResult;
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
//            _logger.LogInformation("Test ID: {TestID}", testID);
//            var testResults = await _repo.GetTestResultByTestId(testID);
//           // var testResult = await _repo.GetTestResultByTestId(testID);

//          // var testResult.VoltageProtection = _phoenixSerialAdapter.GetV_OPVoltage() + _jSONConfiguration.TestThresholds.MeasureProtectedInputVoltage.Normalization;
//           //var testResult.VoltageProtection = Convert.ToInt32(_internalRFSerialAdapter.Get3V3Voltage()) + _jSONConfiguration.TestThresholds.MeasureProtectedInputVoltage.Normalization; ;


//            // int ProtectedVoltage = Convert.ToInt32(_internalRFSerialAdapter.Get3V3Voltage());


//            //Verify the values and set return values
//            if (testResult.VoltageProtection > _jSONConfiguration.TestThresholds.MeasureProtectedInputVoltage.MaxValue)
//            {
//                test.TestStatus = TestStatus.Failed;
//                test.Result = $"V_OP too high: {testResult.VoltageProtection}mV";
//                await SaveFaliedTest(testID, $"V_OP too high");
//            }
//            else if (testResult.VoltageProtection < _jSONConfiguration.TestThresholds.MeasureProtectedInputVoltage.MinValue)
//            {
//                test.TestStatus = TestStatus.Failed;
//                test.Result = $"V_OP too low: {testResult.VoltageProtection}mV";
//                await SaveFaliedTest(testID, $"V_OP too low");
//            }
//            else
//            {
//                test.TestStatus = TestStatus.Passed;
//                test.Result = $"V_OP within range: {testResult.VoltageProtection}mV";
//            }

//            await _repo.UpdateTestResult(testResult);

//            return test;
//        }
//        private async Task SaveFaliedTest(Guid testId, string faileReason)
//        {
//            var test = await _repo.GetTestById(testId);

//            test.TestResult = faileReason;
//            test.PassedTests = false;

//            await _repo.UpdateTest(test);
//        }
//    }
//}


//using Core.Adapters;
//using Core.Classes;
//using Core.ConfigurationData;
//using Core.Constants;
//using Core.Repositories;
//using Microsoft.Extensions.Options;

////"DCS01ProtInpVoltage": true, //  "(" [ "VoltageProtection" ] ")",: null,

//namespace ASA110_Test_Jig.Tests.StandardTests
//{
//    public class MeasureProtectedInputVoltage
//    {
//        private readonly TestJigRepository _repo;
//        private readonly JSONConfiguration _jsonConfiguration;
//        private readonly PhoenixSerialAdapter _phoenixAdapter;
//        private readonly ILogger<MeasureProtectedInputVoltage> _logger;
//        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

//        public MeasureProtectedInputVoltage(IOptions<JSONConfiguration> jsonConfiguration,
//           TestJigRepository testJigRepository, ILogger<MeasureProtectedInputVoltage> logger,
//           ILogger<InternalRFSerialAdapter> internalRFLogger, PhoenixSerialAdapter phoenixAdapter)
//        {
//            _jsonConfiguration = jsonConfiguration.Value;
//            _repo = testJigRepository;
//            _phoenixAdapter = phoenixAdapter;
//            _logger = logger;
//            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
//        }

//        public async Task<TestResultDTO> measureProtectedInputVoltage(TestResultDTO testResult, Guid testID)
//        {
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@DCS01Measure Protected Input Voltage     2, 2,10 @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

//            _logger.LogInformation($" Test ID --------------------------------------------------- {testID}     ");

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

//                _logger.LogInformation("Internal board detected and active. Measuring voltage... 2, 2, 10");

//                int ProtectedVoltage = Convert.ToInt32(_internalRFSerialAdapter.Get3V3Voltage());

//                testResults.VoltageProtection = ProtectedVoltage + _jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.Normalization;
//                if (_jsonConfiguration?.TestThresholds?.MeasureProtectedInputVoltage == null)
//                {
//                    _logger.LogError("TestThresholds or MeasureProtectedInputVoltage config is null!");
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = "Configuration Error";
//                    await SaveFaliedTest(testID, "Configuration Error");
//                    return testResult;
//                }

//                if (testResults == null)
//                {
//                    _logger.LogError("TestResult entity returned by repository is null!");
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = "Database Error";
//                    await SaveFaliedTest(testID, "Database Error");
//                    return testResult;
//                }

//                _logger.LogInformation("Raw Protected voltage reading: {Voltage} mV", ProtectedVoltage);
//                _logger.LogInformation("Protected Voltage : 2, 1, 10");


//                _logger.LogInformation("Protected voltage: {Voltage} mV", ProtectedVoltage);

//                int minValue = _jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MinValue;
//                int maxValue = _jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MaxValue;

//                _logger.LogInformation("------------------------------------ok up to here-----------------------------------");

//                if (ProtectedVoltage > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
//                {
//                    _logger.LogWarning("Protected voltage too HIGH: {Voltage} mV (Max: {Max})", maxValue);
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = $"Protected voltage too high: {ProtectedVoltage}mV       2, 2,10 ";
//                    await SaveFaliedTest(testID, "Protected voltage too high");
//                }
//                else if (ProtectedVoltage < minValue)
//                {
//                    _logger.LogWarning("Protected voltage too LOW: {Voltage} mV (Min: {Min})", minValue);
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = $"Protected voltage too low: {ProtectedVoltage}mV       2, 2,10 ";
//                    await SaveFaliedTest(testID, "Protected voltage too low");
//                }
//                else
//                {
//                    _logger.LogInformation("Protected voltage within acceptable range: {Voltage} mV", ProtectedVoltage);
//                    testResult.TestStatus = TestStatus.Passed;
//                    testResult.Result = $"BAT+ voltage within range: {ProtectedVoltage}mV   2, 2,10 ";
//                    await SaveFaliedTest(testID, "Protected Voltage Within Limits");
//                }
//                ;
//                _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
//                if (testResult == null)
//                {
//                    _logger.LogError("No test result found in database for Test ID {TestID}", testID);
//                    testResult.TestStatus = TestStatus.Failed;
//                    testResult.Result = "No record found for this Test ID      2, 2,10 ";
//                    return testResult;
//                }
//                await _repo.UpdateTestResult(testResults);
//                _logger.LogInformation("Protected voltage test completed successfully for Test ID {TestID}.", testID);
//            }
//            catch (FormatException ex)
//            {
//                _logger.LogError(ex, "Protected voltage conversion failed for Test ID {TestID}.", testID);
//                testResult.TestStatus = TestStatus.Failed;
//                testResult.Result = "Voltage reading conversion error.       2, 2,10 ";
//                await SaveFaliedTest(testID, "Voltage conversion error");
//            }
//            catch (NullReferenceException ex)
//            {
//                _logger.LogError(ex, "Null reference encountered during Protected voltage measurement for Test ID {TestID}.", testID);
//                testResult.TestStatus = TestStatus.Failed;
//                testResult.Result = "Null reference error in measurement logic.       2, 2,10 ";
//                await SaveFaliedTest(testID, "Null reference error");
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Unexpected error occurred while measuring Protected voltage for Test ID {TestID}.", testID);
//                testResult.TestStatus = TestStatus.Failed;
//                testResult.Result = $"Unexpected error: {ex.Message}       2, 2,10 ";
//                await SaveFaliedTest(testID, "Unexpected measurement error");
//            }


//            _logger.LogInformation("────────────────────────────────────────────────────────────");
//            _logger.LogInformation("▶ DCS01 Protected  Voltage Measurement Completed for Test ID {TestID}", testID);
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


//public async Task<TestResultDTO> MeasureProtectedVoltage(TestResultDTO test, Guid testID)
//{

//    var testResult = await _repo.GetTestResultByTestId(testID);
//    testResult.VoltageProtection = _phoenixSerialAdapter.GetV_OPVoltage() + _jSONConfiguration.TestThresholds.MeasureProtectedInputVoltage.Normalization;

//    //Verify the values and set return values
//    if (testResult.VoltageProtection > _jSONConfiguration.TestThresholds.MeasureProtectedInputVoltage.MaxValue)
//    {
//        test.TestStatus = TestStatus.Failed;
//        test.Result = $"V_OP too high: {testResult.VoltageProtection}mV";
//        await SaveFaliedTest(testID, $"V_OP too high");
//    }
//    else if (testResult.VoltageProtection < _jSONConfiguration.TestThresholds.MeasureProtectedInputVoltage.MinValue)
//    {
//        test.TestStatus = TestStatus.Failed;
//        test.Result = $"V_OP too low: {testResult.VoltageProtection}mV";
//        await SaveFaliedTest(testID, $"V_OP too low");
//    }
//    else
//    {
//        test.TestStatus = TestStatus.Passed;
//        test.Result = $"V_OP within range: {testResult.VoltageProtection}mV";
//    }

//    await _repo.UpdateTestResult(testResult);

//    return test;
//}



//private async Task SaveFaliedTest(Guid testId, string faileReason)
//{
//    var test = await _repo.GetTestById(testId);

//    test.TestResult = faileReason;
//    test.PassedTests = false;

//    await _repo.UpdateTest(test);
//}


