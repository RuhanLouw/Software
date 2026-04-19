using CliWrap;
using Serilog;
using System.Text;

namespace Core.Helpers
{
    public static class OSHelper
    {
        public static void Reboot()
        {
            StringBuilder errors = new StringBuilder();
            try
            {
                var command = Cli.Wrap("sudo")
                                 .WithArguments(new[] { "reboot" })
                         .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));
                command.ExecuteAsync();
            }
            catch
            {
                Log.Error(errors.ToString());
            }
        }

        public static void Shutdown()
        {
            var errors = new StringBuilder();
            try
            {
                var command = Cli.Wrap("sudo")
                                 .WithArguments(new[] { "shutdown", "--n", "now" })
                         .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));
                command.ExecuteAsync();
            }
            catch
            {
                Log.Error(errors.ToString());
            }
        }

        public static void KillChromium()
        {
            var errors = new StringBuilder();
            try
            {
                var command = Cli.Wrap("sudo")
                                 .WithArguments(new[] { "pkill", "chromium" })
                         .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));
                command.ExecuteAsync();
            }
            catch
            {
                Log.Error(errors.ToString());
            }
        }

        public static void RemoveKeybinds()
        {
            RemoveCTRLKeybind();
            RemoveALTKeybind();
        }

        private static void RemoveCTRLKeybind()
        {
            Log.Information("Removing CTRL keys");
            //Left control
            var errors = new StringBuilder();
            try
            {
                var command = Cli.Wrap("xmodmap")
                                                 .WithArguments(new[] { "-e", "\"keycode 37= NoSymbol\"" })
                                         .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));
                command.ExecuteAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex.ToString());
                Log.Error(errors.ToString());
            }

            //Right control
            errors = new StringBuilder();
            try
            {
                var command = Cli.Wrap("xmodmap")
                                                 .WithArguments(new[] { "-e", "\"keycode 105= NoSymbol\"" })
                                         .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));
                command.ExecuteAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex.ToString());
                Log.Error(errors.ToString());
            }
        }

        private static void RemoveALTKeybind()
        {
            Log.Information("Removing ALT keys");
            //Left alt
            var errors = new StringBuilder();
            var output = new StringBuilder();
            try
            {
                var command = Cli.Wrap("xmodmap")
                          .WithArguments(new[] { "-e", "\"keycode 64= NoSymbol\"" })
                          .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors))
                          .WithStandardOutputPipe(PipeTarget.ToStringBuilder(output));
                command.ExecuteAsync();
                Log.Warning(output.ToString());
                Log.Warning(errors.ToString());
            }
            catch (Exception ex)
            {
                Log.Error(ex.ToString());
                Log.Error(errors.ToString());
            }

            //Right alt
            errors = new StringBuilder();
            output = new StringBuilder();
            try
            {
                var command = Cli.Wrap("xmodmap")
                                 .WithArguments(new[] { "-e", "\"keycode 108= NoSymbol\"" })
                         .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors))
                         .WithStandardOutputPipe(PipeTarget.ToStringBuilder(output));
                command.ExecuteAsync();

               Log.Warning(output.ToString());
                Log.Warning(errors.ToString());
            }
            catch (Exception ex)
            {
                Log.Error(ex.ToString());
                Log.Error(errors.ToString());
            }
        }

        private static void removeESCKeybind()
        {
            Log.Information("Removing ESC key");
            //This does not work and is being retested and maybe changed
            //The jig seems not to need the esc key disables as shift + esc does not open the task manager anymore
            var errors = new StringBuilder();
            try
            {
                var command = Cli.Wrap("sudo")
                                 .WithArguments(new[] { "xmodmap", "-e", "\"keycode 9= NoSymbol\"" })
                         .WithStandardErrorPipe(PipeTarget.ToStringBuilder(errors));
                command.ExecuteAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex.ToString());
                Log.Error(errors.ToString());
            }
        }
    }
}
