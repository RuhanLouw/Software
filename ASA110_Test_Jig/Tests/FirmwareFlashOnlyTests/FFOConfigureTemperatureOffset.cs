using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests
{
    public class FFOConfigureTemperatureOffset
    {
        private readonly ILogger<FFOConfigureTemperatureOffset> _logger;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _poenixSerialAdapter;
        private readonly TestJigRepository _repo;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;

        public FFOConfigureTemperatureOffset(TestJigRepository repo, PhoenixSerialAdapter poenixSerialAdapter, IOptions<JSONConfiguration> options, ILogger<FFOConfigureTemperatureOffset> logger, ExternalRFSerialAdapter externalRFSerialAdapter)
        {
            _repo = repo;
            _poenixSerialAdapter = poenixSerialAdapter;
            _jsonConfiguration = options.Value;
            _logger = logger;
            _externalRFSerialAdapter = externalRFSerialAdapter;
        }

        public async Task<TestResultDTO> TuneTemperature(TestResultDTO test, Guid testID)
        {
            var testResult = await _repo.GetTestResultByTestId(testID);

            for (int i = 0; i < 4; i++)
            {
                _poenixSerialAdapter.GetProbeTemperature();
                Thread.Sleep(50);
            }

            for (int i = 0; i < 4; i++)
            {
                //Get the current PCB temperature
                float externalTemp = _externalRFSerialAdapter.GetAverageTemperature();

                //Get the probe temperature and apply the temperature offset configured for each jig
                float probeTemp = _poenixSerialAdapter.GetProbeTemperature() + _jsonConfiguration.TestThresholds.ConfigureTemperatureOffset.TemperatureNormalizationValue;

                //Get the current offset
                float currentoffset = _externalRFSerialAdapter.GetTemperatureOffset(); ;

                _logger.LogInformation($"Probe temp: {probeTemp}");
                _logger.LogInformation($"ExternalTemp: {externalTemp}");
                _logger.LogInformation($"Current offset: {currentoffset}");

                var offset = probeTemp - externalTemp + currentoffset;
                testResult.TemperatureOffset = offset;

                _logger.LogInformation($"Calculated temperature offset before tuning: {offset}");

                _externalRFSerialAdapter.SetTemperatureOffset(offset);

                //Get the current PCB temperature
                externalTemp = _externalRFSerialAdapter.GetAverageTemperature();

                //Get the probe temperature and apply temperature offset configured for each jig
                probeTemp = _poenixSerialAdapter.GetProbeTemperature() + _jsonConfiguration.TestThresholds.ConfigureTemperatureOffset.TemperatureNormalizationValue;

                _logger.LogInformation($"Calculated temperature offset after tuning: {probeTemp - externalTemp}");
                if (Math.Abs(probeTemp - externalTemp) < _jsonConfiguration.TestThresholds.ConfigureTemperatureOffset.MaxTemperatureDeviationAfterTuning)
                {
                    await _repo.UpdateTestResult(testResult);
                    test.Result = $"Temperature offset has been tuned to: {offset}";
                    test.TestStatus = TestStatus.Passed;
                    break;
                }
                else
                {
                    test.Result = $"Temperature offset too high after tuning: {probeTemp - externalTemp}";
                    test.TestStatus = TestStatus.Failed;
                }
            }

            return test;
        }
    }
}
