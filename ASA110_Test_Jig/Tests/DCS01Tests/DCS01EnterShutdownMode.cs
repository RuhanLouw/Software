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

//"DCS01EnableDisableEnterShutdownMode": true,

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01EnterShutdownMode
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<DCS01EnterShutdownMode> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public DCS01EnterShutdownMode(TestJigRepository repo, ILogger<DCS01EnterShutdownMode> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dcS01EnterShutdownMode(TestResultDTO test, Guid testID)
        {
            var newtestResults = await _repo.GetTestResultByTestId(testID);


            await _repo.UpdateTestResult(newtestResults);
            return test;
        }
    }
}
