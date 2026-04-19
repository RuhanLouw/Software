using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Data;
using EFDataAccessLibrary.DataAccess;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01ShutdownCurrent
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<DCS01ShutdownCurrent> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly IDbContextFactory<TestJigContext> _contextFactory;

        public DCS01ShutdownCurrent(IOptions<JSONConfiguration> jsonConfiguration,
           TestJigRepository testJigRepository, ILogger<DCS01ShutdownCurrent> logger,
           ILogger<InternalRFSerialAdapter> internalRFLogger, PhoenixSerialAdapter phoenixAdapter,
           IDbContextFactory<TestJigContext> contextFactory)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
            // _dbFactory = dbFactory;
            _contextFactory = contextFactory;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }

        public async Task<TestResultDTO> dcs01ShutdownCurrent(TestResultDTO testResult, Guid testID)
        {
            _logger.LogInformation("--------------------------------------------------------------------------------------------");
            _logger.LogInformation("---------------------------------------DCS01ShutdownCurrent--------------");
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

                //int ShutdownCurrent = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurementLowCurrent());
                newTestResult.ImaxShutdown = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurementLowCurrent() + _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.ShutdownCurrentConsumptionNormalizationValue);

                _logger.LogInformation("Shutdown Current", newTestResult);

                //int normalizedVoltage = batteryVoltage + _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.Normalization;
                //databaseTestResult.DCS01MeasureBatteryInputVoltage = normalizedVoltage;
              // int minValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MinValue;
               // int maxValue = _jsonConfiguration.TestThresholds.DCS01MeasureBatteryInputVoltage.MaxValue;
                              
               
                //if (ShutdownCurrent > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
                if (newTestResult.ImaxShutdown > _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption)
                {
                    _logger.LogWarning($"Shut Down Current too HIGH: {newTestResult.ImaxShutdown}");
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Shut Down Current too high: {newTestResult.ImaxShutdown}mA";
                    await SaveFaliedTest(testID, "Shut Down Current too high");
                }
                //else if (ShutdownCurrent < minValue)
                else if (newTestResult.ImaxShutdown < _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MinShutdownCurrentConsumption)
                {
                    _logger.LogWarning("Shut Down Current too LOW: {Voltage} mV (Min: {Min})", newTestResult.ImaxShutdown);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Shut Down Current too low: {newTestResult.ImaxShutdown}mA";
                    await SaveFaliedTest(testID, "Shut Down Current too low");
                }
                else
                {
                    _logger.LogInformation("Shut Down Current within acceptable range: {Voltage} mV", newTestResult.ImaxShutdown);
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"Shut Down Current within range: {newTestResult.ImaxShutdown}mA";
                    //await SaveFaliedTest(testID, "Battery Voltage Within Limits");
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
                // await _repo.UpdateTestResult(databaseTestResult);
                _logger.LogInformation("Shut Down Current test completed successfully for Test ID {TestID}.", testID);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "Shut Down Current conversion failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Shut down Current reading conversion error.";
                await SaveFaliedTest(testID, "Shut Down conversion error");
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "Null reference encountered during Shut Down Current measurement for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Null reference error in measurement logic.";
                await SaveFaliedTest(testID, "Null reference error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while measuring Shut down Current for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Unexpected error: {ex.Message}";
                await SaveFaliedTest(testID, "Unexpected measurement error");
            }

          
            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ DCS01 Shut Down Current Completed for Test ID {TestID}", testID);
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

        public void RunTest()
        {
            using var context = _contextFactory.CreateDbContext();
            // Now you can query TestResults table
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
