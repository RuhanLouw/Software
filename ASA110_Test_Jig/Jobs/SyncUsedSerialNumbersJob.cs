using Core.Helpers;
using Core.Repositories;
using EFDataAccessLibrary.DataAccess;
using Newtonsoft.Json;
using Quartz;
using Serilog;
using System.Net.Http.Headers;

namespace ASA110_Test_Jig.Jobs
{
    public class SyncUsedSerialNumbersJob : IJob
    {
        private readonly ILogger<SyncUsedSerialNumbersJob> _logger;

        private readonly TestJigRepository _repo;

        public SyncUsedSerialNumbersJob(ILogger<SyncUsedSerialNumbersJob> logger, TestJigRepository repo)
        {
            _logger = logger;
            _repo = repo;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            _logger.LogInformation($"Sync used serial numbers job started");
            if (InternetConnectionHelper.CheckInternetConnection())
            {
                var serialNumberToBeSynced = await _repo.GetAssignedSerialNumbersToBeSync();
                if (serialNumberToBeSynced.Count == 0)
                {
                    _logger.LogDebug("No newly used serial numbers available");
                    return;
                }

                foreach (var item in serialNumberToBeSynced)
                {
                    if (SendToAPI(item))
                    {
                        //Get serial number record(row) from db where SerialNumber column == Provided SerialNumber
                        var serialNumber = await _repo.GetSerialNumber(item.SerialNumber);
                        serialNumber.SyncStatus = true;

                        await _repo.UpdateSerialNumber(serialNumber);
                    }
                }
            }
            else
            {
                _logger.LogDebug("Internet connection not available");
            }

            _logger.LogInformation("Sync used serial numbers job stopped");
            return;
        }

        public bool SendToAPI(object testData)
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
