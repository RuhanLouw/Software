using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;


//at+jig=2,0,x	Get Bat Voltage with x being the amount of samples you want to take

//public int GetV_OPVoltage()
// return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "1", "10"));

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01BatteryInputVoltage
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<DCS01BatteryInputVoltage> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

        public DCS01BatteryInputVoltage(IOptions<JSONConfiguration> jsonConfiguration,
           TestJigRepository testJigRepository, ILogger<DCS01BatteryInputVoltage> logger,
           ILogger<InternalRFSerialAdapter> internalRFLogger, PhoenixSerialAdapter phoenixAdapter)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }
        public async Task<TestResultDTO> dcs01BatteryInputVoltage(TestResultDTO testResult, Guid testID)
        {
            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ Starting DCS01 Measure Battery Input Voltage    2, 0, 10");
            _logger.LogInformation("────────────────────────────────────────────────────────────");
            
            _logger.LogInformation("Test ID: {TestID}", testID);
            var testResults = await _repo.GetTestResultByTestId(testID);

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

                _logger.LogInformation("Internal board detected and active. Measuring voltage...");

                int batteryVoltage = Convert.ToInt32(_internalRFSerialAdapter.GetBatVoltage());
                
                testResults.DSC01InputVoltage  = batteryVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
               // testResults.DCS01ProtectedInputVoltage = ProtectedInputVoltage + _jSONConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
                
                _logger.LogInformation("Raw battery voltage reading: {Voltage} mV", batteryVoltage);
                _logger.LogInformation("Battery Voltage : 2, 1, 10");

                //int normalizedVoltage = batteryVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
                //databaseTestResult.DCS01MeasureBatteryInputVoltage = normalizedVoltage;

                _logger.LogInformation("Battery voltage: {Voltage} mV", batteryVoltage);

                int minValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MinValue;
                int maxValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MaxValue;
               
                _logger.LogInformation("------------------------------------ok up to here-----------------------------------");
               
                if (batteryVoltage > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
                {
                    _logger.LogWarning("Battery voltage too HIGH: {Voltage} mV (Max: {Max})", maxValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"BAT+ voltage too high: {batteryVoltage}mV  2, 0, 10";
                    await SaveFaliedTest(testID, "BAT+ voltage too high");
                }
                else if (batteryVoltage < minValue)
                {
                    _logger.LogWarning("Battery voltage too LOW: {Voltage} mV (Min: {Min})", minValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"BAT+ voltage too low: {batteryVoltage}mV    2, 0, 10";
                    await SaveFaliedTest(testID, "BAT+ voltage too low");
                }
                else
                {
                    _logger.LogInformation("Battery voltage within acceptable range: {Voltage} mV", batteryVoltage);
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"BAT+ voltage within range: {batteryVoltage}mV    2, 0, 10";
                    await SaveFaliedTest(testID, "Battery Voltage Within Limits");
                }
                ;
                _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
                if (testResult == null)
                {
                    _logger.LogError("No test result found in database for Test ID {TestID}", testID);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = "No record found for this Test ID    2, 0, 10";
                    return testResult;
                }
                 await _repo.UpdateTestResult(testResults);
                _logger.LogInformation("Battery voltage test completed successfully for Test ID {TestID}.", testID);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "Battery voltage conversion failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Voltage reading conversion error.    2, 0, 10";
                await SaveFaliedTest(testID, "Voltage conversion error");
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "Null reference encountered during battery voltage measurement for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Null reference error in measurement logic.    2, 0, 10";
                await SaveFaliedTest(testID, "Null reference error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while measuring battery voltage for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Unexpected error: {ex.Message}    2, 0, 10";
                await SaveFaliedTest(testID, "Unexpected measurement error ");
            }


            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ DCS01 Battery Voltage Measurement Completed for Test ID {TestID}", testID);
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

//    _logger.LogInformation("────────────────────────────────────────────────────────────");
//    _logger.LogInformation("▶ Starting DCS01 Measure Battery Input Voltage");
//    _logger.LogInformation("────────────────────────────────────────────────────────────");
//    _logger.LogInformation("Test ID: {TestID}", testID);
//    var databaseTestResult = await _repo.GetTestResultByTestId(testID);

//    try
//    {
//        _logger.LogInformation("Checking if internal board is active...");
//        var databaseTestResult = await _repo.GetTestResultByTestId(testID);

//        if (_internalRFSerialAdapter == null)
//        {
//            _logger.LogWarning("Internal RF Serial Adapter is not initialized before measuring battery voltage.");

//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = "Board Communication Error";

//            await SaveFaliedTest(testID, "Board Communication Error");
//            return testResult;
//        }

//        _logger.LogInformation("Internal board detected and active. Measuring voltage...");

//        int batteryVoltage = Convert.ToInt32(_internalRFSerialAdapter.GetBatVoltage());
//        _logger.LogInformation("Raw battery voltage reading: {Voltage} mV", batteryVoltage);

//        //int normalizedVoltage = batteryVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
//        //databaseTestResult.DCS01MeasureBatteryInputVoltage = normalizedVoltage;

//        _logger.LogInformation("Battery voltage: {Voltage} mV", batteryVoltage);

//        int minValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MinValue;
//        int maxValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MaxValue;
//        _logger.LogInformation("------------------------------------ok up to here-----------------------------------");
//        if (batteryVoltage > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
//        {
//            _logger.LogWarning("Battery voltage too HIGH: {Voltage} mV (Max: {Max})", maxValue);
//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = $"BAT+ voltage too high: {batteryVoltage}mV";
//            await SaveFaliedTest(testID, "BAT+ voltage too high");
//        }
//        else if (batteryVoltage < minValue)
//        {
//            _logger.LogWarning("Battery voltage too LOW: {Voltage} mV (Min: {Min})", minValue);
//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = $"BAT+ voltage too low: {batteryVoltage}mV";
//            await SaveFaliedTest(testID, "BAT+ voltage too low");
//        }
//        else
//        {
//            _logger.LogInformation("Battery voltage within acceptable range: {Voltage} mV", batteryVoltage);
//            testResult.TestStatus = TestStatus.Passed;
//            testResult.Result = $"BAT+ voltage within range: {batteryVoltage}mV";
//            //await SaveFaliedTest(testID, "Battery Voltage Within Limits");
//        }
//        ;
//        _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
//        if (databaseTestResult == null)
//        {
//            _logger.LogError("No test result found in database for Test ID {TestID}", testID);
//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = "No record found for this Test ID";
//            return testResult;
//        }
//       // await _repo.UpdateTestResult(databaseTestResult);
//        _logger.LogInformation("Battery voltage test completed successfully for Test ID {TestID}.", testID);
//    }
//    catch (FormatException ex)
//    {
//        _logger.LogError(ex, "Battery voltage conversion failed for Test ID {TestID}.", testID);
//        testResult.TestStatus = TestStatus.Failed;
//        testResult.Result = "Voltage reading conversion error.";
//        await SaveFaliedTest(testID, "Voltage conversion error");
//    }
//    catch (NullReferenceException ex)
//    {
//        _logger.LogError(ex, "Null reference encountered during battery voltage measurement for Test ID {TestID}.", testID);
//        testResult.TestStatus = TestStatus.Failed;
//        testResult.Result = "Null reference error in measurement logic.";
//        await SaveFaliedTest(testID, "Null reference error");
//    }
//    catch (Exception ex)
//    {
//        _logger.LogError(ex, "Unexpected error occurred while measuring battery voltage for Test ID {TestID}.", testID);
//        testResult.TestStatus = TestStatus.Failed;
//        testResult.Result = $"Unexpected error: {ex.Message}";
//        await SaveFaliedTest(testID, "Unexpected measurement error");
//    }


//    _logger.LogInformation("────────────────────────────────────────────────────────────");
//    _logger.LogInformation("▶ DCS01 Battery Voltage Measurement Completed for Test ID {TestID}", testID);
//    _logger.LogInformation("────────────────────────────────────────────────────────────");

//    await _repo.UpdateTestResult
//   (databaseTestResult);
//    return testResult;
//}
//public async Task<TestResultDTO> dcs01MeasureBatteryInputVoltage(TestResultDTO testResult, Guid testID)
//{
//    _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@DCS01Measure Battery Input Voltage@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//    _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
//    _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

//    ////Not Working !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!1
//    //_logger.LogInformation("$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$$");
//    //_logger.LogInformation("Set Internal Baseboard for SVR JIG - 0,0,1 Responce  = 0,1");
//    //_logger.LogInformation("!!!!!!!!!!!!!!!!!!! COMMAND DOES NOT WORK, NEEDS TO CHECK!!!!!!!!!!!!!!!!!!!!!!!!!");
//    //_internalRFSerialAdapter.TuneBaseBoardForSVR();
//    //_logger.LogInformation($"$$$$$$$$$Responce  = commanf executes without responce");
//    ////!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

//    _logger.LogInformation($" Test ID --------------------------------------------------- {testID}     ");

//    _logger.LogInformation("Check if Internal Board is acrive.");
//    var databaseTestResult = await _repo.GetTestResultByTestId(testID);

//    if (_internalRFSerialAdapter == null)
//    {
//        _logger.LogInformation("Internal RF Serial Adapter is not initialized before measuring battery voltage.");

//        testResult.TestStatus = TestStatus.Failed;
//        testResult.Result = $"Board Communication Error";
//      //  await SaveFaliedTest(testID, $"Board Communication Error");
//        return testResult;
//    }
//    else
//    {
//        _logger.LogInformation("Internal Board is acrive.");

//        int BatteryVoltage = Convert.ToInt32(_internalRFSerialAdapter.GetBatVoltage());

//        databaseTestResult.DCS01MeasureBatteryInputVoltage = BatteryVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
//        _logger.LogInformation($"-------------------------------------Battery Voltage  = {BatteryVoltage}");

//        if (databaseTestResult.DCS01MeasureBatteryInputVoltage > _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MaxValue)
//          //  if (BatteryVoltage > _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MaxValue)
//            {
//            _logger.LogInformation($"Test Failed -Battery Voltage High  = {BatteryVoltage}   ");
//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = $"BAT+ voltage too high: {BatteryVoltage}mV";
//            await SaveFaliedTest(testID, $"BAT+ voltage too high");
//        }
//        else if (databaseTestResult.DCS01MeasureBatteryInputVoltage < _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MinValue)
//       // else if (BatteryVoltage < _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MinValue)

//                {
//            _logger.LogInformation($"Test Failed -Battery Voltage Low = {BatteryVoltage}   ");
//            testResult.TestStatus = TestStatus.Failed;
//            testResult.Result = $"BAT+ voltage too low: {BatteryVoltage}mV";
//            await SaveFaliedTest(testID, $"BAT+ voltage too low");
//        }
//        else
//        {
//            _logger.LogInformation($"Test Passed  = {BatteryVoltage}   ");
//            testResult.TestStatus = TestStatus.Passed;
//            testResult.Result = $"BAT+ Voltage within range: {BatteryVoltage}mV";
//        }

//        await _repo.UpdateTestResult
//        (databaseTestResult);

//        return testResult;
//    }
//}

//private async Task SaveFaliedTest(Guid testId, string _failReason)
//        {
//            var test = await _repo.GetTestById(testId);

//            test.TestResult = _failReason;
//            test.PassedTests = false;
//            _logger.LogInformation($"Save Failed Reason      {test.TestResult}");
//            await _repo.UpdateTest(test);
//        }

//    }
//}
