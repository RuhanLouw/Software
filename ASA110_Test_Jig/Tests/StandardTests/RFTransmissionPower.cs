using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Adapters.Interfaces;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;
using Polly;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class RFTransmissionPower
    {
        //TODO: clean up the code and remove unused variables

        private static readonly Policy RetryPolicy = Policy
                                            .Handle<DivideByZeroException>()
                                            .WaitAndRetry(2, retryAttempt => TimeSpan.FromMilliseconds(100));

        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
        private readonly PhoenixSerialAdapter _phoenixSerialAdapter;
        private readonly ILogger<RFTransmissionPower> _logger;
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public RFTransmissionPower(TestJigRepository repo, IOptions<JSONConfiguration> options, ILogger<RFTransmissionPower> logger, PhoenixSerialAdapter phoenixSerialAdapter,
            InternalRFSerialAdapter internalRFSerialAdapter, ExternalRFSerialAdapter externalRFSerialAdapter, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _jsonConfiguration = options.Value;
            _logger = logger;
            _phoenixSerialAdapter = phoenixSerialAdapter;
            _internalRFSerialAdapter = internalRFSerialAdapter;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _gpioOrchestrator = gpioOrchestrator;
        }

        private static volatile bool SamplingStarted = false;

        public async Task<TestResultDTO> CheckRFTransmissionPower(TestResultDTO test, Guid testID)
        {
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
                    Task asyncTask = Task.Run(async () =>
                    {
                        await SendMessagesAndReturnDutyCycle(cancellationTokenSource.Token, _externalRFSerialAdapter); // Replace this with your async operation
                    });

                    try
                    {
                        //Wait 1 sec for the transmission to start and the averaging on the phoenix board to update with the new values
                        Thread.Sleep(1000);
                        _logger.LogInformation("Sampling started");
                        var temp = _phoenixSerialAdapter.GetSlowCurrentMeasurement();

                        cancellationTokenSource.Cancel();
                        asyncTask.Wait();

                        newtestResults.ImaxTX22 = temp + _jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionCurrentConsumptionNormalizationValue;

                        await _repo.UpdateTestResult(newtestResults);

                        _gpioOrchestrator.ToggleExternalRFReset();
                        UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter);
                    }
                    catch (Exception ex)
                    {
                        SamplingStarted = false;
                        _logger.LogError(ex.ToString());

                        //Stop the thread
                        cancellationTokenSource.Cancel();

                        test.Result = $"An unknown error occurred while measuring the current consumption";
                        test.TestStatus = TestStatus.Failed;
                        return test;
                    }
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
                    return test;
                }
            }
            return test;
        }
        public int Check20dbmPowerLevels()
        {
            List<int> dataPowerLevels = new List<int>();
            int average = 0;

            RetryPolicy.Execute(() =>
            {
                dataPowerLevels.Clear();

                _externalRFSerialAdapter.SendDataMessageUsingChannel(_jsonConfiguration.JigConfiguration.RFChannel);
                _externalRFSerialAdapter.SetRFPowerLevels(20);

                //Set the external board to listen mode
                _internalRFSerialAdapter.EnableProprietaryRFListenMode(_jsonConfiguration.JigConfiguration.RFChannel);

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
                    //rfAdapter.SendDataMessage();
                    Thread.Sleep(100);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex.ToString());
                }
            }
        }
    }
}
