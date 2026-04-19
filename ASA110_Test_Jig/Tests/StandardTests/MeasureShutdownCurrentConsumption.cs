using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class MeasureShutdownCurrentConsumption
    {
        private readonly ILogger<MeasureShutdownCurrentConsumption> _logger;
        private readonly PhoenixSerialAdapter _phoenixSerialAdapter;
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public MeasureShutdownCurrentConsumption(IOptions<JSONConfiguration> options, TestJigRepository repo, PhoenixSerialAdapter phoenixSerialAdapter, ILogger<MeasureShutdownCurrentConsumption> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _jsonConfiguration = options.Value;
            _repo = repo;
            _phoenixSerialAdapter = phoenixSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> MeasureShutdown(TestResultDTO test, Guid testID)
        {
            var newTestResult = await _repo.GetTestResultByTestId(testID);

            //Measure the listen mode current consumption we disconnect the ST link during this
            _gpioOrchestrator.DisableStLink();
            //Wait for the devices current consumption to decrease
            Thread.Sleep(5000);
            newTestResult.ImaxShutdown = _phoenixSerialAdapter.GetCurrentMeasurementLowCurrent() + _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.ShutdownCurrentConsumptionNormalizationValue;
            _gpioOrchestrator.EnableStLink();

            //Reset the device to ensure the st link can write to it
            _gpioOrchestrator.ToggleExternalRFReset();

            //Verify the values and set return values
            if (newTestResult.ImaxShutdown > _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption)
            {
                test.TestStatus = TestStatus.Failed;
                test.Result = $"Shutdown current consumption too high: {newTestResult.ImaxShutdown}µA";
                await SaveFaliedTest(testID, $"Shutdown current consumption too high");
            }
            else if (newTestResult.ImaxShutdown < _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MinShutdownCurrentConsumption)
            {
                test.TestStatus = TestStatus.Failed;
                test.Result = $"Shutdown current consumption too low: {newTestResult.ImaxShutdown}µA";
                await SaveFaliedTest(testID, $"Shutdown current consumption too low");
            }
            else
            {
                test.TestStatus = TestStatus.Passed;
                test.Result = $"Shutdown current consumption within range: {newTestResult.ImaxShutdown}µA";
            }

            await _repo.UpdateTestResult(newTestResult);
            return test;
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
