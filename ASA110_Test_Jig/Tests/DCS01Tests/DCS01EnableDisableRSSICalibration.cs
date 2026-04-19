
using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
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

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class DCS01EnableDisableRSSICalibration    {
        private readonly Policy RetryPolicy = Policy
                                                    .Handle<RSSIOffsetOutOfRangeException>()
                                                    .Or<DivideByZeroException>()
                                                    .Or<RSSIOutOfRangeAfterTuningException>()
                                                    .WaitAndRetry(2, retryAttempt => TimeSpan.FromMilliseconds(100));
        private readonly ILogger<DCS01EnableDisableRSSICalibration> _logger;
        private readonly PhoenixSerialAdapter _phoenixSerialAdapter;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private bool FirstTimeTest;

        public DCS01EnableDisableRSSICalibration(TestJigRepository repo,
            IOptions<JSONConfiguration> options, InternalRFSerialAdapter internalRFSerialAdapter,
                ExternalRFSerialAdapter externalRFSerialAdapter,
                PhoenixSerialAdapter phoenixSerialAdapter,
                ILogger<DCS01EnableDisableRSSICalibration> logger, GPIOOrchestrator gpioOrchestrator)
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

        public async Task<TestResultDTO> dcs01EnableDisableRSSICalibration( TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@   RSSI RX Measurement @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");


            var newtestResults = await _repo.GetTestResultByTestId(testID);
            
            _logger.LogInformation("Start of test with test id : {newtestResults}", testID);
            _logger.LogInformation("Flush Buffer + Enable RF Listenmode");

            _externalRFSerialAdapter.FlushBuffer();
            
            //this return bytes to read = 0    D, 2, 1
            _externalRFSerialAdapter.EnableProprietaryRFListenMode();
            

            FirstTimeTest = true;
            //Measure the listen mode current consumption
            _gpioOrchestrator.DisableStLink();

            Thread.Sleep(100);
            newtestResults.ImaxRX = _phoenixSerialAdapter.GetCurrentMeasurement() + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeCurrentConsumptionNormalizationValue;

            //Enable the programmer
            _gpioOrchestrator.EnableStLink();

            await _repo.UpdateTestResult(newtestResults);

            _externalRFSerialAdapter.DisableProprietaryRFListenMode();

            if (newtestResults.ImaxRX < _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMinCurrentConsumption)
            {
                test.Result = $"Listen mode current consumption too low :{newtestResults.ImaxRX}mA";
                test.TestStatus = TestStatus.Failed;
                return test;
            }

            if (newtestResults.ImaxRX > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMaxCurrentConsumption)
            {
                test.Result = $"Listen mode current consumption too high :{newtestResults.ImaxRX}mA";
                test.TestStatus = TestStatus.Failed;
                return test;
            }

            //Wait 1 second before trying to enable listen mode again
            Thread.Sleep(1000);

            try
            {
                return await TuneRSSI(test, newtestResults);
            }
            catch (RSSIOffsetOutOfRangeException ex)
            {
                test.Result = $"The RSSI offset to be tuned is above the allowed limit : {ex.Message}dbm";
                test.TestStatus = TestStatus.Failed;
                return test;
            }
            catch (RSSIOutOfRangeAfterTuningException ex)
            {
                test.Result = $"The RSSI offset after tuning is above the allowed limit :{ex.Message}dbm";
                test.TestStatus = TestStatus.Failed;
                return test;
            }
            catch (DivideByZeroException)
            {
                test.Result = $"No data messages received";
                test.TestStatus = TestStatus.Failed;
                return test;
            }
        }

        private async Task<TestResultDTO> TuneRSSI(TestResultDTO test, TestResults newtestResults)
        {

            RetryPolicy.Execute(() =>
            {
                //Get the current offset that has been tuned to the device and add it to the offset
                int currentRSSIOffset = _internalRFSerialAdapter.GetRSSIOffset();
                int RSSILevel = SendAndExtractPowerLevels().Item1 + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSINormalizationValue;

                if (FirstTimeTest)
                {
                    //We only want to save the power levels before the RSSI is tuned
                    newtestResults.RFTXLevelLowPower = RSSILevel;
                    FirstTimeTest = false;

                    //Save the power levels to the db
                    _repo.UpdateTestResult(newtestResults).Wait();
                }

                int RSSIOffset = _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSICalibrationCenter - RSSILevel - currentRSSIOffset;

                if (Math.Abs(RSSIOffset) > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSIMaxAmountOfTuningAllowed)
                {
                    throw new RSSIOffsetOutOfRangeException(RSSIOffset.ToString());
                }

                _externalRFSerialAdapter.ConfigureRSSICalibration(RSSIOffset);

                //Retest the offset
                currentRSSIOffset = _internalRFSerialAdapter.GetRSSIOffset();
                RSSILevel = SendAndExtractPowerLevels().Item1 + _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSINormalizationValue;
                RSSIOffset = _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSICalibrationCenter - RSSILevel - currentRSSIOffset;

                if (Math.Abs(RSSIOffset) > _jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.RSSIMaxAmountOfDeviationAfterTuning)
                {
                    throw new RSSIOutOfRangeAfterTuningException(RSSIOffset.ToString());
                }

                var tunedOffset = _externalRFSerialAdapter.GetRSSIOffset();

                //Save the tuned offset to the db
                newtestResults.RFRSSICorrection = tunedOffset;
                _repo.UpdateTestResult(newtestResults).Wait();

                test.Result = $"RSSI offset has been tuned to {tunedOffset}dbm. Listen mode current: {newtestResults.ImaxRX}mA";
                test.TestStatus = TestStatus.Passed;
            });
            return test;
        }

        public Tuple<int, int> SendAndExtractPowerLevels()
        {
            //Get the senders serial number
            _internalRFSerialAdapter.FlushBuffer();
            var InternalSerialNumber = _internalRFSerialAdapter.GetSerialNumber();

            //Send data message to select correct radio
            _internalRFSerialAdapter.SendDataMessage();

            //Set the power levels
            _internalRFSerialAdapter.SetRFPowerLevels(-15);

            _externalRFSerialAdapter.EnableProprietaryListenModeForSpecificChannel(_jsonConfiguration.JigConfiguration.RFChannel);

            try
            {
                //Empty the RF Queue
                _externalRFSerialAdapter.QueryProprietaryRFMessageQueue();
            }
            catch
            {
                //Do nothing if the queue is already empty 
            }


            //Send the data messages
            for (int i = 0; i < 5; i++)
            {
                _internalRFSerialAdapter.SendDataMessage();
                Thread.Sleep(400);
            }

            Thread.Sleep(500);

            //Ensure the external rf boards buffer is clear
            _externalRFSerialAdapter.FlushBuffer();

            //Extract the data from the messages and add them to a list 
            List<int> dataPowerLevels = new List<int>();
            for (int i = 0; i < 10; i++)
            {
                string temp = _externalRFSerialAdapter.QueryProprietaryRFMessageQueue();
                if (temp != "-1")
                {
                    if (_externalRFSerialAdapter.ExtractSerialNumberFromDataMessage(temp) == InternalSerialNumber)
                    {
                        var rssi = _externalRFSerialAdapter.ExtractRSSILevelFromDataMessage(temp);
                        if (rssi > -130 && rssi < 0)
                        {
                            dataPowerLevels.Add(rssi);
                        }
                    }
                }
                else
                {
                    break;
                }
            }

            _externalRFSerialAdapter.DisableProprietaryRFListenMode();

            //Get the average power levels
            int sum = 0;
            foreach (int i in dataPowerLevels)
            {
                sum += i;
            }

            return Tuple.Create(sum / dataPowerLevels.Count, dataPowerLevels.Count);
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