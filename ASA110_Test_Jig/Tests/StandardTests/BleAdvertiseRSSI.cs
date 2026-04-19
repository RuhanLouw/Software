using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class BleAdvertiseRSSI
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<BLEPackage> _logger;

        public BleAdvertiseRSSI(IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository, PhoenixSerialAdapter phoenixAdapter,
            ILogger<BLEPackage> logger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
        }

        public async Task<TestResultDTO> bleAdvertiseRSSI(TestResultDTO testResult, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@      BLE Advertize RSSI                         @@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            return (testResult);

        }
    }
}