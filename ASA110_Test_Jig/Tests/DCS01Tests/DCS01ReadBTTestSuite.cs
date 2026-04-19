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

//"DCS01EnableDisableReadBTTestSuite": true, //   "(sudo" "./program.py",   "-t)": null,

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01ReadBTTestSuite
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<DCS01ReadBTTestSuite> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public DCS01ReadBTTestSuite(TestJigRepository repo, ILogger<DCS01ReadBTTestSuite> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dcS01ReadBTTestSuite(TestResultDTO test, Guid testID)
        {
            var newtestResults = await _repo.GetTestResultByTestId(testID);


            await _repo.UpdateTestResult(newtestResults);
            return test;
        }
    }
}
