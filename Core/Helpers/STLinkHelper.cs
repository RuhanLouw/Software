using CliWrap;
using Core.Classes;
using Core.ConfigurationData;
using Core.Exceptions;
using Core.Repositories;
using Microsoft.Extensions.Options;
using Serilog;
using System.Text;

namespace Core.Helpers
{
    public class STLinkHelper
    {
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;

        public STLinkHelper(TestJigRepository repo, IOptions<JSONConfiguration> options)
        {
            _repo = repo;
            _jsonConfiguration = options.Value;
        }

        public async Task<bool> IsConnectedAsync()
        {
            var errors = new StringBuilder();
            var Output = new StringBuilder();
            try
            {
                var command = CliWrap.Cli.Wrap("sudo")
                     .WithArguments(new[] { "st-info", "--probe" })
                     .WithStandardOutputPipe(PipeTarget.ToStringBuilder(Output));
                await command.ExecuteAsync();
                if (Output.ToString().Contains("0x497"))
                {
                    Log.Information("Chip id has been found");
                    return true;
                }
                else
                {
                    Log.Information("ST-Link did not find the device");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
                return false;
            }
        }

        public async Task GetInfoAsync(string address, string outputPath)
        {
            var errors = new StringBuilder();
            var output = new StringBuilder();
            var command = CliWrap.Cli.Wrap("sudo")
                 .WithArguments(new[] { "st-flash", "--reset", "read", outputPath, address, "32" })
                 .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors))
                 .WithStandardOutputPipe(PipeTarget.ToStringBuilder(output));

            // Old behavior retained for traceability:
            // the code only waited for the first completed task, so a fast command failure could be treated as success.
            // var cancellationTokenSource = new CancellationTokenSource();
            // var commandTask = command.ExecuteAsync(cancellationTokenSource.Token);
            // var timeoutTask = Task.Delay(30_000);
            // var completedTask = await Task.WhenAny(commandTask, timeoutTask);
            // if (completedTask == timeoutTask)
            // {
            //     cancellationTokenSource.Cancel();
            //     Log.Error("STlink timeout occurred");
            //     throw new STLinkTimeoutException(command.ToString());
            // }

            await ExecuteCommandWithTimeoutAsync(command, 30_000);

            Log.Debug("ST-Link read errors: " + errors.ToString());
            Log.Debug("ST-Link read output: " + output.ToString());
        }

        public async Task<bool> EraseFlashAsync()
        {
            var errors = new StringBuilder();
            try
            {
                var command = CliWrap.Cli.Wrap("sudo")
                 .WithArguments(new[] { "st-flash", "--freq=8000", "erase", "0x08000000", "262144" })
                 .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));

                // Old behavior retained for traceability:
                // var cancellationTokenSource = new CancellationTokenSource();
                // var commandTask = command.ExecuteAsync(cancellationTokenSource.Token);
                // var timeoutTask = Task.Delay(30_000);
                // var completedTask = await Task.WhenAny(commandTask, timeoutTask);
                // if (completedTask == timeoutTask)
                // {
                //     cancellationTokenSource.Cancel();
                //     Log.Error("STlink timeout occurred");
                //     throw new STLinkTimeoutException(command.ToString());
                // }

                await ExecuteCommandWithTimeoutAsync(command, 30_000);

                return true;
            }
            catch (Exception ex) when (!(ex is STLinkTimeoutException))
            {
                Log.Error(ex.Message);
                return false;
            }
        }

        public async Task<bool> EraseCredentialFlashAsync()
        {
            var errors = new StringBuilder();
            try
            {
                var command = CliWrap.Cli.Wrap("sudo")
                 .WithArguments(new[] { "st-flash", "--freq=8000", "erase", "0x0803F000", "2048" })
                 .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));

                // Old behavior retained for traceability:
                // var cancellationTokenSource = new CancellationTokenSource();
                // var commandTask = command.ExecuteAsync(cancellationTokenSource.Token);
                // var timeoutTask = Task.Delay(30_000);
                // var completedTask = await Task.WhenAny(commandTask, timeoutTask);
                // if (completedTask == timeoutTask)
                // {
                //     cancellationTokenSource.Cancel();
                //     Log.Error("STlink timeout occurred");
                //     throw new STLinkTimeoutException(command.ToString());
                // }

                await ExecuteCommandWithTimeoutAsync(command, 30_000);

                return true;
            }
            catch (Exception ex) when (!(ex is STLinkTimeoutException))
            {
                Log.Error(ex.Message);
                return false;
            }
        }

        public async Task<bool> WriteFileToFlashAsync(string filePath, string address)
        {
            var errors = new StringBuilder();
            var output = new StringBuilder();
            try
            {
                var command = CliWrap.Cli.Wrap("sudo")
                                 .WithArguments(new[] { "st-flash", "--connect-under-reset", "--freq=8000", "write", filePath, address })
                                 .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors))
                                 .WithStandardOutputPipe(PipeTarget.ToStringBuilder(output));

                // Old behavior retained for traceability:
                // var cancellationTokenSource = new CancellationTokenSource();
                // var commandTask = command.ExecuteAsync(cancellationTokenSource.Token);
                // var timeoutTask = Task.Delay(60_000);
                // var completedTask = await Task.WhenAny(commandTask, timeoutTask);
                // if (completedTask == timeoutTask)
                // {
                //     cancellationTokenSource.Cancel();
                //     Log.Error("STlink timeout occurred");
                //     throw new STLinkTimeoutException(command.ToString());
                // }

                await ExecuteCommandWithTimeoutAsync(command, 60_000);

                Log.Debug("Errors:" + errors.ToString());
                Log.Debug("Output:" + output.ToString());

                return true;
            }
            catch (Exception ex) when (!(ex is STLinkTimeoutException))
            {
                Log.Error(ex.Message);
                return false;
            }
        }

        private static async Task ExecuteCommandWithTimeoutAsync(Command command, int timeoutMilliseconds)
        {
            using var cancellationTokenSource = new CancellationTokenSource();
            var commandTask = command.ExecuteAsync(cancellationTokenSource.Token);
            var timeoutTask = Task.Delay(timeoutMilliseconds);
            var completedTask = await Task.WhenAny(commandTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                cancellationTokenSource.Cancel();
                Log.Error("STlink timeout occurred");
                throw new STLinkTimeoutException(command.ToString());
            }

            await commandTask;
        }

        public DeviceInformation GetInfoFromFile(string filePath)
        {
            byte[] info = File.ReadAllBytes(filePath);
            var hexString = BitConverter.ToString(info);
            Log.Information($"Read hex string: {hexString}");
            return excractDataFromHexString(hexString);
        }

        public void GenerateTempSerialBinaryFile(string SerialNumber, string filePath)
        {
            string line1 = SerialNumber;
            SerialNumber = line1;
            string newserial = "";
            newserial += line1[6].ToString() + line1[7].ToString();
            newserial += line1[4].ToString() + line1[5].ToString();
            newserial += line1[2].ToString() + line1[3].ToString();
            newserial += line1[0].ToString() + line1[1].ToString();
            string hexString = newserial + "000000000000000000000000";
            hexString += "00000000000000000000000000000000";
            //Convert the hex string to a byte array
            var bytes = Enumerable.Range(0, hexString.Length)
                 .Where(x => x % 2 == 0)
                 .Select(x => Convert.ToByte(hexString.Substring(x, 2), 16))
                 .ToArray();
            SaveByteArrayToFile(bytes, filePath);
        }

        private DeviceInformation excractDataFromHexString(string hexstring)
        {
            hexstring = hexstring.Replace("-", "");
            string newserial = "";
            newserial += hexstring[6].ToString() + hexstring[7].ToString();
            newserial += hexstring[4].ToString() + hexstring[5].ToString();
            newserial += hexstring[2].ToString() + hexstring[3].ToString();
            newserial += hexstring[0].ToString() + hexstring[1].ToString();
            return new DeviceInformation
            {
                SerialNumber = newserial,
                Pac = hexstring.Substring(8, 16),
                Key = hexstring.Substring(32, 32)
            };
        }

        public void GenerateSerializationFile(string SerialNumber, string pacNumber, string key, string configurationData, string filePath)
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            // Reversing the serial number by groups of 2 characters
            string newserial = "";
            newserial += SerialNumber[6].ToString() + SerialNumber[7].ToString();
            newserial += SerialNumber[4].ToString() + SerialNumber[5].ToString();
            newserial += SerialNumber[2].ToString() + SerialNumber[3].ToString();
            newserial += SerialNumber[0].ToString() + SerialNumber[1].ToString();

            //assign password that is generated from serial number 
            string line1 = newserial + pacNumber + configurationData;
            line1 += key;
            string hexString = line1;

            //Convert hex string to byte array
            var bytes = Enumerable.Range(0, hexString.Length)
                 .Where(x => x % 2 == 0)
                 .Select(x => Convert.ToByte(hexString.Substring(x, 2), 16))
                 .ToArray();
            // Saving the byte array to a file
            SaveByteArrayToFile(bytes, filePath);
        }


        public string GenerateConfigurationData(int frequencyCorrection, int RSSICorrection)
        {
            string FreqCorrection;
            string RSSIOffset;

            //Create the hex data for the frequency offset and RSSI offset
            if (frequencyCorrection >= 0)
            {
                //Positive
                Log.Information("Freq is positive");
                uint number = Convert.ToUInt32(Math.Abs(frequencyCorrection));
                uint sign = 0b_0000_0000_0000_0000_0000_0000;
                FreqCorrection = $"{(number | sign).ToString("X").PadLeft(6, '0')}";
                Log.Debug($"FreqCorrection: {FreqCorrection}");
            }
            else
            {
                //Negative
                Log.Information("Freq is negative");
                uint number = Convert.ToUInt32(Math.Abs(frequencyCorrection));
                uint sign = 0b_1000_0000_0000_0000_0000_0000;
                FreqCorrection = $"{(number | sign).ToString("X").PadLeft(6, '0')}";
                Log.Debug($"FreqCorrection: {FreqCorrection}");
            }

            if (RSSICorrection >= 0)
            {
                //Positive
                Log.Information("RSSI is positive");
                uint number = Convert.ToUInt32(Math.Abs(RSSICorrection));
                uint sign = 0b_0000_0000;
                RSSIOffset = $"{(number | sign).ToString("X").PadLeft(2, '0')}";
                Log.Debug($"RFSSICorrection:  {RSSIOffset}");
            }
            else
            {
                //Negative
                Log.Information("RSSI is negative");
                uint number = Convert.ToUInt32(Math.Abs(RSSICorrection));
                uint sign = 0b_1000_0000;
                RSSIOffset = $"{(number | sign).ToString("X").PadLeft(2, '0')}";
                Log.Debug($"RFSSICorrection: {RSSIOffset}");
            }
            //combine the data and tunr into hex string
            return RSSIOffset + FreqCorrection;
        }

        private void SaveByteArrayToFile(byte[] data, string filePath)
        {
            using var writer = new BinaryWriter(File.OpenWrite(filePath));
            writer.Write(data);
            writer.Close();
        }


        public async Task<string> GenerateFailedSerialNumber()
        {
            var count = await _repo.GetCounter();

            count.Count++;

            string SerialNumber = $"F{_jsonConfiguration.JigConfiguration.JigNumber}";
            for (int i = 0; i < 6 - count.Count.ToString().Length; i++)
            {
                SerialNumber += "0";
            }
            SerialNumber += count.Count;

            await _repo.UpdateCounter(count);

            return SerialNumber;
        }

        public async Task WriteFailedSerialNumber(string serialNumber)
        {
            GenerateTempSerialBinaryFile(serialNumber, _jsonConfiguration.FilePaths.RewriteSerialNumberFile);

            if (!await WriteFileToFlashAsync(_jsonConfiguration.FilePaths.RewriteSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
            {
                Log.Error("Unable to write failed serial number to flash");
            }
        }
    }
}
