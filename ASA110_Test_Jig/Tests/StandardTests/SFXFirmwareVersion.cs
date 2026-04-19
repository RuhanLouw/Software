
using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using ASA110_Test_Jig.Orchestrator_s;
using ASA110_Test_Jig.Tests.StandardTests;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;


// "DCS01EnableDisableReadBTFirmwareVersion": true, //   [ "BleFirmWareBuild", "sudo", "./program.py", "--read-build" ],



namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class SFXFirmwareVersion 
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly PhoenixSerialAdapter _phoenixAdapter;
        private readonly ILogger<SFXFirmwareVersion> _logger;
        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;

        public SFXFirmwareVersion(IOptions<JSONConfiguration> jsonConfiguration,
           TestJigRepository testJigRepository, ILogger<SFXFirmwareVersion> logger,
           ILogger<InternalRFSerialAdapter> internalRFLogger, PhoenixSerialAdapter phoenixAdapter)

        {
            _jsonConfiguration = jsonConfiguration.Value;
            _repo = testJigRepository;
            _phoenixAdapter = phoenixAdapter;
            _logger = logger;
            _internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
        }
        public async Task<TestResultDTO> sFXFirmwareVersion(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("--------------------------------------------------------------------------------------------");
            _logger.LogInformation("-------- DCS01: Read Sigfox Firmware Version --------");
            _logger.LogInformation("--------------------------------------------------------------------------------------------");

            try
            {
                // Get existing test result from DB
                var databaseTestResult = await _repo.GetTestResultByTestId(testID);
                if (databaseTestResult == null)
                {
                    _logger.LogWarning($"No test result found in database for Test ID {testID}");
                    test.TestStatus = TestStatus.Failed;
                    test.Result = "Test result not found in database";
                    return test;
                }

                _logger.LogInformation("Checking if internal board is active...");
                if (_internalRFSerialAdapter == null)
                {
                    _logger.LogWarning("Internal RF Serial Adapter is not initialized.");
                    test.TestStatus = TestStatus.Failed;
                    test.Result = "Board Communication Error";
                    await SaveFaliedTest(testID, test.Result);
                    return test;
                }

                _logger.LogInformation("Internal board detected and active. Reading Firmware Version...");
                string? firmwareVersion = _internalRFSerialAdapter.GetFirmwareVersion();

                if (string.IsNullOrWhiteSpace(firmwareVersion))
                {
                    _logger.LogWarning("Firmware Version not found or empty.");
                    test.TestStatus = TestStatus.Failed;
                    test.Result = "Firmware Version Not Found";
                    await SaveFaliedTest(testID, test.Result);
                }
                else
                {
                    _logger.LogInformation($"Firmware Version read: {firmwareVersion}");

                    // Save firmware version to database as string
                    databaseTestResult.SFXFirmwareVersion = firmwareVersion;

                    test.TestStatus = TestStatus.Passed;
                    test.Result = $"Firmware Version: {firmwareVersion}";

                    _logger.LogInformation($"Test PASSED for Test ID {testID}");
                }

                // Update DB with new test result
                await _repo.UpdateTestResult(databaseTestResult);

                _logger.LogInformation("────────────────────────────────────────────────────────────");
                _logger.LogInformation($"▶ DCS01 Firmware Version recorded for Test ID: {testID}");
                _logger.LogInformation("────────────────────────────────────────────────────────────");

                return test;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while reading Sigfox firmware version for Test ID {testID}");
                test.TestStatus = TestStatus.Failed;
                test.Result = "Error reading firmware version";
                await SaveFaliedTest(testID, test.Result);
                return test;
            }
        }
        //DCS01ReadSigfoxFirmwareVersion
        //public async Task<TestResultDTO> dcs01ReadBTFirmwareVersion(TestResultDTO test, Guid testID)
        //{

        //    _logger.LogInformation("--------------------------------------------------------------------------------------------");
        //    _logger.LogInformation("---------------------------------------dcs01 Read Firmware Version--------------");
        //    _logger.LogInformation("--------------------------------------------------------------------------------------------");

        //    var databaseTestResult = await _repo.GetTestResultByTestId(testID);
        //                    _logger.LogInformation("Checking if internal board is active...");

        //        if (_internalRFSerialAdapter == null)
        //        {
        //            _logger.LogWarning("Internal RF Serial Adapter is not initialized before measuring Shut down current.");

        //            test.TestStatus = TestStatus.Failed;
        //            test.Result = "Board Communication Error";

        //            await SaveFaliedTest(testID, "Board Communication Error");
        //            return test;
        //        }

        //        _logger.LogInformation("Internal board detected and active. Read Firmware Version...");

        //        var newTestResult = await _repo.GetTestResultByTestId(testID);


        //        newTestResult.DCS01EnableDisableReadSigfoxFirmwareVersion = _internalRFSerialAdapter.GetFirmwareVersion();

        //        _logger.LogInformation("Firmware Version : ", newTestResult);

        //        if (newTestResult.DCS01EnableDisableReadBTFirmwareVersion is null)
        //        {
        //            _logger.LogWarning($"Firmware Version Not found");
        //            test.TestStatus = TestStatus.Failed;
        //            test.Result = $"Firmware Version Not found";
        //            await SaveFaliedTest(testID, "Firmware Version Not found");
        //        }

        //        else
        //        {
        //            _logger.LogInformation("Firmware version : ", newTestResult.DCS01EnableDisableReadSigfoxFirmwareVersion);
        //            test.TestStatus = TestStatus.Passed;
        //            test.Result = ($" Firmware Version : {newTestResult.DCS01EnableDisableReadSigfoxFirmwareVersion}");
        //            await SaveFaliedTest(testID, "Firmware Version");
        //        }



        //        _logger.LogInformation("────────────────────────────────────────────────────────────");
        //        _logger.LogInformation($"▶ DCS01 Dirmware Version for : {testID}");
        //        _logger.LogInformation("────────────────────────────────────────────────────────────");

        //        await _repo.UpdateTestResult(databaseTestResult);
        //        return test;

        //    }


        private async Task SaveFaliedTest(Guid testId, string failReason)
        {
            var test = await _repo.GetTestById(testId);

            test.TestResult = failReason;
            test.PassedTests = false;

            await _repo.UpdateTest(test);
        }
    }
}