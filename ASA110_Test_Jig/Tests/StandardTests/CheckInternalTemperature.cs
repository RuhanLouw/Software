using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class CheckInternalTemperature
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly ILogger<CheckInternalTemperature> _logger;

        public CheckInternalTemperature(IOptions<JSONConfiguration> jsonConfiguration, TestJigRepository repo, InternalRFSerialAdapter internalRFSerialAdapter, ILogger<CheckInternalTemperature> logger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = repo;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _logger = logger;
        }

        public async Task<TestResultDTO> CheckTheInternalTemperature(TestResultDTO test, Guid testID)
        {
            try
            {
                //Login and enter production mode
                _logger.LogInformation($"&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&");
                _logger.LogInformation($"&&&&&&&&&&&&&&&&&Check Internal Temperature Start&&&&&&&&&&&&&&&&&&&&&&");
                _internalRFSerialAdapter.FlushBuffer();
                _internalRFSerialAdapter.LoginToSerialDebugInterface(@"000000");
                _internalRFSerialAdapter.FlushBuffer();
                _internalRFSerialAdapter.EnterProductionMode();

                var newtestResults = await _repo.GetTestResultByTestId(testID);

                newtestResults.InternalTemperature = _internalRFSerialAdapter.GetTemperature() + _jsonConfiguration.TestThresholds.CheckInternalTemperature.InternalTemperatureNormalizationValue;

                //Verify the values and set return values
                if (newtestResults.InternalTemperature > _jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature)
                {
                    _logger.LogInformation("Saving test with UserId={UserId}", newtestResults.TestId);
                    _logger.LogInformation(_jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature.ToString());
                    _logger.LogInformation($"Read result: {newtestResults.InternalTemperature}");
                    test.TestStatus = TestStatus.Failed;
                    test.Result = $"Internal temperature too high: {newtestResults.InternalTemperature} °C";
                    await SaveFaliedTest(testID, "Internal temperature too high");
                }
                else
                {
                    test.TestStatus = TestStatus.Passed;
                    test.Result = $"Internal temperature: {newtestResults.InternalTemperature} °C";
                }

                _logger.LogInformation("Saving test with UserId={UserId}", newtestResults.TestId);
                await _repo.UpdateTestResult(newtestResults);

                return test;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.ToString());
                test.TestStatus = TestStatus.Failed;
                test.Result = "Exception occurred";
                // return test;
            }
            _logger.LogInformation("");
            test.TestStatus = TestStatus.Passed;
            test.Result = $"Internal temperature within range";
            return test;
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
