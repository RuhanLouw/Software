//using ASA110_Test_Jig.Orchestrator_s;
//using ASA110_Test_Jig.Tests.StandardTests;
//using CliWrap;
//using CliWrap.Buffered;
//using Core.Adapters;
//using Core.Classes;
//using Core.ConfigurationData;
//using Core.Constants;
//using Core.Exceptions;
//using Core.Helpers;
//using Core.Providers;
//using Core.Repositories;
//using EFDataAccessLibrary.Models;
//using Microsoft.Extensions.Options;
//using static System.Runtime.InteropServices.JavaScript.JSType;
//using Cli = CliWrap.Cli;

//// "DCS01SigfoxFirmwareVersion": true, //  [ "SFXFirmwareVersion" ],
////at+inf=1,6 Get serial Number & version

//namespace ASA110_Test_Jig.Tests.DCS01Tests
//{
//    public class DCS01SigfoxFirmwareVersion
//    {
//        private readonly TestJigRepository _repo;
//        private readonly JSONConfiguration _jsonConfiguration;
//        private readonly PhoenixSerialAdapter _phoenixAdapter;
//        private readonly ILogger<DCS01SigfoxFirmwareVersion> _logger;
//        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
//        private readonly STLinkHelper _stlinkHelper;
//        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
//        private readonly GPIOOrchestrator _gpioOrchestrator;

//        public DCS01SigfoxFirmwareVersion(IOptions<JSONConfiguration> jSONConfiguration,
//            TestJigRepository repo, STLinkHelper stlinkHelper,
//            ExternalRFSerialAdapter externalRFSerialAdapter,
//            ILogger<DCS01SigfoxFirmwareVersion> logger,
//            GPIOOrchestrator gpioOrchestrator)
//        {
//            _jsonConfiguration = jSONConfiguration.Value;
//            _repo = repo;
//            _stlinkHelper = stlinkHelper;
//            _externalRFSerialAdapter = externalRFSerialAdapter;
//            _logger = logger;
//            _gpioOrchestrator = gpioOrchestrator;

//        }


//        public async Task<TestResultDTO> dcs01SigfoxFirmwareVersion(TestResultDTO test, Guid testID)
//        {
//            //try
//            //{
//            bool isConnected = false;
//            _logger.LogInformation("*****************************************************************************");
//            _logger.LogInformation("*******************Read SigFox Device Firmware Version***********************");
//            _logger.LogInformation("*****************************************************************************");

//            //oxo var newtestResults = await _repo.GetTestResultByTestId(testID);
//            _logger.LogInformation($"*******Test ID Used       {testID}*************");



//            Thread.Sleep(1000);

//            _logger.LogInformation("Check if st-link is active");
//            _logger.LogInformation("1 -------------------------------------------------------------------------");
//            isConnected = await _stlinkHelper.IsConnectedAsync();
//            if (!isConnected)
//            {
//                _logger.LogInformation("CheckForSerialNumberExistence  *****DEVICE NOT CONNECTED*****************");
//            }
//            else
//            {
//                _logger.LogInformation("CheckForSerialNumberExistence********DEVICE CONNECTED");
//            }

//            if (await _stlinkHelper.IsConnectedAsync())
//            {
//                //Read and extract Version Number
//                //at+inf=1,6 Get serial Number & version
//                var result = _internalRFSerialAdapter.GetFirmwareVersion();
               
//                //_gpioOrchestrator.ToggleExternalRFReset();
//                //This must be an AT command - same as Battery Voltage
//                //var deviceInfo = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile);
//                _logger.LogInformation($"CheckFor Firmware Version ------- Read Firmware Version: {result}");

//                _logger.LogInformation($"-----------------------Device Firmware version     {result}");
//                test.Result = $"Device Firmware Ver :: {result}";
//                test.TestStatus = TestStatus.Passed;

              
//                isConnected = false;

//                isConnected = await _stlinkHelper.IsConnectedAsync();
//                if (!isConnected)
//                {
//                    _logger.LogInformation("CheckForSerialNumberExistence  *****DEVICE NOT CONNECTED*****************");
//                }
//                else
//                {
//                    _logger.LogInformation("CheckForSerialNumberExistence********DEVICE CONNECTED");
//                }

//                return test;
//            }
//            return test;
//        }



//        private async Task<bool> RewriteSerialNumber(string serialNo)
//        {
//            try
//            {
//                await _stlinkHelper.WriteFailedSerialNumber(serialNo);
//                return true;
//            }
//            catch
//            {
//                _logger.LogInformation("Unable to rewrite serial number");
//                return false;
//            }
//        }

//        private async Task writeFailedSerialNumberToDatabase(Guid testID, string failedSerialNumber)
//        {
//            var test = await _repo.GetTestById(testID);
//            test.FailedSerialNumber = failedSerialNumber;

//            await _repo.UpdateTest(test);
//        }

//        private async Task writeRealSerialNumberToDatabase(Guid testID, DeviceInformation deviceInfo)
//        {
//            var test = await _repo.GetTestById(testID);
//            test.SerialNumber = deviceInfo.SerialNumber;
//            test.Key = deviceInfo.Key;
//            test.Pac = deviceInfo.Pac;

//            await _repo.UpdateTest(test);
//        }
//    }
//}