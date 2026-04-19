using ASA110_Test_Jig.Orchestrator_s;
using ASA110_Test_Jig.Tests.StandardTests;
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

//"DCS01EnableDisableFieldMode": true, //  "(take" "out",  "of" "prodution",   "mode",  "--disable-swd" "????)",
// parser.add_argument('-t6', '--test6', action='store_true', help="Run test set 6 - Boot into main slot")  don't run yet

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DSC01EnableDisableFieldMode
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<DSC01EnableDisableFieldMode> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public DSC01EnableDisableFieldMode(TestJigRepository repo, ILogger<DSC01EnableDisableFieldMode> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dcS01EnableDisableFieldMode(TestResultDTO test, Guid testID)
        {

            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@ Enable Field Mode @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            var newtestResults = await _repo.GetTestResultByTestId(testID);

            const string pythonCmd = "python3";

            /* ============================================================
             * 1. Field Mode
             * ============================================================*/
            _logger.LogInformation("Starting Beacon test...");

            var beaconResult = await Cli.Wrap(pythonCmd)
                .WithArguments("/home/testjig/TestJig/App/program.py t6")
                .WithValidation(CommandResultValidation.None)
                .ExecuteBufferedAsync();

            //Needs to add check for correct execution (dont know what to expect)

            await _repo.UpdateTestResult(newtestResults);
            return test;
        }
    }
}
