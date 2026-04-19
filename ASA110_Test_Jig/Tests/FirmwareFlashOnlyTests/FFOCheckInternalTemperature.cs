using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests
{
    public class FFOCheckInternalTemperature
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly InternalRFSerialAdapter _rfSerialAdapter;
        private readonly ILogger<FFOCheckInternalTemperature> _logger;

        public FFOCheckInternalTemperature(IOptions<JSONConfiguration> jsonConfiguration, TestJigRepository repo, InternalRFSerialAdapter rfSerialAdapter, ILogger<FFOCheckInternalTemperature> logger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = repo;
            _rfSerialAdapter = rfSerialAdapter;
            _logger = logger;
        }

        public async Task<TestResultDTO> CheckTheInternalTemperature(TestResultDTO test, Guid testID)
        {
            try
            {
                //Login and enter production mode
                _rfSerialAdapter.FlushBuffer();
                _rfSerialAdapter.LoginToSerialDebugInterface(@"000000");
                _rfSerialAdapter.FlushBuffer();
                _rfSerialAdapter.EnterProductionMode();

                var newtestResults = await _repo.GetTestResultByTestId(testID);

                newtestResults.InternalTemperature = _rfSerialAdapter.GetTemperature() + _jsonConfiguration.TestThresholds.CheckInternalTemperature.InternalTemperatureNormalizationValue;

                //Verify the values and set return values
                if (newtestResults.InternalTemperature > _jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature)
                {
                    _logger.LogInformation(_jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature.ToString());
                    _logger.LogInformation($"Read result: {newtestResults.InternalTemperature}");
                    test.TestStatus = TestStatus.Failed;
                    test.Result = $"Internal temperature too high: {newtestResults.InternalTemperature} °C";
                    await SaveFaliedTest(testID, "Internal temperature too high");
                }
                else
                {
                    test.TestStatus = TestStatus.Passed;
                    test.Result = $"Internal temperature within range: {newtestResults.InternalTemperature} °C";
                }

                await _repo.UpdateTestResult(newtestResults);
                return test;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.ToString());
                test.TestStatus = TestStatus.Failed;
                test.Result = "Exception occurred";
                return test;
            }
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
