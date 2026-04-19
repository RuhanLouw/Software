using ASA110_Test_Jig.Models;
using ASA110_Test_Jig.Tests.StandardTests;
using Core.ConfigurationData;
using Core.ConfigurationData.TestConfiguration.TestThresholds;
using Core.Helpers;
using EFDataAccessLibrary.DataAccess;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Quartz;
using System.Net.Http.Headers;

namespace ASA110_Test_Jig.Jobs
{
    public class SyncTestResultsJob : IJob
    {
        private readonly IDbContextFactory<TestJigContext> _dbContextFactory;
        private readonly ILogger<SyncTestResultsJob> _logger;

        public SyncTestResultsJob(ILogger<SyncTestResultsJob> logger, IDbContextFactory<TestJigContext> dbContextFactory)
        {
            _logger = logger;
            _dbContextFactory = dbContextFactory;
        }

        public Task Execute(IJobExecutionContext context)
        {
            if (InternetConnectionHelper.CheckInternetConnection())
            {
                try
                {
                    using (var dbContext = _dbContextFactory.CreateDbContext())
                    {
                        var remotePayloads = (from test in dbContext.Tests
                                              join c in dbContext.Users on test.UserId equals c.UserId
                                              where (test.TestComplete == true) && (test.SyncStatus == false)
                                              select new
                                              {
                                                  Test = test,
                                                  RemotePayload = new
                                                  {
                                                      MessageId = "DSC01_Results",
                                                      Factory = test.Factory,
                                                      JigName = test.JigName,
                                                      ProductName = test.ProductName,
                                                      ProductCode = test.ProductCode,
                                                      HardwareVersion = test.HardwareVersion,
                                                      FirmwareVersion = test.FirmwareVersion,
                                                      ProductionRun = test.ProductionRun,
                                                      ProductionBatch = test.ProductionBatch,
                                                      TestUTC = test.TestUtc,
                                                      ReportedUTC = DateTime.UtcNow,
                                                      SerialNumber = test.SerialNumber,
                                                      JigOperator = c.UserName,
                                                      VoltageBattery = test.TestResults.BatteryVoltage,
                                                      ImaxUnprogrammed = test.TestResults.ImaxUnprogrammed,
                                                      VoltageProtection = test.TestResults.VoltageProtection,
                                                      VoltageMCU = test.TestResults.VoltageMCU,
                                                      ReedSwitchPresent = Convert.ToInt32(test.TestResults.ReedSwitchPresent),
                                                      EepromPresent = Convert.ToInt32(test.TestResults.EEPROMPresent),
                                                      TemperatureOffset = (double)test.TestResults.TemperatureOffset,
                                                      RfTxLevel14 = test.TestResults.RFTXLevel14,
                                                      ImaxTx14 = test.TestResults.ImaxTX14,
                                                      RfFreqCorrection = test.TestResults.RFFrequencyCorrection,
                                                      InternalTemperature = test.TestResults.InternalTemperature,
                                                      ExternalTemperature = test.TestResults.ExternalTemperature,
                                                      RfTxLevel22 = test.TestResults.RFTXLevel22,
                                                      ImaxTx22 = test.TestResults.ImaxTX22,
                                                      RFTxLevelLowPower = test.TestResults.RFTXLevelLowPower,
                                                      RfRssiCorrection = test.TestResults.RFRSSICorrection,
                                                      ImaxRx = test.TestResults.ImaxRX,
                                                      ImaxShutdown = test.TestResults.ImaxShutdown,
                                                      TestResult = test.TestResult,
                                                      FaultSerialNumber = test.FailedSerialNumber,
                                                      SFXSerialNumber = test.TestResults.SFXSerialNumber,
                                                      ImaxRun = test.TestResults.ImaxRun,
                                                      SfxTxRSSI  = test.TestResults.SfxTxRSSI,
                                                      SfxTxCurrent = test.TestResults.SfxTxCurrent,
                                                      SfxRxRSSI = test.TestResults.SfxRxRSSI,
                                                      SfxRxCurrent  = test.TestResults.SfxRxCurrent,
                                                      SFXFlashFirWare = test.TestResults.SFXFlashFirWare,
                                                      SFXFirmwareVersion = test.TestResults.SFXFirmwareVersion,
                                                      BleMacAddress = test.TestResults.BleMacAddress,
                                                      BleKey = test.TestResults.BleKey,
                                                      BleFirmWareBuild = test.TestResults.BleFirmWareBuild,
                                                      BleAdvertiseRSSI = test.TestResults.BleAdvertiseRSSI,
                                                      BleAdvertiseCurrent = test.TestResults.BleAdvertiseCurrent,
                                                      DeepSleepCurrent = test.TestResults.DeepSleepCurrent,
                                                      HibernationCurrent = test.TestResults.HibernationCurrent,
                                                      BLEEncryptionKey  = test.TestResults.BLEEncryptionKey
                                                     }                                               
                                              })
                                   .Take(25)
                                   .ToList();

                        _logger.LogInformation("Found {0} records to be synced", remotePayloads.Count);

                        foreach (var obj in remotePayloads)
                        {
                            if (SendToAPI(obj.RemotePayload, obj.Test.TestId))
                            {
                                obj.Test.SyncStatus = true;
                                dbContext.Update(obj.Test);
                                dbContext.SaveChanges();
                            }
                        }
                    }

                    _logger.LogInformation("Sync results job stopped");
                    return Task.CompletedTask;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Sync test results error");
                    return Task.FromException(ex);
                }
            }
            else
            {
                _logger.LogWarning("Internet connection not available");
                _logger.LogInformation("Sync results job stopped");
                return Task.CompletedTask;
            }
        }

        public bool SendToAPI(object testData, Guid testId)
        {
            string url = "https://api.amberiot.co.za/Registration"; 
            string username = "admin";
            string password = "oiru52y12usfajkggfbse9358gdsiy";

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(url);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{username}:{password}")));
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var json = JsonConvert.SerializeObject(testData, Formatting.Indented);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                //string BasePath = "/home/testjig/TestJig/Data/UploadedFiles/TestResults";
                //File.WriteAllText($"{BasePath}/{testId}.json", json);

                var response = client.PostAsync("", content).Result;
                _logger.LogDebug("API response status code: " + response.StatusCode.ToString());
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
