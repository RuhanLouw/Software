using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;

//"DCS01ProtectedInputVoltage": true, //  "(" [ "VoltageProtection" ] ")",: null,

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01ProtectedInputVoltage
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<DCS01ProtectedInputVoltage> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

        public DCS01ProtectedInputVoltage(IOptions<JSONConfiguration> jsonConfiguration,
           TestJigRepository testJigRepository, ILogger<DCS01ProtectedInputVoltage> logger,
           ILogger<InternalRFSerialAdapter> internalRFLogger, PhoenixSerialAdapter phoenixAdapter)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }

        public async Task<TestResultDTO> dcs01ProtectedInputVoltage(TestResultDTO testResult, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@DCS01Measure Protected Input Voltage     2, 2,10 @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            _logger.LogInformation($" Test ID --------------------------------------------------- {testID}     ");
            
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

                _logger.LogInformation("Internal board detected and active. Measuring voltage... 2, 2, 10");

                int ProtectedVoltage = Convert.ToInt32(_internalRFSerialAdapter.Get3V3Voltage());

                testResults.DSC01InputVoltage = ProtectedVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
                

                _logger.LogInformation("Raw Protected voltage reading: {Voltage} mV", ProtectedVoltage);
                _logger.LogInformation("Protected Voltage : 2, 1, 10");


                _logger.LogInformation("Protected voltage: {Voltage} mV", ProtectedVoltage);

                int minValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MinValue;
                int maxValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MaxValue;

                _logger.LogInformation("------------------------------------ok up to here-----------------------------------");

                if (ProtectedVoltage > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
                {
                    _logger.LogWarning("Protected voltage too HIGH: {Voltage} mV (Max: {Max})", maxValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Protected voltage too high: {ProtectedVoltage}mV       2, 2,10 ";
                    await SaveFaliedTest(testID, "Protected voltage too high");
                }
                else if (ProtectedVoltage < minValue)
                {
                    _logger.LogWarning("Protected voltage too LOW: {Voltage} mV (Min: {Min})", minValue);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Protected voltage too low: {ProtectedVoltage}mV       2, 2,10 ";
                    await SaveFaliedTest(testID, "Protected voltage too low");
                }
                else
                {
                    _logger.LogInformation("Protected voltage within acceptable range: {Voltage} mV", ProtectedVoltage);
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"BAT+ voltage within range: {ProtectedVoltage}mV   2, 2,10 ";
                    await SaveFaliedTest(testID, "Protected Voltage Within Limits");
                }
                ;
                _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
                if (testResult == null)
                {
                    _logger.LogError("No test result found in database for Test ID {TestID}", testID);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = "No record found for this Test ID      2, 2,10 ";
                    return testResult;
                }
                await _repo.UpdateTestResult(testResults);
                _logger.LogInformation("Protected voltage test completed successfully for Test ID {TestID}.", testID);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "Protected voltage conversion failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Voltage reading conversion error.       2, 2,10 ";
                await SaveFaliedTest(testID, "Voltage conversion error");
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "Null reference encountered during Protected voltage measurement for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Null reference error in measurement logic.       2, 2,10 ";
                await SaveFaliedTest(testID, "Null reference error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while measuring Protected voltage for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Unexpected error: {ex.Message}       2, 2,10 ";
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