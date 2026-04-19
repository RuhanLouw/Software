using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Helpers;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Startup_Procedures
{
    public class TunePCB
    {
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly ILogger<TunePCB> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public TunePCB(IOptions<JSONConfiguration> jsonConfiguration, InternalRFSerialAdapter internalRFSerialAdapter, ILogger<TunePCB> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<bool> Tune()
        {
            var rtlAdapter = new RTLSDRAdapter((uint)_jsonConfiguration.TestThresholds.RFCenterFrequencyTuning.CenterFrequency, 250_000, 1_000_000, 2 * 65_536);
            int initialOffset = 38500;
            _gpioOrchestrator.EnableInternalUSBPower();
            Thread.Sleep(1000); 
            _gpioOrchestrator.ToggleInternalRFReset();
            await Task.Delay(500);

            //Config base board for svr
            //  svr config at+jig =  0,0,1
            //Not Working !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!1            
            _logger.LogInformation("Set Internal Baseboard for SVR JIG - 0,0,1 Responce  = 0,1");
            int result = _internalRFSerialAdapter.ConfigureBaseBoardForSVR();

            // Validate the result
            if (result == 0)
            {
                _logger.LogInformation("✅ Base Board configured successfully: Response = 0");
            }
            else if (result == 1)
            {
                _logger.LogWarning("⚠ Base Board returned Response = 1 (check expected behavior)");
            }
            else
            {
                _logger.LogError("❌ Unexpected response from Base Board: {Result}", result);
            }

            //Retry the tuning a few times
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    //Wait for the device to power on
                    Thread.Sleep(100);

                    ////Login and enter production mode
                    _logger.LogInformation("1 -------");
                    _logger.LogInformation($"$$$$$$$$$ Loggin and Enter Production Mode");
                    _internalRFSerialAdapter.LoginToSerialDebugInterface(@"000000");
                    _internalRFSerialAdapter.EnterProductionMode();

                    // Select jig specific RF channel
                    _internalRFSerialAdapter.SetRfSwitchChannel(_jsonConfiguration.JigConfiguration.RFChannel);

                    //Start the transmission to measure current consumption
                    _logger.LogInformation($"$$$$$$$$$Responce Set RF Power Level");
                    _internalRFSerialAdapter.SetRFPowerLevels(13);

                    //Set a initial offset
                    _logger.LogInformation($"$$$$$$$$$Responce Configure Frequency Calibration Offset");
                    _internalRFSerialAdapter.ConfigureFrequencyCalibrationOffset(initialOffset);

                    //Get the interbal board temperature for temperature calibration
                    float InternalTemperature = _internalRFSerialAdapter.GetAverageTemperature();

                    //Get the power level and frequency(power levels are averaged for the first test and not the rest to limit the amount of time spent)
                    _internalRFSerialAdapter.StartCWTransmission();
                    var dongleresults = rtlAdapter.getPowerAndFrequency();
                    _internalRFSerialAdapter.StopCWTransmission();

                    //Configure initial frequency offset
                    int RFFrequencyCorrection = initialOffset + GetOffset(InternalTemperature, dongleresults, _jsonConfiguration);                                        
                    _internalRFSerialAdapter.ConfigureFrequencyCalibrationOffset(RFFrequencyCorrection);

                    //Get the new frequency results
                    _internalRFSerialAdapter.StartCWTransmission();
                    dongleresults = rtlAdapter.getPowerAndFrequency();
                    _internalRFSerialAdapter.StopCWTransmission();

                    //Get the new frequency 
                    var offset = GetOffset(InternalTemperature, dongleresults, _jsonConfiguration);
                    _logger.LogInformation($"Frequency offset after tuning: {offset}");

                    if (Math.Abs(offset) < _jsonConfiguration.TestThresholds.RFCenterFrequencyTuning.MaxAmountOfFrequencyDeviationsAfterTuning)
                    {
                        return true;
                    }
                    else
                    {
                        InternalTemperature = _internalRFSerialAdapter.GetAverageTemperature();

                        _internalRFSerialAdapter.StartCWTransmission();
                        dongleresults = rtlAdapter.getPowerAndFrequency();
                        _internalRFSerialAdapter.StopCWTransmission();

                        RFFrequencyCorrection = RFFrequencyCorrection + GetOffset(InternalTemperature, dongleresults, _jsonConfiguration);
                        _internalRFSerialAdapter.ConfigureFrequencyCalibrationOffset(RFFrequencyCorrection);

                        _internalRFSerialAdapter.StartCWTransmission();
                        dongleresults = rtlAdapter.getPowerAndFrequency();
                        _internalRFSerialAdapter.StopCWTransmission();

                        //    //Get the new frequency offset
                        offset = GetOffset(InternalTemperature, dongleresults, _jsonConfiguration);
                        _logger.LogInformation($"Frequency offset after tuning: {offset}");

                        if (Math.Abs(offset) < _jsonConfiguration.TestThresholds.RFCenterFrequencyTuning.MaxAmountOfFrequencyDeviationsAfterTuning)
                        {
                            _logger.LogInformation($"Frequency has been tuned to {RFFrequencyCorrection}Hz");
                            return true;
                        }
                    }
                }
                catch (TimeoutException ex)
                {
                    _logger.LogInformation(ex, "A serial port read timeout occurred while tuning frequency");
                }
                catch (Exception ex)
                {
                    _logger.LogInformation(ex, "Login Exception");
                }
            }

            // Old behavior retained for traceability:
            // even after every retry failed, the method still returned success.
            // return true;

            _logger.LogError("Frequency tuning failed after all retry attempts");
            return false;
        }

        private static int GetOffset(float temperature, FrequencyAndPowerLevels frequencyAndPowerLevels, JSONConfiguration jSONConfiguration)
        {
            var channelAdjustedCenterFrequency = jSONConfiguration.TestThresholds.RFCenterFrequencyTuning.CenterFrequency - (jSONConfiguration.JigConfiguration.RFChannel * 7200);

            return (int)RTL_SDRHelper.CalculateFrequencyOffsetWithoutTemperatureCompensation(frequencyAndPowerLevels, channelAdjustedCenterFrequency, temperature);
        }
    }
}
