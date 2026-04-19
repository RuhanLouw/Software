using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Enums;
using Microsoft.Extensions.Logging;
using Polly;
using System.Text;

namespace Core.Adapters
{
    public class PhoenixSerialAdapter : SerialAdapter
    {
        private readonly string _errorResponse = "-1";
        private readonly ILogger<PhoenixSerialAdapter> _logger;

        private static readonly Policy RetryPolicy = Policy
            .Handle<TimeoutException>()
            .Or<Exception>()
            .WaitAndRetry(4, retryAttempt => TimeSpan.FromMilliseconds(200));
        public PhoenixSerialAdapter(TestJigRepository repo, ILogger<PhoenixSerialAdapter> logger) : base(repo, SerialPortTypes.InternalPhoenixBoard)
        {
            _logger = logger;
        }

        private string ExecuteSerialCommand(string commandCode, params string[] arguments)
        {
            return RetryPolicy.Execute(() =>
            {
                FlushBuffer();
                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                Open();
                Write(command);
                var response = ReadLine();
                var result = ParseResponse(response, command);
                Close();
                return result;
            });
        }

        private void ExecuteSerialCommandWithNoResponse(string commandCode, params string[] arguments)
        {
            FlushBuffer();
            RetryPolicy.Execute(() =>
            {
                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
                Open();
                Write(command);
                Close();
            });
        }

        private string ParseResponse(byte[] response, string command)
        {
            var message = Encoding.UTF8.GetString(response);
            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);
            if (!message.StartsWith("rp&"))
            {
                throw new Exception("Invalid response format");
            }

            if (message.Contains(_errorResponse))
            {
                throw new Exception("Error response received");
            }

            return Encoding.UTF8.GetString(response[7..]);
        }

        public int GetBATVoltage()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "1"));
        }

        public int GetV_OPVoltage()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "2"));
        }

        public int Get3v3Voltage()
        {
            return Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "3"));
        }

        public int GetSlowCurrentMeasurement()
        {
            double rawValue = (Convert.ToDouble(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "4")));

            return (int)(ConvertToCorrectCurrentMeasurement(rawValue)) + 27;
        }

        public int GetCurrentMeasurement()
        {
            double rawValue = Convert.ToDouble(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "5"));
            return (int)Math.Round(ConvertToCorrectCurrentMeasurement(rawValue));
        }

        public int GetCurrentMeasurementLowCurrent()
        {
            return (Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "6")) / 10) - 3;
        }

        public float GetProbeTemperature()
        {
            FlushBuffer();
            FlushBuffer();
            return (float)Convert.ToDouble(ExecuteSerialCommand(ConstPhoenixCommandCodes.Information, "3", "3")) / 1000;
        }

        public void GetProbeTemperatureWithoutResponse()
        {
            ExecuteSerialCommandWithNoResponse(ConstPhoenixCommandCodes.Information, "3", "3");
        }


        //public double ConvertToCorrectCurrentMeasurement(double x)
        //{
        //    x = (x / 10.3);
        //    return -3.2101 + (1.4537 * x) + (0.0034* Math.Pow(x, 2));
        //}
        public double ConvertToCorrectCurrentMeasurement(double x)
        {
            x = (x / 10.3);
            return -3.6007 + (1.4788 * x) + (0.0028 * Math.Pow(x, 2));
        }
    }
}


//using Core.Constants;
//using Core.Repositories;
//using EFDataAccessLibrary.Enums;
//using Microsoft.Extensions.Logging;
//using Polly;
//using System.Text;

//namespace Core.Adapters
//{
//    public class PhoenixSerialAdapter : SerialAdapter
//    {
//        private readonly string _errorResponse = "-1";
//        private readonly ILogger<PhoenixSerialAdapter> _logger;

//        private static readonly Policy RetryPolicy = Policy
//            .Handle<TimeoutException>()
//            .Or<Exception>()
//            .WaitAndRetry(4, retryAttempt => TimeSpan.FromMilliseconds(200));
//        public PhoenixSerialAdapter(TestJigRepository repo, ILogger<PhoenixSerialAdapter> logger) : base(repo, SerialPortTypes.InternalPhoenixBoard)
//        {
//            _logger = logger;
//        }

//        private string ExecuteSerialCommand(string commandCode, params string[] arguments)
//        {
//            return RetryPolicy.Execute(() =>
//            {
//                FlushBuffer();
//                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                Open();
//                Write(command);
//                var response = ReadLine();
//                var result = ParseResponse(response, command);
//                Close();
//                return result;
//            });
//        }

//        private void ExecuteSerialCommandWithNoResponse(string commandCode, params string[] arguments)
//        {
//            FlushBuffer();
//            RetryPolicy.Execute(() =>
//            {
//                var command = $"at+{commandCode}={string.Join(',', arguments)}\r";
//                Open();
//                Write(command);
//                Close();
//            });
//        }

//        private string ParseResponse(byte[] response, string command)
//        {
//            var message = Encoding.UTF8.GetString(response);
//            _logger.LogInformation("Command sent: {0} | Response: {1}", command.Replace('\r', ' '), message);
//            if (!message.StartsWith("rp&"))
//            {
//                throw new Exception("Invalid response format");
//            }

//            if (message.Contains(_errorResponse))
//            {
//                throw new Exception("Error response received");
//            }

//            return Encoding.UTF8.GetString(response[7..]);
//        }

//        public int GetBATVoltage()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "1"));
//        }

//        public int GetV_OPVoltage()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "2"));
//        }

//        public int Get3v3Voltage()
//        {
//            return Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "3"));
//        }

//        public int GetSlowCurrentMeasurement()
//        {
//            double rawValue = (Convert.ToDouble(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "4")));

//            return (int)(ConvertToCorrectCurrentMeasurement(rawValue)) + 27;
//        }

//        public int GetCurrentMeasurement()
//        {
//            double rawValue = Convert.ToDouble(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "5"));
//            return (int)Math.Round(ConvertToCorrectCurrentMeasurement(rawValue));
//        }

//        public int GetCurrentMeasurementLowCurrent()
//        {
//            return (Convert.ToInt32(ExecuteSerialCommand(ConstPhoenixCommandCodes.Power, "2", "1", "6")) / 10) - 3;
//        }

//        public float GetProbeTemperature()
//        {
//            FlushBuffer();
//            FlushBuffer();
//            return (float)Convert.ToDouble(ExecuteSerialCommand(ConstPhoenixCommandCodes.Information, "3", "3")) / 1000;
//        }

//        public void GetProbeTemperatureWithoutResponse()
//        {
//            ExecuteSerialCommandWithNoResponse(ConstPhoenixCommandCodes.Information, "3", "3");
//        }


//        //public double ConvertToCorrectCurrentMeasurement(double x)
//        //{
//        //    x = (x / 10.3);
//        //    return -3.2101 + (1.4537 * x) + (0.0034* Math.Pow(x, 2));
//        //}
//        public double ConvertToCorrectCurrentMeasurement(double x)
//        {
//            x = (x / 10.3);
//            return -3.6007 + (1.4788 * x) + (0.0028 * Math.Pow(x, 2));
//        }
//    }
//}
