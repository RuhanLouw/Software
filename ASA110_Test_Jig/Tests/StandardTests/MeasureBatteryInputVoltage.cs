using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class MeasureBatteryInputVoltage
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly ILogger<MeasureBatteryInputVoltage> _logger;

        public MeasureBatteryInputVoltage(IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository, 
            InternalRFSerialAdapter internalRFSerialAdapter,
            ILogger<MeasureBatteryInputVoltage> logger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _logger = logger;
        }

        public async Task<TestResultDTO> MeasureInputVoltage(TestResultDTO testResult, Guid testID)
        {
            var databaseTestResult = await _repo.GetTestResultByTestId(testID);

            databaseTestResult.BatteryVoltage = _internalRFSerialAdapter.GetBatVoltage() + _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.Normalization;

            //Verify the values and set return values
            if (databaseTestResult.BatteryVoltage > _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue)
            {
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"BAT+ voltage too high: {databaseTestResult.BatteryVoltage}mV";
                await SaveFaliedTest(testID, $"BAT+ voltage too high");
            }
            else if (databaseTestResult.BatteryVoltage < _jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MinValue)
            {
                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"BAT+ voltage too low: {databaseTestResult.BatteryVoltage}mV";
                await SaveFaliedTest(testID, $"BAT+ voltage too low");
            }
            else
            {
                testResult.TestStatus = TestStatus.Passed;
                testResult.Result = $"BAT+ Voltage within range: {databaseTestResult.BatteryVoltage}mV";
            }
            await _repo.UpdateTestResult
(databaseTestResult);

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

