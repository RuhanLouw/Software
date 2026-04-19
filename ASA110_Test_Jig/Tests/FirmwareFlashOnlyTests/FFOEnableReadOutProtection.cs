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

namespace ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests
{
    public class FFOEnableReadOutProtection
    {
        //Set to false to prevent serial number from being written to otp
        //private const bool SetProductionMode = true;
        private readonly ILogger<FFOEnableReadOutProtection> _logger;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly STLinkHelper _stlinkHelper;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public FFOEnableReadOutProtection(TestJigRepository repo, IOptions<JSONConfiguration> options, STLinkHelper stlinkHelper, ExternalRFSerialAdapter externalRFSerialAdapter, ILogger<FFOEnableReadOutProtection> logger, GPIOOrchestrator gpioOrchestrator)
        {
            _repo = repo;
            _jsonConfiguration = options.Value;
            _stlinkHelper = stlinkHelper;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> EnableReadOutProtection(TestResultDTO test, Guid testID)
        {
            var newTest = await _repo.GetTestById(testID);
            var newtestResults = await _repo.GetTestResultByTestId(testID);
            var testInfo = await _repo.GetTestById(testID);
            try
            {
                _gpioOrchestrator.ToggleExternalRFReset();
                if (UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter))
                {
                    //Serial number in flash matches the one in OTP. Enable read out protection
                    _externalRFSerialAdapter.SetProductionModeStatus();
                    _gpioOrchestrator.ToggleExternalRFPower();
                    UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter);
                    _externalRFSerialAdapter.EnableReadOutProtection();
                    _gpioOrchestrator.ToggleExternalRFPower();

                    test.Result = "The read out protection has been set";
                    test.TestStatus = TestStatus.Passed;
                    return test;
                }
                else
                {
                    //Unable to enter production mode
                    test.Result = "Unable to set production mode status, device not logged in";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }
            }
            catch (DeviceNotLoggedInException)
            {
                //Unable to enter production mode
                test.Result = "Unable send command, device not logged in";
                test.TestStatus = TestStatus.Failed;
                return test;
            }
        }
    }
}
