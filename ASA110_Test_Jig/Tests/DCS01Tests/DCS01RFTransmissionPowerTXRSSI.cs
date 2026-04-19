//DCS01RFTransmissionPower


using ASA110_Test_Jig.Orchestrator_s;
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

// "DCS01EnableDisableRSSICalibration": true, //  [ "SfxRxRSSI" ],            --RSSI RX
//  
//  "DCS01EnableDisableRFTransmissionPower": false, //        [ "SfxTxRSSI" ], - RSSI TX 

//TX RSSI

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class DCS01RFTransmissionPowerTXRSSI
    {
        private static readonly TimeSpan DutyCycleStopTimeout = TimeSpan.FromSeconds(2);
        private readonly Policy RetryPolicy = Policy
                                                    .Handle<RSSIOffsetOutOfRangeException>()
                                                    .Or<DivideByZeroException>()
                                                    .Or<RSSIOutOfRangeAfterTuningException>()
                                                    .WaitAndRetry(2, retryAttempt => TimeSpan.FromMilliseconds(100));
        private readonly ILogger<DCS01RFTransmissionPowerTXRSSI> _logger;
        private readonly PhoenixSerialAdapter _phoenixSerialAdapter;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private bool FirstTimeTest;

        public DCS01RFTransmissionPowerTXRSSI(TestJigRepository repo,
            IOptions<JSONConfiguration> options, InternalRFSerialAdapter internalRFSerialAdapter,
                ExternalRFSerialAdapter externalRFSerialAdapter,
                PhoenixSerialAdapter phoenixSerialAdapter,
                ILogger<DCS01RFTransmissionPowerTXRSSI> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _jsonConfiguration = options.Value;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _phoenixSerialAdapter = phoenixSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }


        //Objective - set the device in listen mode, start transmit from the internam board and take sample measurements
        //            save the average (10 samples)
        // - now do the reverse and save the average
        //No need to tune the board, its done already, just verify is the two boards can talk to each other

        private static volatile bool SamplingStarted = false;

        public async Task<TestResultDTO> dcs01RFTransmissionPowerTXRSSI(TestResultDTO test, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@Test the TX RSSI - Same as RX RSSI - Inverse@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            try
            {
                newtestResults.RFTXLevel22 = Check20dbmPowerLevels() + _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionPowerLevelsNormalizationValue;
                await _repo.UpdateTestResult(newtestResults);

                if (newtestResults.RFTXLevel22 < _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinPowerLevels)
                {
                    test.Result = $"22dbm RF power levels are too low: {newtestResults.RFTXLevel22}dBm";
                    test.TestStatus = TestStatus.Failed;
                }
            }
            catch (DivideByZeroException)
            {
                test.Result = "No messages received";
                test.TestStatus = TestStatus.Failed;
                return test;
            }

            for (int i = 0; i < 2; i++)
            {
                //Measure the current consumption when sending messages at 22dbm
                using (var cancellationTokenSource = new CancellationTokenSource())
                {
                    _externalRFSerialAdapter.SendDataMessageUsingChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                    _externalRFSerialAdapter.SetRFPowerLevels(20);
                    Task sendLoopTask = SendMessagesAndReturnDutyCycle(cancellationTokenSource.Token, _externalRFSerialAdapter);

                    try
                    {
                        //Wait 1 sec for the transmission to start and the averaging on the phoenix board to update with the new values
                        Thread.Sleep(1000);
                        _logger.LogInformation($"Sampling started #{i}");
                        var temp = _phoenixSerialAdapter.GetSlowCurrentMeasurement();

                        cancellationTokenSource.Cancel();
                        var completedTask = await Task.WhenAny(sendLoopTask, Task.Delay(DutyCycleStopTimeout));
                        if (completedTask != sendLoopTask)
                        {
                            throw new TimeoutException("Duty-cycle send loop did not stop after cancellation.");
                        }

                        await sendLoopTask;

                        newtestResults.ImaxTX22 = temp + _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionCurrentConsumptionNormalizationValue;

                        await _repo.UpdateTestResult(newtestResults);

                        _gpioOrchestrator.ToggleExternalRFReset();
                        //UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter);
                    }
                    catch (Exception ex)
                    {
                        SamplingStarted = false;
                        _logger.LogError(ex, "An unknown error occurred while measuring the current consumption");

                        //Stop the thread
                        cancellationTokenSource.Cancel();

                        test.Result = $"An unknown error occurred while measuring the current consumption";
                        test.TestStatus = TestStatus.Failed;
                        //return test;
                    }
                }

                if (test.TestStatus == TestStatus.Failed)
                {
                    return test;
                }

                if (newtestResults.ImaxTX22 < _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinCurrentConsumption)
                {
                    test.Result = $"22dBm current consumption too low {newtestResults.ImaxTX22}mA";
                    test.TestStatus = TestStatus.Failed;
                }
                else if (newtestResults.ImaxTX22 > _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMaxCurrentConsumption)
                {
                    test.Result = $"22dBm current consumption too high {newtestResults.ImaxTX22}mA";
                    test.TestStatus = TestStatus.Failed;
                }
                else
                {
                    test.Result = $"22dBm current consumption within range {newtestResults.ImaxTX22}mA with a RF power level of: {newtestResults.RFTXLevel22}dBm";
                    test.TestStatus = TestStatus.Passed;
                    //return test;
                }
            }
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

                _externalRFSerialAdapter.SendDataMessageUsingChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                _externalRFSerialAdapter.SetRFPowerLevels(20);

                //Set the external board to listen mode
                _internalRFSerialAdapter.EnableProprietaryRFListenMode();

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

                //Set the power levels
                _externalRFSerialAdapter.SetRFPowerLevels(20);

                //Send the data messages
                for (int i = 0; i < 5; i++)
                {
                    _externalRFSerialAdapter.SendDataMessageUsingChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                    Thread.Sleep(400);
                }

                //Wait for the 
                Thread.Sleep(1000);
                _internalRFSerialAdapter.FlushBuffer();

                //Extract the data from the messages and add them to a list 
                for (int i = 0; i < 20; i++)
                {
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

                //Get the average power levels
                average = 0;
                Console.WriteLine($"Amount of messages received: {dataPowerLevels.Count}");
                foreach (int i in dataPowerLevels)
                {
                    average += i;
                }
            });
            return average / dataPowerLevels.Count;
        }

        public async Task SendMessagesAndReturnDutyCycle(CancellationToken cancellationToken, IRFSerialAdapter rfAdapter)
        {
            rfAdapter.DisableTemperatureCompensation();
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    rfAdapter.SendDataMessageUsingChannelWithoutWaitingForResponse(_jsonConfiguration.JigConfiguration.RFChannel);
                    await Task.Delay(100, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Duty-cycle send loop failed");
                    throw;
                }
            }
        }
    }
}







//using ASA110_Test_Jig.Orchestrator_s;
//using Core.Adapters;
//using Core.Classes;
//using Core.ConfigurationData;
//using Core.Constants;
//using Core.Exceptions;
//using Core.Repositories;
//using EFDataAccessLibrary.Models;
//using Microsoft.Extensions.Options;
//using Polly;

////"DCS01EnableDisableRSSICalibration": false, //  [ "SfxRxRSSI" ],

//namespace ASA110_Test_Jig.Tests.DCS01Tests
//{
//    public class DCS01EnableDisableRSSICalibration
//    {
//        private readonly Policy RetryPolicy = Policy
//                                                  .Handle<RSSIOffsetOutOfRangeException>()
//                                                  .Or<DivideByZeroException>()
//                                                  .Or<RSSIOutOfRangeAfterTuningException>()
//                                                  .WaitAndRetry(2, retryAttempt => TimeSpan.FromMilliseconds(100));
//        private readonly ILogger<DCS01EnableDisableRSSICalibration> _logger;
//        private readonly PhoenixSerialAdapter _phoenixSerialAdapter;
//        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
//        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
//        private readonly JSONConfiguration _jsonConfiguration;
//        //Needs to check 2025/10/20
//        private readonly TestJigRepository _repo;
//        private readonly GPIOOrchestrator _gpioOrchestrator;
//        private bool FirstTimeTest;

//        public DCS01EnableDisableRSSICalibration(TestJigRepository repo,
//          IOptions<JSONConfiguration> options, InternalRFSerialAdapter internalRFSerialAdapter,
//              ExternalRFSerialAdapter externalRFSerialAdapter,
//              PhoenixSerialAdapter phoenixSerialAdapter,
//              ILogger<DCS01EnableDisableRSSICalibration> logger, GPIOOrchestrator gpioOrchestrator)
//        {
//            //Needs to check 2025/10/20
//             _repo = repo;
//            _jsonConfiguration = options.Value;
//            _internalRFSerialAdapter = internalRFSerialAdapter;
//            _externalRFSerialAdapter = externalRFSerialAdapter;
//            _phoenixSerialAdapter = phoenixSerialAdapter;
//            _logger = logger;
//            _gpioOrchestrator = gpioOrchestrator;
//        }

//        public async Task<TestResultDTO> dcs01RSSICalibration(TestResultDTO test, Guid testID)
//        {
//            var IMAXRX = 0;
//            _logger.LogInformation("------------------- Enter DCS01 RSSI Calibration --------------------------");
//            //Needs to check 2025/10/20
//            //var newtestResults = await _repo.GetTestResultByTestId(testID);
//            _logger.LogInformation($"------------------- TestID = {testID}-----------");
//            var newtestResults = (testID);

//            _logger.LogInformation("------------------- Flush Buffer -------D, 2, 1-------------------");
//            _externalRFSerialAdapter.FlushBuffer();
//            _externalRFSerialAdapter.EnableProprietaryRFListenMode();

//            _logger.LogInformation($"------------------- Enter DCS01 RSSI Calibration : Test ID ---{newtestResults}");
//            _logger.LogInformation($"----------------------------------------------------------------------------- ");

//            FirstTimeTest = true;
//            //Measure the listen mode current consumption
//            _gpioOrchestrator.DisableStLink();

//            Thread.Sleep(100);

//            IMAXRX = _phoenixSerialAdapter.GetCurrentMeasurement() + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeCurrentConsumptionNormalizationValue; 
//           // newtestResults.ImaxRX = _phoenixSerialAdapter.GetCurrentMeasurement() + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeCurrentConsumptionNormalizationValue;

//            //Enable the programmer
//            _gpioOrchestrator.EnableStLink();

//            //2025/10/20 Needs to check
//           // await _repo.UpdateTestResult(newtestResults);

//            _externalRFSerialAdapter.DisableProprietaryRFListenMode();

//            if (IMAXRX < _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMinCurrentConsumption)
//               // if (newtestResults.ImaxRX < _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMinCurrentConsumption)
//            {
//                _logger.LogInformation($"Listen mode current consumption too low :{IMAXRX}mA");
//                test.Result = $"Listen mode current consumption too low :{IMAXRX}mA";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }

//            //if (newtestResults.ImaxRX > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMaxCurrentConsumption)
//            if (IMAXRX > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMaxCurrentConsumption)
//            {
//                _logger.LogInformation($"Listen mode current consumption too high :{IMAXRX}mA");
//                test.Result = $"Listen mode current consumption too high :{IMAXRX}mA";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }

//            //Wait 1 second before trying to enable listen mode again
//            Thread.Sleep(1000);

//            try
//            {
//                // return await TuneRSSI(test, newtestResults);
//               //To check
//                return test;
//                //return await TuneRSSI(test,   newtestResults);

//            }
//            catch (RSSIOffsetOutOfRangeException ex)
//            {
//                _logger.LogInformation($"The RSSI offset to be tuned is above the allowed limit : {ex.Message}dbm");
//                test.Result = $"The RSSI offset to be tuned is above the allowed limit : {ex.Message}dbm";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }
//            catch (RSSIOutOfRangeAfterTuningException ex)
//            {
//                _logger.LogInformation($"The RSSI offset after tuning is above the allowed limit :{ex.Message}dbm");
//                test.Result = $"The RSSI offset after tuning is above the allowed limit :{ex.Message}dbm";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }
//            catch (DivideByZeroException)
//            {
//                _logger.LogInformation($"No data messages received");
//                test.Result = $"No data messages received";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }
//        }

//        private async Task<TestResultDTO> TuneRSSI(TestResultDTO test, TestResults newtestResults)
//        {

//            RetryPolicy.Execute(() =>
//            {
//                //Get the current offset that has been tuned to the device and add it to the offset
//                int currentRSSIOffset = _internalRFSerialAdapter.GetRSSIOffset();
//                int RSSILevel = SendAndExtractPowerLevels().Item1 + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSINormalizationValue;
//                _logger.LogInformation($"Current RSSI Offset : {currentRSSIOffset}");
//                _logger.LogInformation($"RSSI Level from Jason file : {RSSILevel}");

//                if (FirstTimeTest)
//                {
//                    //We only want to save the power levels before the RSSI is tuned
//                    newtestResults.RFTXLevelLowPower = RSSILevel;
//                    FirstTimeTest = false;

//                    //Save the power levels to the db
//                    //2025/10/20 Needs to check
//                    _repo.UpdateTestResult(newtestResults).Wait();
//                }

//                int RSSIOffset = _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSICalibrationCenter - RSSILevel - currentRSSIOffset;

//                if (Math.Abs(RSSIOffset) > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSIMaxAmountOfTuningAllowed)
//                {
//                    throw new RSSIOffsetOutOfRangeException(RSSIOffset.ToString());
//                }

//                _externalRFSerialAdapter.ConfigureRSSICalibration(RSSIOffset);

//                //Retest the offset
//                currentRSSIOffset = _internalRFSerialAdapter.GetRSSIOffset();
//                RSSILevel = SendAndExtractPowerLevels().Item1 + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSINormalizationValue;
//                RSSIOffset = _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSICalibrationCenter - RSSILevel - currentRSSIOffset;

//                if (Math.Abs(RSSIOffset) > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSIMaxAmountOfDeviationAfterTuning)
//                {
//                    throw new RSSIOutOfRangeAfterTuningException(RSSIOffset.ToString());
//                }

//                var tunedOffset = _externalRFSerialAdapter.GetRSSIOffset();

//                //Save the tuned offset to the db
//                newtestResults.RFRSSICorrection = tunedOffset;

//                //2025/10/20 Needs to check
//                _repo.UpdateTestResult(newtestResults).Wait();

//                test.Result = $"RSSI offset has been tuned to {tunedOffset}dbm. Listen mode current: {newtestResults.ImaxRX}mA";
//                test.TestStatus = TestStatus.Passed;
//            });
//            return test;
//        }

//        public Tuple<int, int> SendAndExtractPowerLevels()
//        {
//            //Get the senders serial number
//            _internalRFSerialAdapter.FlushBuffer();
//            var InternalSerialNumber = _internalRFSerialAdapter.GetSerialNumber();

//            //Send data message to select correct radio
//            _internalRFSerialAdapter.SendDataMessage();

//            //Set the power levels
//            _internalRFSerialAdapter.SetRFPowerLevels(-15);

//            _externalRFSerialAdapter.EnableProprietaryListenModeForSpecificChannel(_jsonConfiguration.JigConfiguration.RFChannel);

//            try
//            {
//                //Empty the RF Queue
//                _externalRFSerialAdapter.QueryProprietaryRFMessageQueue();
//            }
//            catch
//            {
//                //Do nothing if the queue is already empty 
//            }


//            //Send the data messages
//            for (int i = 0; i < 5; i++)
//            {
//                _internalRFSerialAdapter.SendDataMessage();
//                Thread.Sleep(400);
//            }

//            Thread.Sleep(500);

//            //Ensure the external rf boards buffer is clear
//            _externalRFSerialAdapter.FlushBuffer();

//            //Extract the data from the messages and add them to a list 
//            List<int> dataPowerLevels = new List<int>();
//            for (int i = 0; i < 10; i++)
//            {
//                string temp = _externalRFSerialAdapter.QueryProprietaryRFMessageQueue();
//                if (temp != "-1")
//                {
//                    if (_externalRFSerialAdapter.ExtractSerialNumberFromDataMessage(temp) == InternalSerialNumber)
//                    {
//                        var rssi = _externalRFSerialAdapter.ExtractRSSILevelFromDataMessage(temp);
//                        if (rssi > -130 && rssi < 0)
//                        {
//                            dataPowerLevels.Add(rssi);
//                        }
//                    }
//                }
//                else
//                {
//                    break;
//                }
//            }

//            _externalRFSerialAdapter.DisableProprietaryRFListenMode();

//            //Get the average power levels
//            int sum = 0;
//            foreach (int i in dataPowerLevels)
//            {
//                sum += i;
//            }

//            return Tuple.Create(sum / dataPowerLevels.Count, dataPowerLevels.Count);
//        }
//    }
//}
