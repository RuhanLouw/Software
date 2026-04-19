
using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;


namespace ASA110_Test_Jig.Tests.StandardTests



{
    public class EnableDisablePrintLabel
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<EnableDisablePrintLabel> _logger;

        public EnableDisablePrintLabel(IOptions<JSONConfiguration> jsonConfiguration,
            TestJigRepository testJigRepository, PhoenixSerialAdapter phoenixAdapter,
            ILogger<EnableDisablePrintLabel> logger)
        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
        }

        public async Task<TestResultDTO>eEnableDisablePrintLabel(TestResultDTO testResult, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            return (testResult);

        }
    }
}
