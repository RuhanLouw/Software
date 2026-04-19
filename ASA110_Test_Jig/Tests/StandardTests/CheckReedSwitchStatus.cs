using ASA110_Test_Jig.Orchestrator_s;
using Core.Classes;
using Core.Constants;
using Core.Repositories;
using System.Device.Gpio;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class CheckReedSwitchStatus
    {
        private readonly TestJigRepository _repo;
        private readonly ILogger<CheckReedSwitchStatus> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public CheckReedSwitchStatus(TestJigRepository repo, ILogger<CheckReedSwitchStatus> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> CheckReedSwitch(TestResultDTO test, Guid testID)
        {
            var newtestResults = await _repo.GetTestResultByTestId(testID);

            var reedswitch = _gpioOrchestrator.GetReedSwithValue();
            _logger.LogInformation($"Reed switch status: {reedswitch}");

            if (reedswitch == PinValue.High)
            {
                test.TestStatus = TestStatus.Passed;
                test.Result = "Reed switch present";
                newtestResults.ReedSwitchPresent = true;
            }
            else
            {
                test.TestStatus = TestStatus.Failed;
                test.Result = "Reed switch not present";
                newtestResults.ReedSwitchPresent = false;
            }

            await _repo.UpdateTestResult(newtestResults);
            return test;
        }

    }
}
