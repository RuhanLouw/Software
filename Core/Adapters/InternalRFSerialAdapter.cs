//oxo
using Core.Adapters.Interfaces;
using Core.ConfigurationData;
using Core.Constants;
using Core.Exceptions;
using Core.Repositories;
using EFDataAccessLibrary.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using System.Globalization;
using System.Text;

namespace Core.Adapters
{
    public sealed class InternalRFSerialAdapter : SerialAdapter, IRFSerialAdapter
    {
        private readonly string _errorResponse = "-1";
        private readonly string _installationModeResponse = "ap://ap_main  Magnet count";
        private char[] charsToTrim = { ' ', '\n', '\r' };
        private static readonly object lockObject = new object();
        private readonly ILogger<InternalRFSerialAdapter> _logger;
        private readonly JSONConfiguration _jsonConfiguration;

        private Policy RetryPolicy = Policy
            .Handle<SerialErrorResponseException>()
            .Or<InvalidResponseFormatException>()
            .Or<System.TimeoutException>()
            .WaitAndRetry(3, retryAttempt => TimeSpan.FromMilliseconds(100));

        //public InternalRFSerialAdapter(TestJigRepository repo, ILogger<InternalRFSerialAdapter> logger) : base(repo, SerialPortTypes.InternalRFBoard)
        //{
        //    _logger = logger;
        //}

        public InternalRFSerialAdapter(TestJigRepository repo, ILogger<InternalRFSerialAdapter> logger, IOptions<JSONConfiguration> options) : base(repo, SerialPortTypes.InternalRFBoard)
        {
            _logger = logger;
            _jsonConfiguration = options.Value;
        }

        private string ExecuteSerialCommand(string commandCode, params string[] arguments)
        {
            lock (lockObject)
            {
                return RetryPolicy.Execute(() =>
                {
                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                    Open();
                    Write(command);
                    Thread.Sleep(200);
                    WaitForMessage();
                    var response = ReadLine();
                    var result = ParseResponse(response, command);
                    Close();
                    return result;
                });
            }
        }




        private string ExecuteSerialCommandWithoutRetryPolicy(string commandCode, params string[] arguments)
        {
            lock (lockObject)
            {
                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                Open();
                Write(command);
                Thread.Sleep(200);
                WaitForMessage();
                var response = ReadLine();
                var result = ParseResponse(response, command);
                Close();
                return result;
            }
        }

        private string ExecuteDiagnosticCommand(string commandCode, params string[] arguments)
        {
            lock (lockObject)
            {
                return RetryPolicy.Execute(() =>
                {
                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                    Open();
                    Write(command);
                    var response = ReadLine();
                    var result = parseHumanResponse(response, command);
                    Close();
                    return result;
                });
            }
        }

        private string ExecuteDoNotValidateResponseCommand(string commandCode, params string[] arguments)
        {
            lock (lockObject)
            {
                return RetryPolicy.Execute(() =>
                {
                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                    Open();
                    Write(command);
                    var response = ReadLine();
                    var result = ParseGetPossilbeExceptionValue(response, command);
                    Close();
                    return result;
                });
            }
        }

        private void ExecuteSerialCommandWithNoResponse(string commandCode, params string[] arguments)
        {
            lock (lockObject)
            {
                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                Open();
                Write(command);
                Close();
                _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), "Response ignored");
            }
        }

        public string parseHumanResponse(byte[] response, string command)
        {
            var message = Encoding.UTF8.GetString(response);
            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);
            if (message.Contains("Incorrect password"))
            {
                throw new Exception("Incorrect password");
            }

            if (message.Contains(_installationModeResponse))
            {
                throw new DeviceInInstallationModeException("Device is in installation mode");
            }

            if (message.Split(":")[1].Contains(_errorResponse))
            {
                throw new InvalidResponseFormatException("Error response received");
            }

            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
            {
                throw new Exception();
            }

            return Encoding.UTF8.GetString(response).Trim(charsToTrim);
        }

        private string ParseResponse(byte[] response, string command)
        {
            var message = Encoding.UTF8.GetString(response);
            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);

            if (!message.StartsWith("rp&"))
            {
                throw new Exception($"Invalid response format:  {message}");
            }
            if (message.Split(":")[1].Equals(_errorResponse))
            {
                throw new Exception($"Error response received:  {message}");
            }

            if (message.Contains(_installationModeResponse))
            {
                throw new DeviceInInstallationModeException("Device is in installation mode");
            }

            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
            {
                throw new Exception();
            }
            return message.Split(":")[1].Trim(charsToTrim);
        }

        private string ParseGetPossilbeExceptionValue(byte[] response, string command)
        {
            var message = Encoding.UTF8.GetString(response);
            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);

            if (!message.StartsWith("rp&"))
            {
                throw new Exception($"Invalid response format:  {message}");
            }

            if (message.Contains(_installationModeResponse))
            {
                throw new DeviceInInstallationModeException("Device is in installation mode");
            }

            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
            {
                throw new Exception();
            }
            return message.Split(":")[1].Trim(charsToTrim);
        }

        // Config base board for SVR
        // SVR config at+jig = 0,0,1 - response should be 0,1
        public int ConfigureBaseBoardForSVR()
        {
            string response = ExecuteSerialCommand(ConstRFCommandCodes.Jig, "0", "0", "1");

            // Check response
            if (response == "0,1")
                return 1;

            return 0;
        }

        public string LoginToSerialDebugInterface(string password)
        {
            return ExecuteDiagnosticCommand(ConstRFCommandCodes.Security, "1", "1", password);
        }

        public void LoginToSerialDebugInterfaceWithoutValidation(string password)
        {
            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.Security, "1", "1", password);
        }

        public string EnterProductionMode()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.ProductionMode, "1", "1");
        }

        public void EnterProductionModeWithoutValidation()
        {
            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.ProductionMode, "1", "1");
        }

        public string ExitProductionMode()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.ProductionMode, "1", "0");
        }

        public string ReadDataFromEEPROM(string address)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "0", address);
        }

        public string WriteDataToEEPROM(string address, string data)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "1", address, data);
        }

        public string StartCWTransmission()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "1");
        }

        public string StopCWTransmission()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "0");
        }

        public string ConfigureFrequencyCalibrationOffset(int offset)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "1", offset.ToString());
        }

        public int GetFrequencyOffset()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "1", "1"));
        }

        public float GetAverageTemperature()
        {
            float sum = 0;
            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);

            return sum / 3;
        }

        // public float GetTemperature()
        //{
        //    return (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
        //}

        /*public float GetAverageTemperature()
        {
            float sum = 0;
            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture);
            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture);
            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture);

            return sum / 3;
        }*/

        public float GetTemperature()
        {
            return (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
        }

        public string SendDataMessage()
        {
            // return ExecuteSerialCommand(ConstRFCommandCodes.RF, "E", "1", "0");
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "E", "1", "0");
        }

        public void SendDataMessageWithoutWaitingForResponse()
        {
            // ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RF, "E", "1", "0");
            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RF, "E", "1", "0");
        }

        public string EnableProprietaryListenModeForSpecificChannel(int channel)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "D", "2", channel.ToString());
        }

        public string SendDataMessageUsingChannel(int channel)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "E", "2", channel.ToString());
        }

        public string DisableTemperatureCompensation()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "1", "3", "0");
        }

        public void SendDataMessageUsingChannelWithoutWaitingForResponse(int channel)
        {
            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RFExtended, "E", "2", channel.ToString());
        }

        public string QueryProprietaryRFMessageQueue()
        {
            // return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "1");
            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "1");
        }

        public string ConfigureRSSICalibration(int calibration)
        {
            // return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "0", calibration.ToString());
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "0", calibration.ToString());
        }

        public int GetRSSIOffset()
        {
            return Convert.ToInt32(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RFExtended, "1", "0"));

        }

        public string EmptyProprietaryRFMessageQueue()
        {
            // return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "0");
            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "0");
        }


        public string SetSerialNumber(string serialNumber)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "1", "2", serialNumber);
        }

        public string GetSerialNumber()
        {
            var num = Convert.ToInt64(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "0"));
            string converted = num.ToString("X").PadLeft(8, '0').ToUpper();
            _logger.LogDebug($"Converted serial number: {converted}");
            return converted;
        }

        public string ResetSoftwareSystem(int resetDelay)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "0", resetDelay.ToString());
        }

        public string GetFirmwareVersion()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "1", "6");
        }

        public string EnterShutdownMode()
        {
            return ExecuteSerialCommandWithoutRetryPolicy(ConstRFCommandCodes.System, "0", "1", "3");
        }

        public string EnableProprietaryRFListenMode(int channel)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "D", "2", channel.ToString());
        }

        public string DisableProprietaryRFListenMode()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "D", "2", "0");
        }

        public string SetRFPowerLevels(int level)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "3", "0", level.ToString());
        }

        public string SetRfSwitchChannel(int Channel)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "5", Channel.ToString());
        }

        public void DisableReadOutProtection()
        {
            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.SystemExtended, "2", "2", "0");
        }

        public string EnableReadOutProtection()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "1");
        }

        public string SetProductionModeStatus()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "4", "1");
        }

        public string RestoreDeviceToFactoryDefaults()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "1", "4");
        }

        public string GetOptionBytesSetStatus()
        {
            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "3");
        }

        public float GetTemperatureOffset()
        {
            return (float)Convert.ToDouble(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.Info, "3", "2"));
        }

        public string GetReadoutProtectionValue()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "2");
        }

        public string SetTemperatureOffset(float offset)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "3", "1", offset.ToString());
        }

        public int GetSigfoxCounter()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "4"));
        }

        public string SetSigfoxCounter(int counter)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "3", counter.ToString());
        }

        public string ExtractSerialNumberFromDataMessage(string input)
        {
            string[] values = input.Split(',');
            return values[0];
        }

        public int ExtractRSSILevelFromDataMessage(string input)
        {
            string[] values = input.Split(',');
            return int.Parse(values[1]);
        }

        public int ExtractVoltageFromDataMessage(string input)
        {
            string[] values = input.Split(',');
            return int.Parse(values[2]);
        }

        public bool LoginAndEnterProductionMode(string Password)
        {
            try
            {
                LoginToSerialDebugInterface(Password);
                EnterProductionMode();
                return true;
            }
            catch
            {
                return false;
            }
        }


        public bool LoginAndEnterProductionModeWithoutValidation(string Password)
        {
            try
            {
                LoginToSerialDebugInterfaceWithoutValidation(Password);
                Thread.Sleep(100);
                EnterProductionModeWithoutValidation();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void FlushBufferDynamically()
        {
            //Empty the serial port buffer
            Open();
            WaitForMessage();
            string FlushedBytes = string.Empty;
            var byteList = new List<byte>();
            while (true)
            {
                try
                {
                    if (_serialPort.BytesToRead > 0)
                    {
                        byte[] buffer = new byte[_serialPort.BytesToRead];
                        _serialPort.Read(buffer, 0, buffer.Length);
                        FlushedBytes += Encoding.UTF8.GetString(buffer);
                        if (FlushedBytes.Contains("ap://ap_main  Magnet count"))
                        {
                            throw new DeviceInInstallationModeException("Device is in installation mode");
                        }
                    }
                    else
                    {
                        _logger.LogDebug($"Bytes flushed: {FlushedBytes}");
                        Close();
                        return;
                    }
                }
                catch (TimeoutException)
                {
                    _logger.LogDebug($"Bytes flushed: {FlushedBytes}");
                    _logger.LogInformation("Timeout exception");
                    Close();
                    return;
                }
                Thread.Sleep(300);
            }
        }
        public int GetBatVoltage()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "0", "10"));
        }

        public int GetV_OPVoltage()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "1", "10"));
        }

        public int Get3V3Voltage()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "2", "10"));
        }

        public int GetSlowCurrentMeasurement()
        {
            double rawValue = (Convert.ToDouble(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "4", "30")));
            return Convert.ToInt32(ConvertToCorrectCurrentMeasurement(rawValue));
        }

        public int GetCurrentMeasurement()
        {
            double rawValue = Convert.ToDouble(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "4", "10"));
            return Convert.ToInt32(Math.Round(ConvertToCorrectCurrentMeasurement(rawValue)));
        }

        public int GetCurrentMeasurementLowCurrent()
        {
            return (Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "5", "10")) / 10) - 3;
        }

        public float GetProbeTemperature()
        {
            FlushBuffer();
            FlushBuffer();
            return (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture); ;
        }

        public void GetProbeTemperatureWithoutResponse()
        {
            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7");
        }

        public void SetDeviceToBeTested(int deviceNumber)
        {
            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "6", deviceNumber.ToString());
        }

        public void SetGreenLed(int deviceNumber)
        {
            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", deviceNumber.ToString(), "1");
        }

        public void SetRedLed(int deviceNumber)
        {
            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", deviceNumber.ToString(), "0");
        }

        //public double ConvertToCorrectCurrentMeasurement(double x)
        //{
        //    x = (x / 10.3);
        //    return -3.2101 + (1.4537 * x) + (0.0034* Math.Pow(x, 2));
        //}
        public double ConvertToCorrectCurrentMeasurement(double x)
        {
            x = (x / 10) - 37;
            return _jsonConfiguration.TestThresholds.CurrentConsumptionConfiguration.C + (_jsonConfiguration.TestThresholds.CurrentConsumptionConfiguration.B * x) + (_jsonConfiguration.TestThresholds.CurrentConsumptionConfiguration.A * Math.Pow(x, 2));
        }
    }
}


////oxo
//using Core.Adapters.Interfaces;
//using Core.ConfigurationData;
//using Core.Constants;
//using Core.Exceptions;
//using Core.Repositories;
//using EFDataAccessLibrary.Enums;
//using Microsoft.Extensions.Logging;
//using Microsoft.Extensions.Options;
//using Polly;
//using System.Globalization;
//using System.Text;

//namespace Core.Adapters
//{
//    public sealed class InternalRFSerialAdapter : SerialAdapter, IRFSerialAdapter
//    {
//        private readonly string _errorResponse = "-1";
//        private readonly string _installationModeResponse = "ap://ap_main  Magnet count";
//        private char[] charsToTrim = { ' ', '\n', '\r' };
//        private static readonly object lockObject = new object();
//        private readonly ILogger<InternalRFSerialAdapter> _logger;
//        private readonly JSONConfiguration _jsonConfiguration;

//        private Policy RetryPolicy = Policy
//            .Handle<SerialErrorResponseException>()
//            .Or<InvalidResponseFormatException>()
//            .Or<System.TimeoutException>()
//            .WaitAndRetry(3, retryAttempt => TimeSpan.FromMilliseconds(100));

//        //public InternalRFSerialAdapter(TestJigRepository repo, ILogger<InternalRFSerialAdapter> logger) : base(repo, SerialPortTypes.InternalRFBoard)
//        //{
//        //    _logger = logger;
//        //}

//        public InternalRFSerialAdapter(TestJigRepository repo, ILogger<InternalRFSerialAdapter> logger, IOptions<JSONConfiguration> options) : base(repo, SerialPortTypes.InternalRFBoard)
//        {
//            _logger = logger;
//            _jsonConfiguration = options.Value;
//        }

//        private string ExecuteSerialCommand(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                return RetryPolicy.Execute(() =>
//                {
//                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                    Open();
//                    Write(command);
//                    Thread.Sleep(200);
//                    WaitForMessage();
//                    var response = ReadLine();
//                    var result = ParseResponse(response, command);
//                    Close();
//                    return result;
//                });
//            }
//        }




//        private string ExecuteSerialCommandWithoutRetryPolicy(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                Open();
//                Write(command);
//                Thread.Sleep(200);
//                WaitForMessage();
//                var response = ReadLine();
//                var result = ParseResponse(response, command);
//                Close();
//                return result;
//            }
//        }

//        private string ExecuteDiagnosticCommand(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                return RetryPolicy.Execute(() =>
//                {
//                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                    Open();
//                    Write(command);
//                    var response = ReadLine();
//                    var result = parseHumanResponse(response, command);
//                    Close();
//                    return result;
//                });
//            }
//        }

//        private string ExecuteDoNotValidateResponseCommand(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                return RetryPolicy.Execute(() =>
//                {
//                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                    Open();
//                    Write(command);
//                    var response = ReadLine();
//                    var result = ParseGetPossilbeExceptionValue(response, command);
//                    Close();
//                    return result;
//                });
//            }
//        }

//        private void ExecuteSerialCommandWithNoResponse(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                Open();
//                Write(command);
//                Close();
//                _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), "Response ignored");
//            }
//        }

//        public string parseHumanResponse(byte[] response, string command)
//        {
//            var message = Encoding.UTF8.GetString(response);
//            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);
//            if (message.Contains("Incorrect password"))
//            {
//                throw new Exception("Incorrect password");
//            }

//            if (message.Contains(_installationModeResponse))
//            {
//                throw new DeviceInInstallationModeException("Device is in installation mode");
//            }

//            if (message.Split(":")[1].Contains(_errorResponse))
//            {
//                throw new InvalidResponseFormatException("Error response received");
//            }

//            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
//            {
//                throw new Exception();
//            }

//            return Encoding.UTF8.GetString(response).Trim(charsToTrim);
//        }

//        private string ParseResponse(byte[] response, string command)
//        {
//            var message = Encoding.UTF8.GetString(response);
//            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);

//            if (!message.StartsWith("rp&"))
//            {
//                throw new Exception($"Invalid response format:  {message}");
//            }
//            if (message.Split(":")[1].Equals(_errorResponse))
//            {
//                throw new Exception($"Error response received:  {message}");
//            }

//            if (message.Contains(_installationModeResponse))
//            {
//                throw new DeviceInInstallationModeException("Device is in installation mode");
//            }

//            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
//            {
//                throw new Exception();
//            }
//            return message.Split(":")[1].Trim(charsToTrim);
//        }

//        private string ParseGetPossilbeExceptionValue(byte[] response, string command)
//        {
//            var message = Encoding.UTF8.GetString(response);
//            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);

//            if (!message.StartsWith("rp&"))
//            {
//                throw new Exception($"Invalid response format:  {message}");
//            }

//            if (message.Contains(_installationModeResponse))
//            {
//                throw new DeviceInInstallationModeException("Device is in installation mode");
//            }

//            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
//            {
//                throw new Exception();
//            }
//            return message.Split(":")[1].Trim(charsToTrim);
//        }

//        // Config base board for SVR
//        // SVR config at+jig = 0,0,1 - response should be 0,1
//        public int ConfigureBaseBoardForSVR()
//        {
//            string response = ExecuteSerialCommand(ConstRFCommandCodes.Jig, "0", "0", "1");

//            // Check response
//            if (response == "0,1")
//                return 1;

//            return 0;
//        }

//        public string LoginToSerialDebugInterface(string password)
//        {
//            return ExecuteDiagnosticCommand(ConstRFCommandCodes.Security, "1", "1", password);
//        }

//        public void LoginToSerialDebugInterfaceWithoutValidation(string password)
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.Security, "1", "1", password);
//        }

//        public string EnterProductionMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.ProductionMode, "1", "1");
//        }

//        public void EnterProductionModeWithoutValidation()
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.ProductionMode, "1", "1");
//        }

//        public string ExitProductionMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.ProductionMode, "1", "0");
//        }

//        public string ReadDataFromEEPROM(string address)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "0", address);
//        }

//        public string WriteDataToEEPROM(string address, string data)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "1", address, data);
//        }

//        public string StartCWTransmission()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "1");
//        }

//        public string StopCWTransmission()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "0");
//        }

//        public string ConfigureFrequencyCalibrationOffset(int offset)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "1", offset.ToString());
//        }

//        public int GetFrequencyOffset()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "1", "1"));
//        }

//        //public float GetAverageTemperature()
//        //{
//        //    float sum = 0;
//        //    sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//        //    sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//        //    sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);

//        //    return sum / 3;
//        //}

//        // public float GetTemperature()
//        //{
//        //    return (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//        //}

//        public float GetAverageTemperature()
//        {
//            float sum = 0;
//            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture);
//            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture);
//            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture);

//            return sum / 3;
//        }

//        public float GetTemperature()
//        {
//            return (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//        }

//        public string SendDataMessage()
//        {
//            // return ExecuteSerialCommand(ConstRFCommandCodes.RF, "E", "1", "0");
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "E", "1", "0");
//        }

//        public void SendDataMessageWithoutWaitingForResponse()
//        {
//            // ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RF, "E", "1", "0");
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RF, "E", "1", "0");
//        }

//        public string EnableProprietaryListenModeForSpecificChannel(int channel)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "D", "2", channel.ToString());
//        }

//        public string SendDataMessageUsingChannel(int channel)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "E", "2", channel.ToString());
//        }

//        public string DisableTemperatureCompensation()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "1", "3", "0");
//        }

//        public void SendDataMessageUsingChannelWithoutWaitingForResponse(int channel)
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RFExtended, "E", "2", channel.ToString());
//        }

//        public string QueryProprietaryRFMessageQueue()
//        {
//            // return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "1");
//            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "1");
//        }

//        public string ConfigureRSSICalibration(int calibration)
//        {
//            // return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "0", calibration.ToString());
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "0", calibration.ToString());
//        }

//        public int GetRSSIOffset()
//        {
//            return Convert.ToInt32(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RFExtended, "1", "0"));

//        }

//        public string EmptyProprietaryRFMessageQueue()
//        {
//            // return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "0");
//            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "0");
//        }


//        public string SetSerialNumber(string serialNumber)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "1", "2", serialNumber);
//        }

//        public string GetSerialNumber()
//        {
//            var num = Convert.ToInt64(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "0"));
//            string converted = num.ToString("X").PadLeft(8, '0').ToUpper();
//            _logger.LogDebug($"Converted serial number: {converted}");
//            return converted;
//        }

//        public string ResetSoftwareSystem(int resetDelay)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "0", resetDelay.ToString());
//        }

//        public string GetFirmwareVersion()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "1", "6");
//        }

//        public string EnterShutdownMode()
//        {
//            return ExecuteSerialCommandWithoutRetryPolicy(ConstRFCommandCodes.System, "0", "1", "3");
//        }

//        public string EnableProprietaryRFListenMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "D", "2", "1");
//        }

//        public string DisableProprietaryRFListenMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "D", "2", "0");
//        }

//        public string SetRFPowerLevels(int level)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "3", "0", level.ToString());
//        }

//        public string SetRfSwitchChannel(int Channel)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "5", Channel.ToString());
//        }

//        public void DisableReadOutProtection()
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.SystemExtended, "2", "2", "0");
//        }

//        public string EnableReadOutProtection()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "1");
//        }

//        public string SetProductionModeStatus()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "4", "1");
//        }

//        public string RestoreDeviceToFactoryDefaults()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "1", "4");
//        }

//        public string GetOptionBytesSetStatus()
//        {
//            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "3");
//        }

//        public float GetTemperatureOffset()
//        {
//            return (float)Convert.ToDouble(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.Info, "3", "2"));
//        }

//        public string GetReadoutProtectionValue()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "2");
//        }

//        public string SetTemperatureOffset(float offset)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "3", "1", offset.ToString());
//        }

//        public int GetSigfoxCounter()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "4"));
//        }

//        public string SetSigfoxCounter(int counter)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "3", counter.ToString());
//        }

//        public string ExtractSerialNumberFromDataMessage(string input)
//        {
//            string[] values = input.Split(',');
//            return values[0];
//        }

//        public int ExtractRSSILevelFromDataMessage(string input)
//        {
//            string[] values = input.Split(',');
//            return int.Parse(values[1]);
//        }

//        public int ExtractVoltageFromDataMessage(string input)
//        {
//            string[] values = input.Split(',');
//            return int.Parse(values[2]);
//        }

//        public bool LoginAndEnterProductionMode(string Password)
//        {
//            try
//            {
//                LoginToSerialDebugInterface(Password);
//                EnterProductionMode();
//                return true;
//            }
//            catch
//            {
//                return false;
//            }
//        }


//        public bool LoginAndEnterProductionModeWithoutValidation(string Password)
//        {
//            try
//            {
//                LoginToSerialDebugInterfaceWithoutValidation(Password);
//                Thread.Sleep(100);
//                EnterProductionModeWithoutValidation();
//                return true;
//            }
//            catch
//            {
//                return false;
//            }
//        }

//        public void FlushBufferDynamically()
//        {
//            //Empty the serial port buffer
//            Open();
//            WaitForMessage();
//            string FlushedBytes = string.Empty;
//            var byteList = new List<byte>();
//            while (true)
//            {
//                try
//                {
//                    if (_serialPort.BytesToRead > 0)
//                    {
//                        byte[] buffer = new byte[_serialPort.BytesToRead];
//                        _serialPort.Read(buffer, 0, buffer.Length);
//                        FlushedBytes += Encoding.UTF8.GetString(buffer);
//                        if (FlushedBytes.Contains("ap://ap_main  Magnet count"))
//                        {
//                            throw new DeviceInInstallationModeException("Device is in installation mode");
//                        }
//                    }
//                    else
//                    {
//                        _logger.LogDebug($"Bytes flushed: {FlushedBytes}");
//                        Close();
//                        return;
//                    }
//                }
//                catch (TimeoutException)
//                {
//                    _logger.LogDebug($"Bytes flushed: {FlushedBytes}");
//                    _logger.LogInformation("Timeout exception");
//                    Close();
//                    return;
//                }
//                Thread.Sleep(300);
//            }
//        }
//        public int GetBatVoltage()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "0", "10"));
//        }

//        public int GetV_OPVoltage()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "1", "10"));
//        }

//        public int Get3V3Voltage()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "2", "10"));
//        }

//        public int GetSlowCurrentMeasurement()
//        {
//            double rawValue = (Convert.ToDouble(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "4", "10")));

//            return (int)(ConvertToCorrectCurrentMeasurement(rawValue)) + 27;
//        }

//        public int GetCurrentMeasurement()
//        {
//            double rawValue = Convert.ToDouble(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "4", "10"));
//            return (int)Math.Round(ConvertToCorrectCurrentMeasurement(rawValue));
//        }

//        public int GetCurrentMeasurementLowCurrent()
//        {
//            return (Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "2", "5", "10")) / 10) - 3;
//        }

//        public float GetProbeTemperature()
//        {
//            FlushBuffer();
//            FlushBuffer();
//            return (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7"), CultureInfo.InvariantCulture); ;
//        }

//        public void GetProbeTemperatureWithoutResponse()
//        {
//            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "7");
//        }

//        public void SetDeviceToBeTested(int deviceNumber)
//        {
//            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "6", deviceNumber.ToString());
//        }

//        public void SetGreenLed(int deviceNumber)
//        {
//            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", deviceNumber.ToString(), "1");
//        }

//        public void SetRedLed(int deviceNumber)
//        {
//            ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", deviceNumber.ToString(), "0");
//        }



//        //public double ConvertToCorrectCurrentMeasurement(double x)
//        //{
//        //    x = (x / 10.3);
//        //    return -3.2101 + (1.4537 * x) + (0.0034* Math.Pow(x, 2));
//        //}
//        public double ConvertToCorrectCurrentMeasurement(double x)
//        {
//            x = (x / 10.3);
//            return _jsonConfiguration.CurrentConsumptionConfiguration.C + (_jsonConfiguration.CurrentConsumptionConfiguration.B * x) + (_jsonConfiguration.CurrentConsumptionConfiguration.A * Math.Pow(x, 2));
//        }
//    }
//}


//using Core.Adapters.Interfaces;
//using Core.Constants;
//using Core.Exceptions;
//using Core.Repositories;
//using EFDataAccessLibrary.Enums;
//using Microsoft.Extensions.Logging;
//using Polly;
//using System.Globalization;
//using System.Text;

//namespace Core.Adapters
//{
//    public sealed class InternalRFSerialAdapter : SerialAdapter, IRFSerialAdapter
//    {
//        private readonly string _errorResponse = "-1";
//        private readonly string _installationModeResponse = "ap://ap_main  Magnet count";
//        private char[] charsToTrim = { ' ', '\n', '\r' };
//        private static readonly object lockObject = new object();
//        private readonly ILogger<InternalRFSerialAdapter> _logger;

//        private Policy RetryPolicy = Policy
//            .Handle<SerialErrorResponseException>()
//            .Or<InvalidResponseFormatException>()
//            .Or<System.TimeoutException>()
//            .WaitAndRetry(3, retryAttempt => TimeSpan.FromMilliseconds(100));

//        public InternalRFSerialAdapter(TestJigRepository repo, ILogger<InternalRFSerialAdapter> logger) : base(repo, SerialPortTypes.InternalRFBoard)
//        {
//            _logger = logger;
//        }

//        private string ExecuteSerialCommand(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                return RetryPolicy.Execute(() =>
//                {
//                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                    Open();
//                    Write(command);
//                    Thread.Sleep(200);
//                    WaitForMessage();
//                    var response = ReadLine();
//                    var result = ParseResponse(response, command);
//                    Close();
//                    return result;
//                });
//            }
//        }

//        private string ExecuteSerialCommandWithoutRetryPolicy(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                Open();
//                Write(command);
//                Thread.Sleep(200);
//                WaitForMessage();
//                var response = ReadLine();
//                var result = ParseResponse(response, command);
//                Close();
//                return result;
//            }
//        }

//        private string ExecuteDiagnosticCommand(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                return RetryPolicy.Execute(() =>
//                {
//                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                    Open();
//                    Write(command);
//                    var response = ReadLine();
//                    var result = parseHumanResponse(response, command);
//                    Close();
//                    return result;
//                });
//            }
//        }

//        private string ExecuteDoNotValidateResponseCommand(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                return RetryPolicy.Execute(() =>
//                {
//                    var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                    Open();
//                    Write(command);
//                    var response = ReadLine();
//                    var result = ParseGetPossilbeExceptionValue(response, command);
//                    Close();
//                    return result;
//                });
//            }
//        }

//        private void ExecuteSerialCommandWithNoResponse(string commandCode, params string[] arguments)
//        {
//            lock (lockObject)
//            {
//                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                Open();
//                Write(command);
//                Close();
//                _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), "Response ignored");
//            }
//        }

//        public string parseHumanResponse(byte[] response, string command)
//        {
//            var message = Encoding.UTF8.GetString(response);
//            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);
//            if (message.Contains("Incorrect password"))
//            {
//                throw new Exception("Incorrect password");
//            }

//            if (message.Contains(_installationModeResponse))
//            {
//                throw new DeviceInInstallationModeException("Device is in installation mode");
//            }

//            if (message.Split(":")[1].Contains(_errorResponse))
//            {
//                throw new InvalidResponseFormatException("Error response received");
//            }

//            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
//            {
//                throw new Exception();
//            }

//            return Encoding.UTF8.GetString(response).Trim(charsToTrim);
//        }

//        private string ParseResponse(byte[] response, string command)
//        {
//            var message = Encoding.UTF8.GetString(response);
//            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);

//            if (!message.StartsWith("rp&"))
//            {
//                throw new Exception($"Invalid response format:  {message}");
//            }
//            if (message.Split(":")[1].Equals(_errorResponse))
//            {
//                throw new Exception($"Error response received:  {message}");
//            }

//            if (message.Contains(_installationModeResponse))
//            {
//                throw new DeviceInInstallationModeException("Device is in installation mode");
//            }

//            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
//            {
//                throw new Exception();
//            }
//            return message.Split(":")[1].Trim(charsToTrim);
//        }

//        private string ParseGetPossilbeExceptionValue(byte[] response, string command)
//        {
//            var message = Encoding.UTF8.GetString(response);
//            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);

//            if (!message.StartsWith("rp&"))
//            {
//                throw new Exception($"Invalid response format:  {message}");
//            }

//            if (message.Contains(_installationModeResponse))
//            {
//                throw new DeviceInInstallationModeException("Device is in installation mode");
//            }

//            if (message.Contains("To continue, login using 'at+sec=1,1,password'"))
//            {
//                throw new Exception();
//            }
//            return message.Split(":")[1].Trim(charsToTrim);
//        }

//        public string LoginToSerialDebugInterface(string password)
//        {
//            return ExecuteDiagnosticCommand(ConstRFCommandCodes.Security, "1", "1", password);
//        }

//        public void LoginToSerialDebugInterfaceWithoutValidation(string password)
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.Security, "1", "1", password);
//        }

//        public string EnterProductionMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.ProductionMode, "1", "1");
//        }

//        public void EnterProductionModeWithoutValidation()
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.ProductionMode, "1", "1");
//        }

//        public string ExitProductionMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.ProductionMode, "1", "0");
//        }

//        public string ReadDataFromEEPROM(string address)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "0", address);
//        }

//        public string WriteDataToEEPROM(string address, string data)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "1", address, data);
//        }

//        public string StartCWTransmission()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "1");
//        }

//        public string StopCWTransmission()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "0");
//        }

//        public string ConfigureFrequencyCalibrationOffset(int offset)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "1", offset.ToString());
//        }

//        public int GetFrequencyOffset()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "1", "1"));
//        }

//        public float GetAverageTemperature()
//        {
//            float sum = 0;
//            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//            sum = sum + (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);

//            return sum / 3;
//        }

//        public float GetTemperature()
//        {
//            return (float)double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//        }

//        public string SendDataMessage()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "E", "1", "0");
//        }

//        public void SendDataMessageWithoutWaitingForResponse()
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RF, "E", "1", "0");
//        }

//        public string EnableProprietaryListenModeForSpecificChannel(int channel)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "D", "2", channel.ToString());
//        }

//        public string SendDataMessageUsingChannel(int channel)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "E", "2", channel.ToString());
//        }

//        public string DisableTemperatureCompensation()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "1", "3", "0");
//        }

//        public void SendDataMessageUsingChannelWithoutWaitingForResponse(int channel)
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.RFExtended, "E", "2", channel.ToString());
//        }

//        public string QueryProprietaryRFMessageQueue()
//        {
//            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "1");
//        }

//        public string ConfigureRSSICalibration(int calibration)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "0", calibration.ToString());
//        }

//        public int GetRSSIOffset()
//        {
//            return Convert.ToInt32(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RFExtended, "1", "0"));
//        }

//        public string EmptyProprietaryRFMessageQueue()
//        {
//            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "0");
//        }


//        public string SetSerialNumber(string serialNumber)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "1", "2", serialNumber);
//        }

//        public string GetSerialNumber()
//        {
//            var num = Convert.ToInt64(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "0"));
//            string converted = num.ToString("X").PadLeft(8, '0').ToUpper();
//            _logger.LogDebug($"Converted serial number: {converted}");
//            return converted;
//        }

//        public string ResetSoftwareSystem(int resetDelay)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "0", resetDelay.ToString());
//        }

//        public string GetFirmwareVersion()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "1", "6");
//        }

//        public string EnterShutdownMode()
//        {
//            return ExecuteSerialCommandWithoutRetryPolicy(ConstRFCommandCodes.System, "0", "1", "3");
//        }

//        public string EnableProprietaryRFListenMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "D", "2", "1");
//        }

//        public string DisableProprietaryRFListenMode()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "D", "2", "0");
//        }

//        public string SetRFPowerLevels(int level)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "3", "0", level.ToString());
//        }

//        public void DisableReadOutProtection()
//        {
//            ExecuteSerialCommandWithNoResponse(ConstRFCommandCodes.SystemExtended, "2", "2", "0");
//        }

//        public string EnableReadOutProtection()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "1");
//        }

//        public string SetProductionModeStatus()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "4", "1");
//        }

//        public string RestoreDeviceToFactoryDefaults()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.System, "0", "1", "4");
//        }

//        public string GetOptionBytesSetStatus()
//        {
//            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "3");
//        }

//        public float GetTemperatureOffset()
//        {
//            return (float)Convert.ToDouble(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.Info, "3", "2"));
//        }

//        public string GetReadoutProtectionValue()
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.SystemExtended, "2", "2", "2");
//        }

//        public string SetTemperatureOffset(float offset)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "3", "1", offset.ToString());
//        }

//        public int GetSigfoxCounter()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "4"));
//        }

//        public string SetSigfoxCounter(int counter)
//        {
//            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "3", counter.ToString());
//        }

//        public string ExtractSerialNumberFromDataMessage(string input)
//        {
//            string[] values = input.Split(',');
//            return values[0];
//        }

//        public int ExtractRSSILevelFromDataMessage(string input)
//        {
//            string[] values = input.Split(',');
//            return int.Parse(values[1]);
//        }

//        public int ExtractVoltageFromDataMessage(string input)
//        {
//            string[] values = input.Split(',');
//            return int.Parse(values[2]);
//        }

//        public bool LoginAndEnterProductionMode(string Password)
//        {
//            try
//            {
//                LoginToSerialDebugInterface(Password);
//                EnterProductionMode();
//                return true;
//            }
//            catch
//            {
//                return false;
//            }
//        }


//        public bool LoginAndEnterProductionModeWithoutValidation(string Password)
//        {
//            try
//            {
//                LoginToSerialDebugInterfaceWithoutValidation(Password);
//                Thread.Sleep(100);
//                EnterProductionModeWithoutValidation();
//                return true;
//            }
//            catch
//            {
//                return false;
//            }
//        }

//        public void FlushBufferDynamically()
//        {
//            //Empty the serial port buffer
//            Open();
//            WaitForMessage();
//            string FlushedBytes = string.Empty;
//            var byteList = new List<byte>();
//            while (true)
//            {
//                try
//                {
//                    if (_serialPort.BytesToRead > 0)
//                    {
//                        byte[] buffer = new byte[_serialPort.BytesToRead];
//                        _serialPort.Read(buffer, 0, buffer.Length);
//                        FlushedBytes += Encoding.UTF8.GetString(buffer);
//                        if (FlushedBytes.Contains("ap://ap_main  Magnet count"))
//                        {
//                            throw new DeviceInInstallationModeException("Device is in installation mode");
//                        }
//                    }
//                    else
//                    {
//                        _logger.LogDebug($"Bytes flushed: {FlushedBytes}");
//                        Close();
//                        return;
//                    }
//                }
//                catch (TimeoutException)
//                {
//                    _logger.LogDebug($"Bytes flushed: {FlushedBytes}");
//                    _logger.LogInformation("Timeout exception");
//                    Close();
//                    return;
//                }
//                Thread.Sleep(300);
//            }
//        }
//    }
//}
