using Core.dtos;
using Core.Helpers;
using Core.Mapping;
using EFDataAccessLibrary.DataAccess;
using Newtonsoft.Json;
using Quartz;
using Serilog;
using System.Net.Http.Headers;
using Core.Repositories;
using System.Runtime.Serialization;

namespace ASA110_Test_Jig.Jobs
{
    public class FetchNewSerialNumbersJob : IJob//class declaration that inherits from IJob
    {

        private readonly TestJigRepository _repo;
        private readonly ILogger<FetchNewSerialNumbersJob> _logger;
        public FetchNewSerialNumbersJob(TestJigRepository repo, ILogger<FetchNewSerialNumbersJob> logger)//constructor
        {
            _repo = repo;
            _logger = logger;
        }
        public async Task Execute(IJobExecutionContext context)
        {

            _logger.LogInformation("Fetch new serial numbers job started");

            var jsonConfiguration = JSONHelper.GetConfiguration("/home/testjig/TestJig/Data/Configuration/Configuration.json");

            try
            {
                var SerailNumberCount = await _repo.GetUnusedSerialNumbersCount();

                //We fetch 10 serial numbers at a time
                if (SerailNumberCount< 250)
                {
                    var RemotePayload = new
                    {
                        MessageId = "ASA110FetchNewSerialNumbers",
                        JigName = jsonConfiguration.JigConfiguration.JigName,
                        ProductCode = jsonConfiguration.JigConfiguration.ProductCode
                    };

                    _logger.LogDebug(RemotePayload.ToString());

                    string url = "https://api.amberiot.co.za/Registration";
                    string username = "admin";
                    string password = "oiru52y12usfajkggfbse9358gdsiy";//Do not touch or you will die!!!!!!!!!!!!!

                    using (var client = new HttpClient())
                    {
                        client.BaseAddress = new Uri(url);
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{username}:{password}")));
                        client.DefaultRequestHeaders.Accept.Clear();
                        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                        var json = JsonConvert.SerializeObject(RemotePayload, Formatting.Indented);
                        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                        var response = await client.PostAsync("", content);
                        _logger.LogDebug("API response status code: " + response.StatusCode.ToString());

                        if (response.IsSuccessStatusCode)
                        {
                            string jsonString = await response.Content.ReadAsStringAsync();

                            var responseContent = JsonConvert.DeserializeObject<FetchSerialNumberDTO[]>(jsonString);

                            if (responseContent == null)
                            {
                                _logger.LogWarning("Response could not be deserialized. Response: {Response}", jsonString);
                            }
                            else if (responseContent.Length == 0)
                            {
                                _logger.LogWarning("Remote serial number fetch returned no rows.");
                            }
                            else
                            {
                                _logger.LogInformation(
                                    "Fetched {Count} from the remote DB from {FirstSerial} to {LastSerial}",
                                    responseContent.Length,
                                    responseContent.First().SerialNo,
                                    responseContent.Last().SerialNo);

                                foreach (var SerializationInfo in responseContent)
                                {
                                    try
                                    {
                                        var mappedSerialNo = MapSerialNumberDTO.MapSerialnumberDTO(SerializationInfo);

                                        if (!string.IsNullOrEmpty(mappedSerialNo.SerialNo) && !string.IsNullOrEmpty(mappedSerialNo.Pac))// && !string.IsNullOrEmpty(mappedSerialNo.Key))
                                        {
                                            _logger.LogInformation($"Mapped serial: {mappedSerialNo.SerialNo} pac: {mappedSerialNo.Pac} key: {mappedSerialNo.Key}");
                                            await _repo.AddSerialNumber(mappedSerialNo);

                                        }
                                        else
                                        {
                                            _logger.LogWarning($"Missing fields found: \n\t SerialNo: {mappedSerialNo.SerialNo} \n\t Pac: {mappedSerialNo.Pac} \n\t Key: {mappedSerialNo.Key}");
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError(ex, "Unable to add serialization info {@SerializationInfo}", SerializationInfo);
                                    }
                                }
                            }
                        }
                        else
                        {
                            var errorResponse = await response.Content.ReadAsStringAsync();
                            _logger.LogWarning("Fetch serial numbers error. Status code: {StatusCode} Response: {Response}", response.StatusCode, errorResponse);
                        }

                    }
                }
                else
                {
                    _logger.LogInformation($"No more serial numbers needed ({SerailNumberCount} available)");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fetch new serial numbers exception");
                
            }
            _logger.LogInformation("Fetch new serial numbers job stopped");
            
        }
    }
}
