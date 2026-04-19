using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;


//at + jig = 2,4,x Get Current consumption with x being the amount of samples you want to take


namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01LowPowerCurrentConsumption
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        //private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<DCS01BatteryInputVoltage> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

        public DCS01LowPowerCurrentConsumption(IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository, ILogger<DCS01LowPowerCurrentConsumption> logger,
            ILogger<InternalRFSerialAdapter> internalRFLogger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            // _phoenixAdapter = phoenixAdapter;
            //_logger = Logger;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }

        public async Task<TestResultDTO> dcS01LowPowerCurrentConsumption(TestResultDTO testResult, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@DCS01dcS01Measure LowPower Current Consumption@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("at+jig=2,4,x tGet Current consumption with x being the amount of samples you want to take");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");


            _logger.LogInformation($" Test ID --------------------------------------------------- {testID}     ");
            
            _logger.LogInformation("Check if Internal Board is active.");
            var testResults = await _repo.GetTestResultByTestId(testID);

            if (_internalRFSerialAdapter == null)
            {
                _logger.LogInformation("Internal RF Serial Adapter is not initialized before measuring battery voltage.");

                testResult.TestStatus = TestStatus.Failed;
                testResult.Result = $"Board Communication Error";
                await SaveFaliedTest(testID, $"Board Communication Error");
                return testResult;
            }
            else
            {
                _logger.LogInformation("Internal Board is active.");
                _logger.LogInformation("Get low power measurement 2, 5, 10");
                int CurrentConsumption = Convert.ToInt32(_internalRFSerialAdapter.GetCurrentMeasurementLowCurrent());
                _logger.LogInformation($"low power measurement 2, 5, 10      Returns : {CurrentConsumption}");

                testResults.DSC01LowPowerCurrentConsumption = CurrentConsumption + _jsonConfiguration.TestThresholds.DCS01LowPowerCurrentConsumption.Normalization;
                _logger.LogInformation($"---------------------Current Consumption   = {CurrentConsumption}");
                   
                if (testResults.DSC01LowPowerCurrentConsumption > _jsonConfiguration.TestThresholds.DCS01LowPowerCurrentConsumption.MaxValue)
                {
                    _logger.LogInformation($"Test Failed Current Consumption  = {CurrentConsumption}   ");
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Current consumption" +
                        $" voltage too high: {testResults.DSC01LowPowerCurrentConsumption}mV";
                    await SaveFaliedTest(testID, $"Current Consumption too high");
                }
                else if (testResults.DSC01LowPowerCurrentConsumption < _jsonConfiguration.TestThresholds.DCS01LowPowerCurrentConsumption.MinValue)
                {
                    _logger.LogInformation($"Test Failed Current Consumption Low = {CurrentConsumption}   ");
                    testResult.TestStatus = TestStatus.Failed;
                    testResult.Result = $"Current Consumption too low: {testResults.DSC01LowPowerCurrentConsumption}mV";
                    await SaveFaliedTest(testID, $"Current consumption too low");
                }
                else
                {
                    _logger.LogInformation($"Test Passed  = {CurrentConsumption}   ");
                    testResult.TestStatus = TestStatus.Passed;
                    testResult.Result = $"Current consumption within range: {testResults.DSC01LowPowerCurrentConsumption}mV";
                }
              
            }
            await _repo.UpdateTestResult
            (testResults);

            return testResult;
        }
        private async Task SaveFaliedTest(Guid testId, string _failReason)
        {
            var test = await _repo.GetTestById(testId);

            test.TestResult = _failReason;
            test.PassedTests = false;
            _logger.LogInformation($"Save Failed Reason      {test.TestResult}");
            await _repo.UpdateTest(test);
        }
    }
}
