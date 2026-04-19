using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.Constants;
using Core.Repositories;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class EEPROMAccessAndStorageTest
    {
        private readonly ILogger<EEPROMAccessAndStorageTest> _logger;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly TestJigRepository _repo;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public EEPROMAccessAndStorageTest(ExternalRFSerialAdapter externalRFSerialAdapter, ILogger<EEPROMAccessAndStorageTest> logger, TestJigRepository repo, GPIOOrchestrator gpioOrchestrator)
        {
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _repo = repo;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> TestEEPROM(TestResultDTO test, Guid testID)
        {

            var newtestResults = await _repo.GetTestResultByTestId(testID);

            //Any serial port operation that returns an invalid response throws an exception
            try
            {
                _externalRFSerialAdapter.WriteDataToEEPROM("CCCC", "DD");
            }
            catch
            {
                newtestResults.EEPROMPresent = false;
                test.Result = "Unable to write to EEPROM";
                test.TestStatus = TestStatus.Failed;
            }

            try
            {
                var data = _externalRFSerialAdapter.ReadDataFromEEPROM("CCCC");
                if (data != "221")
                {
                    newtestResults.EEPROMPresent = false;
                    test.Result = "Value read back from EEPROM is incorrect";
                    test.TestStatus = TestStatus.Failed;
                }
                else
                {
                    newtestResults.EEPROMPresent = true;
                    test.Result = "Written and read back value from EEPROM";
                    test.TestStatus = TestStatus.Passed;
                }
            }
            catch (Exception e)
            {
                _logger.LogError(e.ToString());
                newtestResults.EEPROMPresent = false;
                test.Result = "Unable to read from EEPROM";
                test.TestStatus = TestStatus.Failed;
            }

            await _repo.UpdateTestResult(newtestResults);

            return test;
        }
    }
}
