
using ASA110_Test_Jig.Jobs;
using ASA110_Test_Jig.Orchestrator_s;
using ASA110_Test_Jig.Services;
using ASA110_Test_Jig.Startup_Procedures;
using ASA110_Test_Jig.Tests.DCS01Tests;

//using ASA110_Test_Jig.Tests.DCS01Tests;
using ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests;
using ASA110_Test_Jig.Tests.StandardTests;
using Blazored.Toast;
using Core.Adapters;
using Core.ConfigurationData;
using Core.Helpers;
using Core.Repositories;
using EFDataAccessLibrary.DataAccess;
using Microsoft.EntityFrameworkCore;
using Quartz;
using Serilog;
using System.Device.Gpio;
using System.IO.Ports;

internal class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Configuration.SetBasePath(Directory.GetCurrentDirectory());
        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
        builder.Configuration.AddEnvironmentVariables();

        // Add services to the container.
        builder.Services.AddRazorPages();
        builder.Services.AddServerSideBlazor();
        builder.Services.AddBlazoredToast();

        #region Logging
#if !EFTOOLS
        var logger = new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .CreateLogger();
        builder.Services.AddLogging(loggingBuilder =>
        {
            loggingBuilder.ClearProviders();
            loggingBuilder.AddSerilog(logger, dispose: true);
        });
#endif

        builder.Services.AddLogging(loggingBuilder =>
        {
            loggingBuilder.ClearProviders();
            loggingBuilder.AddSerilog(logger, dispose: true);
        });
        #endregion

        #region Custom Services
        builder.Services.AddDbContextFactory<TestJigContext>(options =>
        {
            options.UseSqlite(
                builder.Configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly("EFDataAccessLibrary"));
        });

        builder.Services.AddSingleton<GpioController>(sp =>
        {
            return new GpioController(PinNumberingScheme.Logical);
        });

       // builder.Services.AddSingleton<GPIOAdapter>();
        builder.Services.AddSingleton<GPIOOrchestrator>();

        builder.Services.Configure<JSONConfiguration>(builder.Configuration.GetSection(JSONConfiguration.ConfigurationKey));

        builder.Services.AddScoped<TestJigRepository>();
        builder.Services.AddScoped<PhoenixSerialAdapter>();
        builder.Services.AddScoped<InternalRFSerialAdapter>();
        builder.Services.AddScoped<ExternalRFSerialAdapter>();
        builder.Services.AddScoped<STLinkHelper>();
        builder.Services.AddScoped<TunePCB>();
        builder.Services.AddScoped<UserService>();
       // builder.Services.AddSingleton<SerialPort>();
       builder.Services.AddSingleton<GPIOOrchestrator>();

        builder.Services.AddScoped<TestOrchestrator>();
        // builder.Services.AddSingleton<TestOrchestrator>();


        //Standard tests
        builder.Services.AddTransient<CheckInternalTemperature>();
        builder.Services.AddTransient<MeasureBatteryInputVoltage>();
        builder.Services.AddTransient<MeasureProtectedInputVoltage>();
        builder.Services.AddTransient<MeasureRegulatedVoltage>();
        builder.Services.AddTransient<CheckForSerialNumberExistence>();
        builder.Services.AddTransient<EnableDisableMeasureUnprogrammedCurrentConsumption>();
        builder.Services.AddTransient<CheckReedSwitchStatus>();
        builder.Services.AddTransient<FlashFirmwareToDevice>();
        builder.Services.AddTransient<ConfigureTemperatureOffset>();
        builder.Services.AddTransient<EEPROMAccessAndStorageTest>();
        builder.Services.AddTransient<RFCenterFrequencyTuning>();
        builder.Services.AddTransient<RFReceiverAndRSSICalibration>();
        builder.Services.AddTransient<RFTransmissionPower>();
        builder.Services.AddTransient<EnterShutdownMode>();
        builder.Services.AddTransient<MeasureShutdownCurrentConsumption>();
        builder.Services.AddTransient<AssignSerialNumber>();
        builder.Services.AddTransient<PrintLabelWithSerialNumber>();

        //Use BLEPackage for the following tests
        builder.Services.AddTransient<BLEPackage>();
        builder.Services.AddTransient<ImaxRun>();
        builder.Services.AddTransient<BLEFlashFirmware>();
        builder.Services.AddTransient<BlEMacAddress>();
        builder.Services.AddTransient<ReadBLEKey>();
        builder.Services.AddTransient<BleFirmWareBuild>();
        builder.Services.AddTransient<BleFieldMode>();
        builder.Services.AddTransient<BLEAssignHubbleKey>();
        builder.Services.AddTransient<DeepSleepCurrent>();
        builder.Services.AddTransient<SFXFlashFirWare>();
        builder.Services.AddTransient<VoltageMCU>();
        builder.Services.AddTransient<BLEHibernationCurrent>();
       //-------------------------------------
       //Firmware flash Only(FFO) tests

        builder.Services.AddTransient<SFXSerialNumber>();
        builder.Services.AddTransient<SfxTxRSSI>();
        builder.Services.AddTransient<SfxTxCurrent>();
        builder.Services.AddTransient<SfxRxRSSI>();
        builder.Services.AddTransient<SFXFirmwareVersion>();
        
        builder.Services.AddTransient<BleAdvertiseRSSI>();
        builder.Services.AddTransient<BleAdvertiseCurrent>();
        builder.Services.AddTransient<EnableDisablePrintLabel>();
        builder.Services.AddTransient<BLEPackage>();
        builder.Services.AddTransient<PrintMacLabel>();
        builder.Services.AddTransient<DCS01PrintMacIcasa>();

        builder.Services.AddTransient<FFOCheckInternalTemperature>();
        builder.Services.AddTransient<FFODisableReadOutProtection>();
        builder.Services.AddTransient<FFOFlashFirmwareToDevice>();
        builder.Services.AddTransient<FFOConfigureTemperatureOffset>();
        builder.Services.AddTransient<FFOEnableReadOutProtection>();
        builder.Services.AddTransient<BLEPackage>();
        #endregion

        builder.Services.AddQuartz(q =>
        {
            if (builder.Configuration.GetValue<bool>("JobSettings:SyncTestResultsJobEnabled"))
            {
                //Add the sync test results job
                var SyncTestResultsJobKey = new JobKey("SyncTestResults");
                q.AddJob<SyncTestResultsJob>(opts => opts.WithIdentity(SyncTestResultsJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(SyncTestResultsJobKey)
                    .WithIdentity("SyncTestResults-trigger")
                    //Job triggers every 5 minutes
                    .WithCronSchedule("0 */1 * * * ?"));
            }

            if (builder.Configuration.GetValue<bool>("JobSettings:FetchNewSerialNumbersJobEnabled"))
            {
                //Add the fetch new serial numbers job
                var FetchSerialNumbersJobKey = new JobKey("FetchSerialNumbers");
                q.AddJob<FetchNewSerialNumbersJob>(opts => opts.WithIdentity(FetchSerialNumbersJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(FetchSerialNumbersJobKey)
                    .WithIdentity("FetchSerialNumbers-trigger")
                    //Job is triggered every 10 minutes
                    .WithCronSchedule("0 */10 * * * ?"));
            }

            if (builder.Configuration.GetValue<bool>("JobSettings:ManageFansJobEnabled"))
            {
                //Add the manage fans job
                var ManageFansJobKey = new JobKey("ManageFans");
                q.AddJob<ManageFansJob>(opts => opts.WithIdentity(ManageFansJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(ManageFansJobKey)

                    .WithIdentity("ManageFans-trigger")
                    //Run job every 5 seconds
                    .WithCronSchedule("*/5 * * * * ?"));
            }

            if (builder.Configuration.GetValue<bool>("JobSettings:SyncUsedSerialNumbersJobEnabled"))
            {
                //Add the sunc used serial numbers
                var SyncUsedSerialNumbersJobKey = new JobKey("SyncUsedSerialNumbers");
                q.AddJob<SyncUsedSerialNumbersJob>(opts => opts.WithIdentity(SyncUsedSerialNumbersJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(SyncUsedSerialNumbersJobKey)
                    .WithIdentity("SyncUsedSerialNumbers-trigger")
                    //Job is triggered every 2 minutes
                    .WithCronSchedule("0 */1 * * * ?"));
            }
        });

        builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        builder.Configuration.AddEnvironmentVariables();
        builder.Configuration.AddCommandLine(args);


        app.UseHttpsRedirection();

        app.UseStaticFiles();

        app.UseRouting();

        app.MapBlazorHub();
        app.MapFallbackToPage("/_Host");

        app.Run();
    }
}
//using ASA110_Test_Jig.Jobs;
//using ASA110_Test_Jig.Orchestrator_s;
//using ASA110_Test_Jig.Services;
//using ASA110_Test_Jig.Startup_Procedures;
//using ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests;
//using ASA110_Test_Jig.Tests.StandardTests;
//using Blazored.Toast;
//using Core.Adapters;
//using Core.ConfigurationData;
//using Core.Helpers;
//using Core.Repositories;
//using EFDataAccessLibrary.DataAccess;
//using Microsoft.EntityFrameworkCore;
//using Quartz;
//using Serilog;
//using System.Device.Gpio;

//internal class Program
//{
//    private static void Main(string[] args)
//    {
//        var builder = WebApplication.CreateBuilder(args);

//        builder.Configuration.SetBasePath(Directory.GetCurrentDirectory());
//        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
//        builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
//        builder.Configuration.AddEnvironmentVariables();

//        // Add services to the container.
//        builder.Services.AddRazorPages();
//        builder.Services.AddServerSideBlazor();
//        builder.Services.AddBlazoredToast();

//        #region Logging
//        var logger = new LoggerConfiguration()
//            .ReadFrom.Configuration(builder.Configuration)
//            .Enrich.FromLogContext()
//        .CreateLogger();

//        builder.Services.AddLogging(loggingBuilder =>
//        {
//            loggingBuilder.ClearProviders();
//            loggingBuilder.AddSerilog(logger, dispose: true);
//        });
//        #endregion

//        #region Custom Services
//        builder.Services.AddDbContextFactory<TestJigContext>(options =>
//        {
//            options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"));
//        });
//        builder.Services.Configure<JSONConfiguration>(builder.Configuration.GetSection(JSONConfiguration.ConfigurationKey));
//        builder.Services.AddScoped<TestJigRepository>();
//        builder.Services.AddScoped<PhoenixSerialAdapter>();
//        builder.Services.AddScoped<InternalRFSerialAdapter>();
//        builder.Services.AddScoped<ExternalRFSerialAdapter>();
//        builder.Services.AddScoped<STLinkHelper>();
//        builder.Services.AddScoped<TunePCB>();
//        builder.Services.AddTransient<UserService>();
//        builder.Services.AddSingleton<GPIOOrchestrator>();
//        builder.Services.AddSingleton<GpioController>();
//       // builder.Services.AddSingleton<GPIOAdapter>();
//        builder.Services.AddTransient<TestOrchestrator>();
//        // builder.Services.AddSingleton<TestOrchestrator>();


//        //Standard tests
//        builder.Services.AddTransient<CheckInternalTemperature>();
//        builder.Services.AddTransient<MeasureBatteryInputVoltage>();
//        builder.Services.AddTransient<MeasureProtectedInputVoltage>();
//        builder.Services.AddTransient<MeasureRegulatedVoltage>();
//        builder.Services.AddTransient<CheckForSerialNumberExistence>();
//        builder.Services.AddTransient<MeasureUnprogrammedCurrent>();
//        builder.Services.AddTransient<CheckReedSwitchStatus>();
//        builder.Services.AddTransient<FlashFirmwareToDevice>();
//        builder.Services.AddTransient<ConfigureTemperatureOffset>();
//        builder.Services.AddTransient<EEPROMAccessAndStorageTest>();
//        builder.Services.AddTransient<RFCenterFrequencyTuning>();
//        builder.Services.AddTransient<RFReceiverAndRSSICalibration>();
//        builder.Services.AddTransient<RFTransmissionPower>();
//        builder.Services.AddTransient<EnterShutdownMode>();
//        builder.Services.AddTransient<MeasureShutdownCurrentConsumption>();
//        builder.Services.AddTransient<AssignSerialNumber>();
//        builder.Services.AddTransient<PrintLabelWithSerialNumber>();

//        //Firmware flash Only(FFO) tests
//        builder.Services.AddTransient<FFOCheckInternalTemperature>();
//        builder.Services.AddTransient<FFODisableReadOutProtection>();
//        builder.Services.AddTransient<FFOFlashFirmwareToDevice>();
//        builder.Services.AddTransient<FFOConfigureTemperatureOffset>();
//        builder.Services.AddTransient<FFOEnableReadOutProtection>();
//        #endregion


//        //DCS01 Tests
//        //builder.Services.AddTransient<DCS01BattInpVoltage>();
//       // builder.Services.AddTransient<DCS01ProtInpVoltage>();  //ok  //needs to check AT command
//       // builder.Services.AddTransient<DCS01RegulatedVoltage>(); //ok //needs to check AT command
//       // builder.Services.AddTransient<DCS01UnprogrammedCurrentConsumption>(); //needs to check AT command
//      //  builder.Services.AddTransient<DCS01LowPowerCurrent>(); //needs to check AT command
//        //builder.Services.AddSingleton<DCS01SigfoxFirmwareVersion>();
//       // builder.Services.AddTransient<DCS01SigfoxSerialNumber>();// ok
//       // builder.Services.AddTransient<DCS01RSSICalibration>();
//       // builder.Services.AddTransient<DCS01RFTXRSSI>();
//       // builder.Services.AddTransient<DCS01FlashFirmwareToSfxMCU>();
//       // builder.Services.AddTransient<DCS01EnterShutdownMode>();
//        //private readonly DCS01FlashFirmwareToBTMCU dcS01FlashFirmwareToBTMCU;
//       // builder.Services.AddTransient<DCS01ReadBtMacAddress>();
//       // builder.Services.AddTransient<DCS01ReadBtKey>();
//        //builder.Services.AddSingleton<DCS01ShutdownCurrent>();
//      //  builder.Services.AddTransient<DCS01ShutdownCurrent>();


//        builder.Services.AddQuartz(q =>
//        {
//            if (builder.Configuration.GetValue<bool>("JobSettings:SyncTestResultsJobEnabled"))
//            {
//                //Add the sync test results job
//                var SyncTestResultsJobKey = new JobKey("SyncTestResults");
//                q.AddJob<SyncTestResultsJob>(opts => opts.WithIdentity(SyncTestResultsJobKey));

//                q.AddTrigger(opts => opts
//                    .ForJob(SyncTestResultsJobKey)
//                    .WithIdentity("SyncTestResults-trigger")
//                    //Job triggers every 5 minutes
//                    .WithCronSchedule("0 */1 * * * ?"));
//            }

//            if (builder.Configuration.GetValue<bool>("JobSettings:FetchNewSerialNumbersJobEnabled"))
//            {
//                //Add the fetch new serial numbers job
//                var FetchSerialNumbersJobKey = new JobKey("FetchSerialNumbers");
//                q.AddJob<FetchNewSerialNumbersJob>(opts => opts.WithIdentity(FetchSerialNumbersJobKey));

//                q.AddTrigger(opts => opts
//                    .ForJob(FetchSerialNumbersJobKey)
//                    .WithIdentity("FetchSerialNumbers-trigger")
//                    //Job is triggered every 10 minutes
//                    .WithCronSchedule("0 */10 * * * ?"));
//            }

//            if (builder.Configuration.GetValue<bool>("JobSettings:ManageFansJobEnabled"))
//            {
//                //Add the manage fans job
//                var ManageFansJobKey = new JobKey("ManageFans");
//                q.AddJob<ManageFansJob>(opts => opts.WithIdentity(ManageFansJobKey));

//                q.AddTrigger(opts => opts
//                    .ForJob(ManageFansJobKey)

//                    .WithIdentity("ManageFans-trigger")
//                    //Run job every 5 seconds
//                    .WithCronSchedule("*/5 * * * * ?"));
//            }

//            if (builder.Configuration.GetValue<bool>("JobSettings:SyncUsedSerialNumbersJobEnabled"))
//            {
//                //Add the sunc used serial numbers
//                var SyncUsedSerialNumbersJobKey = new JobKey("SyncUsedSerialNumbers");
//                q.AddJob<SyncUsedSerialNumbersJob>(opts => opts.WithIdentity(SyncUsedSerialNumbersJobKey));

//                q.AddTrigger(opts => opts
//                    .ForJob(SyncUsedSerialNumbersJobKey)
//                    .WithIdentity("SyncUsedSerialNumbers-trigger")
//                    //Job is triggered every 2 minutes
//                    .WithCronSchedule("0 */1 * * * ?"));
//            }
//        });

//        builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

//        var app = builder.Build();

//        // Configure the HTTP request pipeline.
//        if (!app.Environment.IsDevelopment())
//        {
//            app.UseExceptionHandler("/Error");
//            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
//            app.UseHsts();
//        }

//        builder.Configuration.AddEnvironmentVariables();
//        builder.Configuration.AddCommandLine(args);


//        app.UseHttpsRedirection();

//        app.UseStaticFiles();

//        app.UseRouting();

//        app.MapBlazorHub();
//        app.MapFallbackToPage("/_Host");

//        app.Run();
//    }
//}