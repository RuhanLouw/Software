//oxo
using Core.Adapters.Interfaces;
using Core.Constants;
using Core.Exceptions;
using Core.Repositories;
using EFDataAccessLibrary.Enums;
using Microsoft.Extensions.Logging;
using Polly;
using Serilog;
using System.Globalization;
using System.IO.Ports;
using System.Text;

namespace Core.Adapters
{
    public sealed class ExternalRFSerialAdapter : SerialAdapter, IRFSerialAdapter
    {
        private readonly string _errorResponse = "-1";
        private readonly string _installationModeResponse = "ap://ap_main  Magnet count";
        private char[] charsToTrim = { ' ', '\n', '\r' };
        private static readonly object lockObject = new object();
        private readonly ILogger<ExternalRFSerialAdapter> _logger;

        private Policy RetryPolicy = Policy
            .Handle<SerialErrorResponseException>()
            .Or<InvalidResponseFormatException>()
            .Or<System.TimeoutException>()
            .WaitAndRetry(3, retryAttempt => TimeSpan.FromMilliseconds(100));

        public ExternalRFSerialAdapter(TestJigRepository repo, ILogger<ExternalRFSerialAdapter> logger) : base(repo, SerialPortTypes.ExternalRFBoard)
        {
            _logger = logger;
        }


        private string ExecuteSerialCommand(string commandCode, params string[] arguments)
        {
            lock (lockObject)
            {
                try
                {
                    return RetryPolicy.Execute(() =>
                    {
                        try
                        {
                            var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                            _logger.LogInformation("Executing serial command: {Command}", command.Trim());

                            Open();
                            Write(command);
                            Thread.Sleep(200);
                            WaitForMessage();

                            var response = ReadLine();
                            var result = ParseResponse(response, command);

                            _logger.LogInformation("Command executed successfully: {Command} | Response: {Response}", command.Trim(), response);

                            return result;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogInformation(ex, "Error during serial command execution (command: {Command})", commandCode);
                            throw; // Rethrow so RetryPolicy can handle it
                        }
                        finally
                        {
                            try
                            {
                                Close();
                            }
                            catch (Exception closeEx)
                            {
                                _logger.LogInformation(closeEx, "Error closing serial port after executing command {Command}", commandCode);
                            }
                        }
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogInformation(ex, "Fatal error executing serial command {CommandCode} with args [{Arguments}]", commandCode, string.Join(",", arguments));
                    throw; // Optionally rethrow, depending on how you want upstream to handle failures
                }
            }
        }



        //private string ExecuteSerialCommand(string commandCode, params string[] arguments)
        //{
        //    lock (lockObject)
        //    {
        //        return RetryPolicy.Execute(() =>
        //        {
        //            var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
        //            Open();
        //            Write(command);
        //            Thread.Sleep(200);
        //            WaitForMessage();
        //            var response = ReadLine();
        //            var result = ParseResponse(response, command);
        //            Close();
        //            return result;
        //        });
        //    }
        //}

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
            sum = sum + (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
            sum = sum + (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
            sum = sum + (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);

            return sum / 3;
        }

        public float GetTemperature()
        {
            return (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
        }

        public string SendDataMessage()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "E", "1", "0");
        }

        public void SendDataMessageWithoutWaitingForResponse()
        {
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
            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "1");
        }

        public string ConfigureRSSICalibration(int calibration)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "1", "0", calibration.ToString());
        }

        public int GetRSSIOffset()
        {
            return Convert.ToInt32(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RFExtended, "1", "0"));
        }

        public string EmptyProprietaryRFMessageQueue()
        {
            return ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.RF, "D", "0", "0");
        }


        public string SetSerialNumber(string serialNumber)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.Info, "1", "2", serialNumber);
        }

        public string GetSerialNumber() //Sigfox serial number for svr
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

        public string SetRfSwitchChannel(int Channel)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.Jig, "1", "5", Channel.ToString());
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

        public string SetSfxPowerLevels(int level)
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RF, "2", "0", level.ToString());
        }

        public string StartHighPowerCwTransmission()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "2");
        }
        public string StopHighPowerCwTransmission()
        {
            return ExecuteSerialCommand(ConstRFCommandCodes.RFExtended, "2", "0", "3");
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
            return (float)Double.Parse(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.Info, "3", "2"), CultureInfo.InvariantCulture);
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
                // LoginToSerialDebugInterface(Password);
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
                // LoginToSerialDebugInterfaceWithoutValidation(Password);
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
                        if (FlushedBytes.Contains("ap://ap_main  Magnet count"))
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

                    //if (_serialPort.BytesToRead > 0)
                    //{
                    //    byte[] buffer = new byte[_serialPort.BytesToRead];
                    //    _serialPort.Read(buffer, 0, buffer.Length);
                    //    FlushedBytes += Encoding.UTF8.GetString(buffer);
                    //    if (FlushedBytes.Contains("ap://ap_main  Magnet count"))
                    //    {
                    //        throw new DeviceInInstallationModeException("Device is in installation mode");
                    //    }
                    //}
                    //else
                    //{
                    //    _logger.LogDebug($"Bytes flushed: {FlushedBytes}");
                    //    Close();
                    //    return;
                    //}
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
    }
}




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
//    public sealed class ExternalRFSerialAdapter : SerialAdapter, IRFSerialAdapter
//    {
//        private readonly string _errorResponse = "-1";
//        private readonly string _installationModeResponse = "ap://ap_main  Magnet count";
//        private char[] charsToTrim = { ' ', '\n', '\r' };
//        private static readonly object lockObject = new object();
//        private readonly ILogger<ExternalRFSerialAdapter> _logger;

//        private Policy RetryPolicy = Policy
//            .Handle<SerialErrorResponseException>()
//            .Or<InvalidResponseFormatException>()
//            .Or<System.TimeoutException>()
//            .WaitAndRetry(3, retryAttempt => TimeSpan.FromMilliseconds(100));

//        public ExternalRFSerialAdapter(TestJigRepository repo, ILogger<ExternalRFSerialAdapter> logger) : base(repo, SerialPortTypes.ExternalRFBoard)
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
//            sum = sum + (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//            sum = sum + (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
//            sum = sum + (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);

//            return sum / 3;
//        }

//        public float GetTemperature()
//        {
//            return (float)Double.Parse(ExecuteSerialCommand(ConstRFCommandCodes.Info, "2", "4"), CultureInfo.InvariantCulture);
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
//            return (float)Double.Parse(ExecuteDoNotValidateResponseCommand(ConstRFCommandCodes.Info, "3", "2"), CultureInfo.InvariantCulture);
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
