using ASA110_Test_Jig.Orchestrator_s;
using ASA110_Test_Jig.Pages;
using Core.Adapters;
using Core.Adapters.Interfaces;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Exceptions;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;


namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class SfxRxRSSI
    {
        private readonly Policy RetryPolicy = Policy
                                                    .Handle<RSSIOffsetOutOfRangeException>()
                                                    .Or<DivideByZeroException>()
                                                    .Or<RSSIOutOfRangeAfterTuningException>()
                                                    .WaitAndRetry(3, retryAttempt => TimeSpan.FromMilliseconds(300));
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;        
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly ILogger<SfxRxRSSI> _logger;

        public SfxRxRSSI(IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository,
            InternalRFSerialAdapter internalRFSerialAdapter,
            ExternalRFSerialAdapter externalRFSerialAdapter,
            GPIOOrchestrator gpioOrchestrator,
            ILogger<SfxRxRSSI> logger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _gpioOrchestrator = gpioOrchestrator;
            _logger = logger;
        }

        public async Task<TestResultDTO> sfxRxRSSI(TestResultDTO test, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@  Test the RX RSSI @@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            var retryCount = 0;
            bool completedRSSI = false;

            while (!completedRSSI && (retryCount < 2))
            {

                // 1. Measure transmit mode current
                try
                {
                    newtestResults.SfxRxRSSI = CheckRfPowerLevels() + _jsonConfiguration.TestThresholds.RFTransmissionPower.RFReceivingPowerLevelsNormalizationValue;
                    _logger.LogInformation("SFX RX RSSI: {rssi} dBm", newtestResults.SfxRxRSSI);
                    await _repo.UpdateTestResult(newtestResults);

                    if (newtestResults.SfxRxRSSI < _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinRxPowerLevels)
                    {
                        test.Result = $"SFX RX RF power levels are too low: {newtestResults.SfxRxRSSI}dBm";
                        test.TestStatus = TestStatus.Failed;
                        completedRSSI = false;
                        _logger.LogInformation("SFX RX RSSI too low: {rssi} dBm < {limit} dBm", newtestResults.SfxRxRSSI, _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinRxPowerLevels);
                    }
                    else
                    {
                        completedRSSI = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogInformation("Failed to measure RF RX RSSI");
                    test.Result = $"Failed to measure RF RX RSSI: {ex.Message}";
                    test.TestStatus = TestStatus.Failed;
                    await _repo.UpdateTestResult(newtestResults);
                    //return test;
                }

                retryCount++;
            }

            if (!completedRSSI)
            {
                return test;
            }


            // 2. Measure listen mode current
            var retryCnt = 0;
            bool completed = false;

            while (!completed && (retryCnt < 2))
            {
                try
                {
                    _externalRFSerialAdapter.EnableProprietaryRFListenMode(_jsonConfiguration.JigConfiguration.RFChannel);
                    Thread.Sleep(250);
                    var tempCurrent = (_internalRFSerialAdapter.GetCurrentMeasurement() + _internalRFSerialAdapter.GetCurrentMeasurement()) / 2;
                    newtestResults.SfxRxCurrent = tempCurrent + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeCurrentConsumptionNormalizationValue;
                    _externalRFSerialAdapter.DisableProprietaryRFListenMode();
                    await _repo.UpdateTestResult(newtestResults);
                    _logger.LogInformation("{retry}. SFX RX Current: {rssi} mA", retryCnt, newtestResults.SfxRxCurrent);

                    if (newtestResults.SfxRxCurrent < _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMinCurrentConsumption)
                    {
                        _logger.LogInformation("{retry}. RF RX current consumption too low {current} mA", retryCnt, newtestResults.SfxRxCurrent);
                        test.Result = $"Listen mode current consumption too low :{newtestResults.SfxRxCurrent}mA";
                        test.TestStatus = TestStatus.Failed;
                    }
                    else if (newtestResults.SfxRxCurrent > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMaxCurrentConsumption)
                    {
                        _logger.LogInformation("{retry}. RF RX current consumption too high {current} mA", retryCnt, newtestResults.SfxRxCurrent);
                        test.Result = $"Listen mode current consumption too high :{newtestResults.SfxRxCurrent}mA";
                        test.TestStatus = TestStatus.Failed;
                    }
                    else
                    {
                        _logger.LogInformation("{retry}. RF RX current: {current} mA, RF RX power: {power} dBm", retryCnt, newtestResults.SfxRxCurrent, newtestResults.SfxRxRSSI);
                        test.Result = $"RF RX power: {newtestResults.SfxRxRSSI} dBm,    RF RX current: {newtestResults.SfxRxCurrent} mA";
                        test.TestStatus = TestStatus.Passed;
                        completed = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogInformation("{retry}. Failed to measure RF RX Current", retryCnt);
                    test.Result = $"Failed to measure RF RX Current: {ex.Message}";
                    test.TestStatus = TestStatus.Failed;
                    await _repo.UpdateTestResult(newtestResults);
                    //return test;
                }

                retryCnt++;
            }

            await _repo.UpdateTestResult(newtestResults);
            return test;
        }

        public int CheckRfPowerLevels()
        {
            _logger.LogInformation("Entering SUB Check Rx dbm Power Levels");

            List<int> dataPowerLevelsRX = new List<int>();
            int averageRx = 0;

            RetryPolicy.Execute(() =>
            {
                _logger.LogInformation("Clear SFX Rx data Power Levels");
                dataPowerLevelsRX.Clear();

                //Get the senders serial number
                _internalRFSerialAdapter.FlushBuffer();
                var SenderSerial = _internalRFSerialAdapter.GetSerialNumber();
                try
                {
                    //Empty the RF Queue
                    _externalRFSerialAdapter.QueryProprietaryRFMessageQueue();
                }
                catch
                {
                    //Do nothing
                }

                //Set the external board to listen mode                
                _externalRFSerialAdapter.EnableProprietaryListenModeForSpecificChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                Thread.Sleep(100);

                //Set the power levels
                _internalRFSerialAdapter.SetRFPowerLevels(-15);

                //Send the data messages
                for (int i = 0; i < 5; i++)
                {
                    _internalRFSerialAdapter.SendDataMessageUsingChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                    Thread.Sleep(300);
                }

                //Wait for the
                _externalRFSerialAdapter.FlushBuffer();
                Thread.Sleep(50);

                //Extract the data from the messages and add them to a list 
                for (int i = 0; i < 7; i++)
                {
                    Thread.Sleep(10);
                    string temp = _externalRFSerialAdapter.QueryProprietaryRFMessageQueue();
                    if (temp != "-1")
                    {
                        if (_externalRFSerialAdapter.ExtractSerialNumberFromDataMessage(temp) == SenderSerial)
                        {
                            var rssi = _externalRFSerialAdapter.ExtractRSSILevelFromDataMessage(temp);
                            dataPowerLevelsRX.Add(rssi);
                        }
                    }
                    else
                    {
                        break;
                    }
                }

                //Get the average power levels
                averageRx = 0;
                _logger.LogInformation($"Amount of messages received: {dataPowerLevelsRX.Count}");
                foreach (int i in dataPowerLevelsRX)
                {
                    averageRx += i;
                }

                _externalRFSerialAdapter.DisableProprietaryRFListenMode();
                Thread.Sleep(10);
            });
            return averageRx / dataPowerLevelsRX.Count;
        }
    }

}