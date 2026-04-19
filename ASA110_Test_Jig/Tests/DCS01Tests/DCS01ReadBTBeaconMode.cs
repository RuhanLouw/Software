using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Exceptions;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;
using static System.Runtime.InteropServices.JavaScript.JSType;
using CliWrap;
using CliWrap.Buffered;
using Cli = CliWrap.Cli;


//This test is combined in the DSC01ReadBTTestSuite
//Might split in the future

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01ReadBTBeaconMode
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<DCS01ReadBTBeaconMode> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public DCS01ReadBTBeaconMode(TestJigRepository repo, ILogger<DCS01ReadBTBeaconMode> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dcS01ReadBTBeaconMode(TestResultDTO test, Guid testID)
        {
            var newtestResults = await _repo.GetTestResultByTestId(testID);


            await _repo.UpdateTestResult(newtestResults);
            return test;
        }
    }
}
