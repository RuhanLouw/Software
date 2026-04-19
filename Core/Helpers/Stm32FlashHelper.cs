using CliWrap;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Helpers
{
    public static class Stm32FlashHelper
    {
        public static async Task WriteToFlashAsync(string inputFilePath, string portName)
        {
            var errors = new StringBuilder();
            var output = new StringBuilder();

            try
            {
                var command = Cli.Wrap("sudo")
                                 .WithArguments(new[] { "stm32flash", "-b", "115200", "-w", inputFilePath, "-S", "0x08000000", "-v", portName })
                                 .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors))
                                 .WithStandardOutputPipe(PipeTarget.ToStringBuilder(output));
                await command.ExecuteAsync();
            }
            catch (Exception e)
            {
                throw new Exception(errors.ToString(), e);
            }
        }

        public static async Task ReadFromFlashAsync(string outputFilePath, string portName)
        {
            var errors = new StringBuilder();
            var output = new StringBuilder();

            try
            {
                if (File.Exists(outputFilePath))
                {
                    File.Delete(outputFilePath);
                }

                var command = Cli.Wrap("sudo")
                                 .WithArguments(new[] { "stm32flash", "-b", "115200", "-S", "0x08000000", "-r", outputFilePath, portName })
                                 .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors))
                                 .WithStandardOutputPipe(PipeTarget.ToStringBuilder(output));
                await command.ExecuteAsync();
            }
            catch (Exception e)
            {
                throw new Exception(errors.ToString(), e);
            }
        }
    }
}
