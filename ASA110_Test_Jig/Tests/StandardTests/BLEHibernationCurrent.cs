using ASA110_Test_Jig.Orchestrator_s;
using CliWrap;
using CliWrap.Buffered;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;

//BLE - Hibernation Current

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BLEHibernationCurrent
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<BLEHibernationCurrent> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly GPIOOrchestrator _gpioOrchestrator;


        public BLEHibernationCurrent(IOptions<JSONConfiguration> jsonConfiguration,
           TestJigRepository testJigRepository, 
           ILogger<BLEHibernationCurrent> logger,
           InternalRFSerialAdapter internalRFSerialAdapter,
           GPIOOrchestrator gpioOrchestrator
           )
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _logger = logger;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> blehibernationCurrent(TestResultDTO testResult, Guid testID)
        {
            _logger.LogInformation("--------------------------------------------------------------------------------------------");
            _logger.LogInformation("---------------------------------------HibernationCurrent--------------");
            _logger.LogInformation("--------------------------------------------------------------------------------------------");

            var newTestResult = await _repo.GetTestResultByTestId(testID);

            _gpioOrchestrator.EnableExternalRFPower();
            _gpioOrchestrator.ToggleExternalRFPower();
            Thread.Sleep(1000);
            _gpioOrchestrator.EnableStLink();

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

                _logger.LogInformation("Internal board detected and active. Measuring hibernate current...");

                // --------- Hibernate MiniTag ---------

                var pythonCmd = "python3";
                var hibernateResult = await Cli.Wrap(pythonCmd)
                    .WithArguments("/home/testjig/svr-test-jig/program.py -r -t3")
                    .WithValidation(CommandResultValidation.None)
                    .ExecuteBufferedAsync();

                string rawOutput = hibernateResult.StandardOutput ?? string.Empty;
                _logger.LogInformation("Raw hibernate output: {Output}", rawOutput);

                // Extract response
                var match = System.Text.RegularExpressions.Regex.Match(
                    rawOutput,
                    "Start Current Measurement"
                );

                string hibernateOutput = match.Success ? match.Value : null;

                if (string.IsNullOrWhiteSpace(hibernateOutput))
                {
                    _logger.LogInformation("No valid BLE hibernate output found: {Output}", hibernateOutput);
                    testResult.Result = "BLE hibernation failed";
                    testResult.TestStatus = TestStatus.Failed;
                    await SaveFaliedTest(testID, "Failed to enter BLE hibernate mode");
                    return testResult;
                }
                else
                {
                    _logger.LogInformation("BLE hibernate output: {Output}", hibernateOutput);
                }

                // Take current reading
                _gpioOrchestrator.DisableStLink();
                Thread.Sleep(1000);
                int HibernationCurrent = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurement());
                newTestResult.HibernationCurrent = HibernationCurrent + _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.ShutdownCurrentConsumptionNormalizationValue;
                _logger.LogInformation("Hibernation Current: {ImaxShutdown} uA [{HibCurr}]", newTestResult.ImaxShutdown, HibernationCurrent);
                _gpioOrchestrator.EnableStLink();

                if (newTestResult.HibernationCurrent > _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption)
                {
                    _logger.LogWarning($"BLE Hibernation Current too high: {newTestResult.HibernationCurrent}");
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"BLE Hibernation Current: {newTestResult.HibernationCurrent} uA";
                    await SaveFaliedTest(testID, "BLEHibernationCurrent");
                }
                else
                {
                    _logger.LogInformation("HibernationCurrent within acceptable range: {Voltage} uA", newTestResult.HibernationCurrent);
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"BLE Hibernation Current: {newTestResult.HibernationCurrent} uA";
                }
                
                _logger.LogInformation("------------------await _repo.UpdateTestResult(databaseTestResult)------------------------");
                if (newTestResult == null)
                {
                    _logger.LogError("No test result found in database for Test ID {TestID}", testID);
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = "No DB record for Test ID";
                    return testResult;
                }

                await _repo.UpdateTestResult(newTestResult);
                _logger.LogInformation("HibernationCurrent test completed successfully for Test ID {TestID}.", testID);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "HibernationCurrent conversion failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "HibernationCurrent reading conversion error.";
                await SaveFaliedTest(testID, "HibernationCurrent conversion error");
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "Null reference encountered during HibernationCurrent measurement for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = "Null reference error in HibernationCurrent measurement logic.";
                await SaveFaliedTest(testID, "Null reference error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while measuring HibernationCurrent for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"BLE hibernation current exception: {ex.Message}";
                await SaveFaliedTest(testID, "BLE hibernation current exception");
            }


            _logger.LogInformation("────────────────────────────────────────────────────────────");
            _logger.LogInformation("▶ HibernationCurrent Completed for Test ID {TestID}", testID);
            _logger.LogInformation("────────────────────────────────────────────────────────────");

            await _repo.UpdateTestResult(newTestResult);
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

