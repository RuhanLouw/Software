using ASA110_Test_Jig.Orchestrator_s;
using ASA110_Test_Jig.Pages;
using Core.Adapters;
using Core.Adapters.Interfaces;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Exceptions;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;
using Polly;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class SfxTxRSSI
    {
        private readonly Policy RetryPolicy = Policy
                                                    .Handle<RSSIOffsetOutOfRangeException>()
                                                    .Or<DivideByZeroException>()
                                                    .Or<RSSIOutOfRangeAfterTuningException>()
                                                    .WaitAndRetry(3, retryAttempt => TimeSpan.FromMilliseconds(300));
        private readonly ILogger<SfxTxRSSI> _logger;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private bool FirstTimeTest;

        public SfxTxRSSI(TestJigRepository repo,
               IOptions<JSONConfiguration> options, 
               InternalRFSerialAdapter internalRFSerialAdapter,
               ExternalRFSerialAdapter externalRFSerialAdapter,
               ILogger<SfxTxRSSI> logger, 
               GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _jsonConfiguration = options.Value;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        private static volatile bool SamplingStarted = false;

        public async Task<TestResultDTO> sfxTxRSSI(TestResultDTO test, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@ Test the TX RSSI  @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            var retryCount = 0;
            bool completedRSSI = false;

            while (!completedRSSI && (retryCount < 2))
            {
                try
                {
                    newtestResults.SfxTxRSSI = Check20dbmPowerLevels() + _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionPowerLevelsNormalizationValue;
                    _logger.LogInformation("SFX TX RSSI: {rssi} dBm", newtestResults.SfxTxRSSI);
                    await _repo.UpdateTestResult(newtestResults);

                    if (newtestResults.SfxTxRSSI < _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinTxPowerLevels)
                    {
                        test.Result = $"SFX TX RF power levels are too low: {newtestResults.SfxTxRSSI}dBm";
                        test.TestStatus = TestStatus.Failed;
                        completedRSSI = false;
                        _logger.LogInformation("SFX TX RSSI too low: {rssi} dBm < {limit} dBm", newtestResults.SfxTxRSSI, _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinTxPowerLevels);
                        //return test;
                    }
                    else
                    {
                        completedRSSI = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogInformation("Failed to measure RF TX RSSI");
                    test.Result = $"Failed to measure RF TX RSSI: {ex.Message}";
                    test.TestStatus = TestStatus.Failed;
                    retryCount++;
                    //return test;
                }

                retryCount++;
            }

            if (!completedRSSI)
            {
                return test;
            }

            //Measure the current consumption when sending messages at 20dbm
            for (int i = 0; i < 2; i++)
            {
                _externalRFSerialAdapter.SetRFPowerLevels(20);
                
                try
                {
                    _externalRFSerialAdapter.StartHighPowerCwTransmission();
                    //Wait 1 sec for the transmission to start and the averaging on the phoenix board to update with the new values
                    Thread.Sleep(1100);
                    _logger.LogInformation($"Sampling started #{i}");
                    var temp = (_internalRFSerialAdapter.GetSlowCurrentMeasurement() + _internalRFSerialAdapter.GetSlowCurrentMeasurement()) / 2;
                    _externalRFSerialAdapter.StopHighPowerCwTransmission();

                    newtestResults.SfxTxCurrent = temp + _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionCurrentConsumptionNormalizationValue;                        
                    await _repo.UpdateTestResult(newtestResults);

                    if (newtestResults.SfxTxCurrent < _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinCurrentConsumption)
                    {
                        _logger.LogInformation("{retry}. RF TX current consumption too low {current} mA", i, newtestResults.SfxTxCurrent);
                        test.Result = $"RF TX current consumption too low {newtestResults.SfxTxCurrent}mA";
                        test.TestStatus = TestStatus.Failed;
                    }
                    else if (newtestResults.SfxTxCurrent > _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMaxCurrentConsumption)
                    {
                        _logger.LogInformation("{retry}. RF TX current consumption too high {current} mA", i, newtestResults.SfxTxCurrent);
                        test.Result = $"RF TX current consumption too high {newtestResults.SfxTxCurrent}mA";
                        test.TestStatus = TestStatus.Failed;
                    }
                    else
                    {
                        _logger.LogInformation("{retry}. RF TX current: {current} mA, RF TX power: {power} dBm", i, newtestResults.SfxTxCurrent, newtestResults.SfxTxRSSI);
                        test.Result = $"RF TX power: {newtestResults.SfxTxRSSI} dBm,    RF TX current: {newtestResults.SfxTxCurrent} mA";
                        test.TestStatus = TestStatus.Passed;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    SamplingStarted = false;
                    _logger.LogError(ex.ToString());

                    _logger.LogInformation("{i}. Failed to read RF TX current", i);
                    test.Result = $"Failed to read RF TX current: {ex.Message}";
                    test.TestStatus = TestStatus.Failed;
                }
            }

            await _repo.UpdateTestResult(newtestResults);
            return test;
        }
        public int Check20dbmPowerLevels()
        {
            _logger.LogInformation("Entering SUB Check20 dbm Power Levels");

            List<int> dataPowerLevels = new List<int>();
            int average = 0;

            RetryPolicy.Execute(() =>
            {
                _logger.LogInformation("Clear data Power Levels");
                dataPowerLevels.Clear();

                //Get the senders serial number
                _externalRFSerialAdapter.FlushBuffer();
                var SenderSerial = _externalRFSerialAdapter.GetSerialNumber();
                try
                {
                    //Empty the RF Queue
                    _internalRFSerialAdapter.QueryProprietaryRFMessageQueue();
                }
                catch
                {
                    //Do nothing
                }

                //Set the internal board to listen mode
                _internalRFSerialAdapter.EnableProprietaryListenModeForSpecificChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                Thread.Sleep(100);

                //Set the power levels
                _externalRFSerialAdapter.SetRFPowerLevels(20);

                //Send the data messages
                for (int i = 0; i < 5; i++)
                {
                    _externalRFSerialAdapter.SendDataMessageUsingChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                    Thread.Sleep(300);
                }

                //Wait for the 
                _internalRFSerialAdapter.FlushBuffer();
                Thread.Sleep(50);

                //Extract the data from the messages and add them to a list 
                for (int i = 0; i < 7; i++)
                {
                    Thread.Sleep(10);
                    string temp = _internalRFSerialAdapter.QueryProprietaryRFMessageQueue();
                    if (temp != "-1")
                    {
                        if (_internalRFSerialAdapter.ExtractSerialNumberFromDataMessage(temp) == SenderSerial)
                        {
                            var rssi = _internalRFSerialAdapter.ExtractRSSILevelFromDataMessage(temp);
                            dataPowerLevels.Add(rssi);
                        }
                    }
                    else
                    {
                        break;
                    }
                }

                _internalRFSerialAdapter.DisableProprietaryRFListenMode();
                Thread.Sleep(10);

                //Get the average power levels
                average = 0;
                _logger.LogInformation($"Amount of messages received: {dataPowerLevels.Count}");
                foreach (int i in dataPowerLevels)
                {
                    average += i;
                }
            });
            return average / dataPowerLevels.Count;
        }
    }
}