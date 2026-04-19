using ASA110_Test_Jig.Orchestrator_s;
using Core.ConfigurationData;
using Microsoft.Extensions.Options;
using Quartz;
using Serilog;


namespace ASA110_Test_Jig.Jobs
{
    public class ManageFansJob : IJob
    {
        public readonly JSONConfiguration _jsonConfiguration;
        private readonly GPIOOrchestrator _gpioOrchestrator;
        private readonly ILogger<ManageFansJob> _logger;

        public ManageFansJob(IConfiguration configuration, GPIOOrchestrator gpioOrchestrator, ILogger<ManageFansJob> logger, IOptions<JSONConfiguration> options)
        {
            _jsonConfiguration = options.Value;
            _gpioOrchestrator = gpioOrchestrator;
            _logger = logger;
        }

        public Task Execute(IJobExecutionContext context)
        {
            try
            {
                if (SharedStates.TestRunning == true)
                {
                    //Switch the fans on if a test is running
                    _gpioOrchestrator.EnableSystemFans();
                    _logger.LogInformation("Fans switched on due to a test running");
                }
                else
                {
                    int temperature = ReadTemperature();

                    if (temperature == -1000)
                    {
                        Log.Error("Invalid temperature returned fans will stay on until the temperature can be read again");
                        _gpioOrchestrator.EnableSystemFans();
                    }
                    else if (temperature > _jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature)
                    {
                        Log.Debug("Fans switched on due to internal temperature being too high");
                        _gpioOrchestrator.EnableSystemFans();
                    }
                    else if (temperature < _jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature - 20)
                    {
                        Log.Debug("Fans switched off due to internal temperature being 20 °C lower than the max temperature");
                        _gpioOrchestrator.DisableSystemFans();
                    }
                }
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Log.Error(ex.ToString(), "An error occurred while executing the manage fans job.");
                Log.Information("Manage fans job stopped");
                return Task.FromException(ex);
            }
        }


        public int ReadTemperature()
        {
            try
            {
                //This file contains the temperature information for the radxa zero CPU
                string thermalZonePath = "/sys/class/thermal/thermal_zone0/temp";
                string temperature = File.ReadAllText(thermalZonePath);
                int temperatureMilliCelsius = int.Parse(temperature);
                int temperatureCelsius = temperatureMilliCelsius / 1000;

                return temperatureCelsius;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to read CPU temperature: {ex.Message}");
                return -1000;
            }
        }
    }
}
