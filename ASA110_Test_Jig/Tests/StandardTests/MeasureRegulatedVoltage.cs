using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class MeasureRegulatedVoltage
    {
        private readonly TestJigRepository _repo;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly JSONConfiguration _jSONConfiguration;
        private readonly ILogger<MeasureRegulatedVoltage> _logger;

        public MeasureRegulatedVoltage(IOptions<JSONConfiguration> jSONConfiguration,
            TestJigRepository repo,
            InternalRFSerialAdapter internalRFSerialAdapter,
            ILogger<MeasureRegulatedVoltage> logger)
        {
            _jSONConfiguration = jSONConfiguration.Value;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _repo = repo;
            _logger = logger;
        }

        public async Task<TestResultDTO> MeasureRegulatedVoltages(TestResultDTO testResult, Guid testID)
        {
            var test = await _repo.GetTestResultByTestId(testID);

            try
            {

                test.VoltageMCU = _internalRFSerialAdapter.Get3V3Voltage() + _jSONConfiguration.TestThresholds.MeasureRegulatedVoltage.Normalization;

                //Verify the values and set return values
                if (test.VoltageMCU > _jSONConfiguration.TestThresholds.MeasureRegulatedVoltage.MaxValue)
                {
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Regulated voltage too high: {test.VoltageMCU} mV";
                    await SaveFaliedTest(testID, $"Regulated voltage too high");
                }
                else if (test.VoltageMCU < _jSONConfiguration.TestThresholds.MeasureRegulatedVoltage.MinValue)
                {
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Regulated voltage too low: {test.VoltageMCU} mV";
                    await SaveFaliedTest(testID, $"Regulated voltage too low");
                }
                else
                {
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"Regulated voltage: {test.VoltageMCU} mV";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Regulated voltage reading failed for Test ID {TestID}.", testID);
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Regulated voltage reading failed: {ex.Message}";
                await SaveFaliedTest(testID, "Regulated volatge measurement error");
            }

            await _repo.UpdateTestResult(test);
            return testResult;
        }

        private async Task SaveFaliedTest(Guid testId, string faileReason)
        {
            var test = await _repo.GetTestById(testId);

            test.TestResult = faileReason;
            test.PassedTests = false;

            await _repo.UpdateTest(test);
        }
    }
}
