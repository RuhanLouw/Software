using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;

//BLE - Deep sleep current

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class DeepSleepCurrent
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<DeepSleepCurrent> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;


        public DeepSleepCurrent(IOptions<JSONConfiguration> jsonConfiguration,
           TestJigRepository testJigRepository, ILogger<DeepSleepCurrent> logger,
           ILogger<InternalRFSerialAdapter> internalRFLogger, PhoenixSerialAdapter phoenixAdapter)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }

        public async Task<TestResultDTO> deepSleepCurrent(TestResultDTO testResult, Guid testID)
        {
            _logger.LogInformation("--------------------------------------------------------------------------------------------");
            _logger.LogInformation("---------------------------------------DeepSleepCurrent--------------");
            _logger.LogInformation("--------------------------------------------------------------------------------------------");


            var databaseTestResult = await _repo.GetTestResultByTestId(testID);
            try
            {
                _logger.LogInformation("Checking if internal board is active...");

                if (_internalRFSerialAdapter == null)
                {
                    _logger.LogWarning("Internal RF Serial Adapter is not initialized before measuring Shut down current.");

                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = "Board Communication Error";

                    await SaveFaliedTest(testID, "Board Communication Error");
                    return testResult;
                }

                _logger.LogInformation("Internal board detected and active. Measuring current...");

                var newTestResult = await _repo.GetTestResultByTestId(testID);

                int DeepSleepCurrent = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurementLowCurrent());
                newTestResult.ImaxShutdown = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurementLowCurrent() + _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.ShutdownCurrentConsumptionNormalizationValue);

                _logger.LogInformation("DeepSleepCurrent", newTestResult);

                int normalizedVoltage = DeepSleepCurrent + _jsonConfiguration.TestThresholds.BDeepSleepCurrent.Normalization;
                databaseTestResult.DeepSleepCurrent = normalizedVoltage;
                 int minValue = _jsonConfiguration.TestThresholds.BDeepSleepCurrent.MinValue;
                 int maxValue = _jsonConfiguration.TestThresholds.BDeepSleepCurrent.MaxValue;


                //if (ShutdownCurrent > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
                if (newTestResult.ImaxShutdown > _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption)
                {
                    _logger.LogWarning($"DeepSleepCurrentH: {newTestResult.DeepSleepCurrent}");
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"DeepSleepCurrenth: {newTestResult.DeepSleepCurrent}mA";
                    await SaveFaliedTest(testID, "DeepSleepCurrent");
                }
                //else if (ShutdownCurrent < minValue)
                else if (newTestResult.ImaxShutdown < _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MinShutdownCurrentConsumption)
                {
                    _logger.LogWarning("DeepSleepCurrent", newTestResult.DeepSleepCurrent);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"DeepSleepCurrent {newTestResult.DeepSleepCurrent}mA";
                    await SaveFaliedTest(testID, "DeepSleepCurrent");
                }
                else
                {
                    _logger.LogInformation("DeepSleepCurrentt within acceptable range: {Voltage} mV", newTestResult.DeepSleepCurrent);
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"DeepSleepCurrent within range: {newTestResult.DeepSleepCurrent}mA";
                    await SaveFaliedTest(testID, "DeepSleepCurrent Within Limits");
                }
                ;
                _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
                if (databaseTestResult == null)
                {
                    _logger.LogError("No test result found in database for Test ID {TestID}", testID);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = "No record found for this Test ID";
                    return testResult;
                }
                 await _repo.UpdateTestResult(databaseTestResult);
                _logger.LogInformation("DeepSleepCurrent test completed successfully for Test ID {TestID}.", testID);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "DeepSleepCurrent conversion failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "DeepSleepCurrent reading conversion error.";
                await SaveFaliedTest(testID, "DeepSleepCurrent conversion error");
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "Null reference encountered during DeepSleepCurrent measurement for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Null reference error in measurement logic.";
                await SaveFaliedTest(testID, "Null reference error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while measuring DeepSleepCurrent for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Unexpected error: {ex.Message}";
                await SaveFaliedTest(testID, "Unexpected measurement error");
            }


            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ DeepSleepCurrent Completed for Test ID {TestID}", testID);
            _logger.LogInformation("────────────────────────────────────────────────────────────");

            await _repo.UpdateTestResult(databaseTestResult);
            return testResult;

            //_logger.LogInformation($"New Test Result : {newTestResult}");
            //// //Measure the listen mode current consumption we disconnect the ST link during this

            //_logger.LogInformation($"Disable ST Link");
            //_gpioOrchestrator.DisableStLink();

            ////Wait for the devices current consumption to decrease
            //Thread.Sleep(5000);
            //newTestResult.ImaxShutdown = _phoenixAdapter.GetCurrentMeasurementLowCurrent() + _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.ShutdownCurrentConsumptionNormalizationValue;


            //_logger.LogInformation($"Enable ST Link");
            //_gpioOrchestrator.EnableStLink();

            ////Reset the device to ensure the st link can write to it
            //_logger.LogInformation($"Toggle Extrernal RF Reset");
            //_gpioOrchestrator.ToggleExternalRFReset();

            ////Verify the values and set return values
            //if (newTestResult.ImaxShutdown > _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption)
            //{
            //    test.TestStatus = TestStatus.Failed;
            //    test.Result = $"Shutdown current consumption too high: {newTestResult.ImaxShutdown}µA";
            //    await SaveFaliedTest(testID, $"Shutdown current consumption too high");
            //}
            //else if (newTestResult.ImaxShutdown < _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MinShutdownCurrentConsumption)
            //{
            //    test.TestStatus = TestStatus.Failed;
            //    test.Result = $"Shutdown current consumption too low: {newTestResult.ImaxShutdown}µA";
            //    await SaveFaliedTest(testID, $"Shutdown current consumption too low");
            //}
            //else
            //{
            //    test.TestStatus = TestStatus.Passed;
            //    test.Result = $"Shutdown current consumption within range: {newTestResult.ImaxShutdown}µA";
            //}

            //await _repo.UpdateTestResult(newTestResult);
            //return test;
        }

        private async Task SaveFaliedTest(Guid testId, string failReason)
        {
            var test = await _repo.GetTestById(testId);

            test.TestResult = failReason;
            test.PassedTests = false;

            await _repo.UpdateTest(test);
        }
    }
}

