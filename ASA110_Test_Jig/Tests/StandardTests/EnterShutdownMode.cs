using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.ConfigurationData.TestConfiguration.TestThresholds;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class EnterShutdownMode
    {
        private readonly TestJigRepository _repo;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly ILogger<EnterShutdownMode> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;

        public EnterShutdownMode(ExternalRFSerialAdapter externalRFSerialAdapter,
            ILogger<EnterShutdownMode> logger, 
            GPIOOrchestrator gpioOrchestrator,
            InternalRFSerialAdapter internalRFSerialAdapter,
            IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository repo)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _repo = repo;
        }

        public async Task<TestResultDTO> ShutDownDevice(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@ SFX Shutdown Mode  @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            // Old behavior retained for traceability:
            // this method used to fetch test results here because it also measured and stored shutdown current.
            // var newtestResults = await _repo.GetTestResultByTestId(testID);

            Thread.Sleep(1000);
            _externalRFSerialAdapter.EnterShutdownMode();

            //Wait for the device to enter shutdown mode
            Thread.Sleep(2000);

            try
            {
                //Device can take a while to shutdown so retry a few times
                for (int i = 0; i < 10; i++)
                {
                    _externalRFSerialAdapter.EnterShutdownMode();
                    Thread.Sleep(500);
                }

                test.Result = "Unable to enter shutdown mode";
                test.TestStatus = TestStatus.Failed;

                //Reset the device to ensure the st link can write to it
                _gpioOrchestrator.ToggleExternalRFReset();

                return test;
            }
            catch (TimeoutException)
            {
                // Old behavior: this timeout path measured shutdown current here and marked the step as passed
                // without validating the reading against the configured thresholds.
                // Retained for traceability during the shutdown-current refactor.
                //_gpioOrchestrator.DisableStLink();
                //Thread.Sleep(1000);
                ////int ShutdownCurrent = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurementLowCurrent());
                //int ShutdownCurrent = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurement()) +
                //    _jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.ShutdownCurrentConsumptionNormalizationValue;
                //_logger.LogInformation("Shutdown Current: {current} uA", ShutdownCurrent);
                //_gpioOrchestrator.EnableStLink();
                //
                //newtestResults.ImaxShutdown = ShutdownCurrent;
                //test.Result = $"Shutdown current: {ShutdownCurrent} uA";
                //test.TestStatus = TestStatus.Passed;
                //await _repo.UpdateTestResult(newtestResults);

                test.Result = "Device entered shutdown mode";
                test.TestStatus = TestStatus.Passed;
                return test;
            }
        }
    }
}
