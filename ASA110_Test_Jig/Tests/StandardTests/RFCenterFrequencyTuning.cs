using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class RFCenterFrequencyTuning
    {
        private readonly ILogger<RFCenterFrequencyTuning> _logger;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly PhoenixSerialAdapter _phoenixSerialAdapter;
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguraion;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public RFCenterFrequencyTuning(TestJigRepository repo, ExternalRFSerialAdapter externalRFSerialAdapter, ILogger<RFCenterFrequencyTuning> logger, IOptions<JSONConfiguration> options, PhoenixSerialAdapter phoenixSerialAdapter, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _jsonConfiguraion = options.Value;
            _phoenixSerialAdapter = phoenixSerialAdapter;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> TuneFrequency(TestResultDTO test, Guid testID)
        {
            var newtestResults = await _repo.GetTestResultByTestId(testID);
            var rtlAdapter = new RTLSDRAdapter((uint)_jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.CenterFrequency, 250_000, 1_000_000, 2 * 65_536);
            int initialOffset = 22500;

            try
            {
                //Start the transmission to measure current consumption
                _externalRFSerialAdapter.SetRFPowerLevels(13);
                _externalRFSerialAdapter.FlushBuffer();

                //Set a initial offset
                _externalRFSerialAdapter.ConfigureFrequencyCalibrationOffset(initialOffset);

                _externalRFSerialAdapter.StartCWTransmission();

                //Wait for the CW to start. 
                await Task.Delay(500);
                newtestResults.ImaxTX14 = _phoenixSerialAdapter.GetCurrentMeasurement() + _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.ConstantWaveCurrentConsumptionNormalizationValue;

                if (newtestResults.ImaxTX14 < _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.MinConstantWaveCurrentConsumption)
                {
                    test.Result = $"14dbm current consumption too low: {newtestResults.ImaxTX14}mA";
                    test.TestStatus = TestStatus.Failed;

                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }
                else if (newtestResults.ImaxTX14 > _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.MaxConstantWaveCurrentConsumption)
                {
                    test.Result = $"14dbm current consumption too high: {newtestResults.ImaxTX14}mA";
                    test.TestStatus = TestStatus.Failed;

                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }

                var dongleresults = new FrequencyAndPowerLevels();

                for (int i = 0; i < 3; i++)
                {
                    _externalRFSerialAdapter.FlushBuffer();
                    //Get the power level and frequency(power levels are averaged for the first test and not the rest to limit the amount of time spent)

                    dongleresults = rtlAdapter.getAveragePeakRFFrequency();
                    dongleresults.PowerLevels = dongleresults.PowerLevels + _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.ConstantWaveRFPowerNormalizationValue;

                    newtestResults.RFTXLevel14 = (int)dongleresults.PowerLevels;
                    _logger.LogInformation($"RFTX level 14: {dongleresults.PowerLevels}");

                    if (dongleresults.PowerLevels >= _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.ConstantWaveRequiredRFPower)
                    {
                        break;
                    }
                }

                _externalRFSerialAdapter.StopCWTransmission();

                if (dongleresults.PowerLevels < _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.ConstantWaveRequiredRFPower)
                {
                    test.Result = $"14dbm RF power levels too low: {newtestResults.RFTXLevel14}dBm";
                    test.TestStatus = TestStatus.Failed;

                    await _repo.UpdateTestResult(newtestResults);
                    return test;
                }

                //Get the external temperature for temperature calibration
                newtestResults.ExternalTemperature = _externalRFSerialAdapter.GetAverageTemperature();
                newtestResults.RFFrequencyCorrection = initialOffset + GetOffset(newtestResults.ExternalTemperature, dongleresults, _jsonConfiguraion);

                //Configure the frequency offset
                _externalRFSerialAdapter.ConfigureFrequencyCalibrationOffset(newtestResults.RFFrequencyCorrection);

                //Get the new frequency results
                _externalRFSerialAdapter.StartCWTransmission();
                dongleresults = rtlAdapter.getPowerAndFrequency();
                _externalRFSerialAdapter.StopCWTransmission();

                //Get the new frequency offset
                var offset = GetOffset(newtestResults.ExternalTemperature, dongleresults, _jsonConfiguraion);
                _logger.LogInformation($"Frequency offset after tuning: {offset}");

                if (Math.Abs(offset) < _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.MaxAmountOfFrequencyDeviationsAfterTuning)
                {
                    test.TestStatus = TestStatus.Passed;
                    test.Result = $"Frequency has been tuned to {newtestResults.RFFrequencyCorrection}Hz with a power level of: {newtestResults.RFTXLevel14}dBm";
                    return test;
                }
                else
                {
                    newtestResults.ExternalTemperature = _externalRFSerialAdapter.GetAverageTemperature();

                    _externalRFSerialAdapter.StartCWTransmission();
                    dongleresults = rtlAdapter.getPowerAndFrequency();
                    _externalRFSerialAdapter.StopCWTransmission();

                    newtestResults.RFFrequencyCorrection = newtestResults.RFFrequencyCorrection + GetOffset(newtestResults.ExternalTemperature, dongleresults, _jsonConfiguraion);
                    _externalRFSerialAdapter.ConfigureFrequencyCalibrationOffset(newtestResults.RFFrequencyCorrection);

                    _externalRFSerialAdapter.StartCWTransmission();
                    dongleresults = rtlAdapter.getPowerAndFrequency();
                    _externalRFSerialAdapter.StopCWTransmission();

                    //Get the new frequency offset
                    offset = GetOffset(newtestResults.ExternalTemperature, dongleresults, _jsonConfiguraion);
                    _logger.LogInformation($"Frequency offset after tuning: {offset}");

                    if (Math.Abs(offset) < _jsonConfiguraion.TestThresholds.RFCenterFrequencyTuning.MaxAmountOfFrequencyDeviationsAfterTuning)
                    {
                        test.TestStatus = TestStatus.Passed;
                        test.Result = $"Frequency has been tuned to {newtestResults.RFFrequencyCorrection}Hz with a power level of: {newtestResults.RFTXLevel14}dBm";
                        await _repo.UpdateTestResult(newtestResults);
                        return test;
                    }
                    else
                    {
                        test.TestStatus = TestStatus.Failed;
                        test.Result = $"Unable to tune center frequency after 2 attempts";
                        await _repo.UpdateTestResult(newtestResults);
                        return test;
                    }
                }
            }
            catch (TimeoutException)
            {
                _logger.LogError("A serial port read timeout occurred");
                test.TestStatus = TestStatus.Failed;
                test.Result = "A serial port read timeout occurred";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                test.TestStatus = TestStatus.Failed;
                test.Result = "Unknown error occurred";
            }

            await _repo.UpdateTestResult(newtestResults);
            return test;
        }


        private static int GetOffset(float temperature, FrequencyAndPowerLevels frequencyAndPowerLevels, JSONConfiguration jSONConfiguration)
        {
            return (int)RTL_SDRHelper.CalculateFrequencyOffsetWithoutTemperatureCompensation(frequencyAndPowerLevels, jSONConfiguration.TestThresholds.RFCenterFrequencyTuning.CenterFrequency, temperature);
        }
    }
}
