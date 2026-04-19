using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
   
    
    
    public class BleAdvertiseCurrent
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<BLEPackage> _logger;

        public BleAdvertiseCurrent(IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository, PhoenixSerialAdapter phoenixAdapter,
            ILogger<BLEPackage> logger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
        }

        public async Task<TestResultDTO> bleAdvertiseCurrent(TestResultDTO testResult, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            return (testResult);

        }
    }
}