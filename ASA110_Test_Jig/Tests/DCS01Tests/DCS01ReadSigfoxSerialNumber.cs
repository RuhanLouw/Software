
using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01ReadSigfoxSerialNumber
    {

        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
        private readonly ILogger<DCS01ReadSigfoxSerialNumber> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        public DCS01ReadSigfoxSerialNumber(IOptions<JSONConfiguration> jSONConfiguration,
            TestJigRepository repo, STLinkHelper stlinkHelper,
            ExternalRFSerialAdapter externalRFSerialAdapter,
            ILogger<DCS01ReadSigfoxSerialNumber> logger,
            GPIOOrchestrator gpioOrchestrator)
        {
            _jsonConfiguration = jSONConfiguration.Value;
            _repo = repo;
            _stlinkHelper = stlinkHelper;
            _externalRFSerialAdapter = externalRFSerialAdapter;
            _logger = logger;
            _gpioOrchestrator = gpioOrchestrator;
        }

        public async Task<TestResultDTO> dcs01ReadSigfoxSerialNumber(TestResultDTO test, Guid testID)
        {
            try
            {
                _logger.LogInformation("*****************************************************************************");
                _logger.LogInformation("*******************CheckForSerialNumberExistence**************************");
                _logger.LogInformation("*****************************************************************************");

                var newtestResults = await _repo.GetTestResultByTestId(testID);
                _logger.LogInformation($"*******Test ID Used       {testID}*************");

                bool isConnected = false;

                Thread.Sleep(1000);

                isConnected = await _stlinkHelper.IsConnectedAsync();
                if (!isConnected)
                {
                    _logger.LogInformation("CheckForSerialNumberExistence  *****DEVICE NOT CONNECTED*****************");
                }
                else
                {
                    _logger.LogInformation("CheckForSerialNumberExistence********DEVICE CONNECTED");
                }

                if (await _stlinkHelper.IsConnectedAsync())
                {
                    //Read and extract the serial number from OTP
                    // _gpioOrchestrator.ToggleExternalRFReset();
                    if (File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
                    {
                        File.Delete(_jsonConfiguration.FilePaths.StLinkOutputFile);
                    }
                    await _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.OTPSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile);

                    if (!File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
                    {
                        throw new FileNotFoundException(_jsonConfiguration.FilePaths.StLinkOutputFile);
                    }

                    //_gpioOrchestrator.ToggleExternalRFReset();
                    var deviceInfo = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile);
                    _logger.LogInformation($"CheckForSerialNumber ------- Read serial number: {deviceInfo.SerialNumber}");

                    // bool isConnected = false;

                    isConnected = await _stlinkHelper.IsConnectedAsync();
                    if (!isConnected)
                    {
                        _logger.LogInformation("CheckForSerialNumberExistence  *****DEVICE NOT CONNECTED*****************");
                    }
                    else
                    {
                        _logger.LogInformation("CheckForSerialNumberExistence********DEVICE CONNECTED");
                    }



                    if (deviceInfo.SerialNumber.Equals("FFFFFFFF") || deviceInfo.SerialNumber.Equals("00000000"))
                    {
                        _logger.LogInformation("CheckForSerialNumber ----------No serial in OTP checking flash");
                        #region Check flash for serial number
                        //No serial number in OTP check flash next

                        _gpioOrchestrator.ToggleExternalRFReset();
                        await _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.FlashSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile);
                        var deviceFlashInfo = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile);
                        test.SerialNumber = deviceFlashInfo.SerialNumber;
                        test.Pac = deviceFlashInfo.Pac;
                        test.Key = deviceFlashInfo.Key;

                        if (deviceFlashInfo.SerialNumber.Equals("FFFFFFFF") || deviceFlashInfo.SerialNumber.Equals("00000000") || deviceFlashInfo.SerialNumber.Equals(DefaultValues.DefaultSerialNumber))
                        {
                            _logger.LogInformation("CheckForSerialnuber ----------No serial found in flash------------------");

                            //No serial number found at all assign a temp serial
                            _gpioOrchestrator.ToggleExternalRFReset();
                            _stlinkHelper.GenerateTempSerialBinaryFile($"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}", _jsonConfiguration.FilePaths.TempSerialNumberFile);
                            if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                            {
                                test.SerialNumber = $"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}";
                                _logger.LogInformation("No serial number found in OTP or flash device has been serialized with temp serial");
                                test.Result = "Temp serial written to flash";
                                test.TestStatus = TestStatus.Passed;
                            }
                            else
                            {
                                //Reset internal power
                                //gpioOrchestator.TogglePinValue(ConstGPIOPins.InternalUSBPower, PinValue.Low);
                                _logger.LogInformation("-----CheckForSerialNumber--------Unable to write temp serial to flash");
                                test.Result = "Unknown error:No serial number found in flash or OTP. Cannot assign new temporary serial number";
                                test.TestStatus = TestStatus.Failed;
                            }
                        }
                        else if (test.SerialNumber.StartsWith($"DEADBEE"))
                        {
                            _logger.LogInformation("Temp serial number found in flash");
                            _stlinkHelper.GenerateTempSerialBinaryFile($"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}", _jsonConfiguration.FilePaths.TempSerialNumberFile);


                            if (await _stlinkHelper.EraseFlashAsync())
                            {
                                _gpioOrchestrator.ToggleExternalRFReset();
                                if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                                {
                                    _logger.LogInformation($"--Check for serial number -  using Jasson Serial Number {test.SerialNumber}");
                                    test.Result = $"Temp serial number found in flash and flash erased: {test.SerialNumber}";
                                    test.TestStatus = TestStatus.Passed;
                                }
                                else
                                {
                                    test.Result = $"Temp serial number found in flash and flash erased unable to rewrite temp serial number";
                                    test.TestStatus = TestStatus.Failed;
                                }
                            }
                            else
                            {
                                test.Result = $"Temp serial number found in flash and unknown error occurred while erasing device: {test.SerialNumber}";
                                test.TestStatus = TestStatus.Failed;
                            }
                        }
                        else if (test.SerialNumber.StartsWith($"F"))
                        {
                            //Failed serial number found in flash
                            _logger.LogInformation($"Failed serial number found in flash: {test.SerialNumber}");
                            _gpioOrchestrator.ToggleExternalRFReset();
                            if (await _stlinkHelper.EraseFlashAsync())
                            {
                                _logger.LogInformation("Flash erased");
                                _gpioOrchestrator.ToggleExternalRFReset();
                                if (await RewriteSerialNumber(test.SerialNumber))
                                {
                                    _logger.LogInformation("Failed serial number rewritten");
                                    test.Result = $"Failed serial number found in flash and flash erased: {test.SerialNumber}";
                                    test.TestStatus = TestStatus.Passed;
                                    // await _stlinkHelper.DisconnectStLinkAsync();
                                }
                                else
                                {
                                    _logger.LogInformation("Could not rewrite serial number");
                                    test.Result = $"Failed serial number found in flash and flash erased and unable to rewrite serial number: {test.SerialNumber}";
                                    test.TestStatus = TestStatus.Failed;
                                    //  await _stlinkHelper.DisconnectStLinkAsync();
                                }
                                //Write the failed serial number to the db
                                await writeFailedSerialNumberToDatabase(testID, test.SerialNumber);
                            }
                            else
                            {
                                _logger.LogInformation("Failed serial number found in flash and unknown error occurred while erasing device");

                                test.Result = "Failed serial number found in flash and unknown error occurred while erasing device";
                                test.TestStatus = TestStatus.Failed;
                                //Write the failed serial number to the db
                                await writeFailedSerialNumberToDatabase(testID, test.SerialNumber);
                                //  await _stlinkHelper.DisconnectStLinkAsync();
                            }
                        }
                        else
                        {
                            //Real serial number found in flash
                            await writeRealSerialNumberToDatabase(newtestResults.TestId, deviceFlashInfo);

                            if (await _stlinkHelper.EraseFlashAsync())
                            {
                                _logger.LogInformation($"Real serial number found in flash and device erased: {test.SerialNumber}");

                                //Rewrite the serial number to flash
                                var config = _stlinkHelper.GenerateConfigurationData(0, 0);
                                _stlinkHelper.GenerateSerializationFile(deviceFlashInfo.SerialNumber, deviceFlashInfo.Pac, deviceFlashInfo.Key, config, _jsonConfiguration.FilePaths.RewriteSerialNumberFile);

                                if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.RewriteSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
                                {
                                    _logger.LogInformation("Serial number found in flash and device erased serial number has been written back to flash");
                                    test.Result = $"Serial number found in flash: {test.SerialNumber}";
                                    test.TestStatus = TestStatus.Passed;
                                }
                            }
                            else
                            {
                                _logger.LogInformation("Unable to erase the serial number in flash");
                                test.Result = "Unable to erase device flash";
                                test.TestStatus = TestStatus.Failed;
                            }
                        }
                        #endregion
                    }
                    else
                    {
                        if (!await _stlinkHelper.IsConnectedAsync())
                        {
                            throw new Exception("Stlink is not connected");
                        }

                        _logger.LogInformation("Serial number found in OTP");
                        #region Serial number found in OTP
                        if (deviceInfo.SerialNumber.Equals($"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}"))
                        {
                            //Device has been serialized previously but has a temp serial number in its OTP
                            _logger.LogInformation("Temporary serial number found in OTP");
                            test.Result = "Temporary serial number found in OTP please contact Amber IoT";
                            test.TestStatus = TestStatus.Failed;
                        }
                        else if (deviceInfo.SerialNumber.StartsWith($"F{_jsonConfiguration.JigConfiguration.JigNumber}"))
                        {
                            //Device was serialized with a failed serial number
                            _logger.LogInformation("Failed serial number found in OTP");
                            test.Result = "Failed serial number found in OTP please contact Amber IoT";
                            test.TestStatus = TestStatus.Failed;
                        }
                        else
                        {
                            //Serial number found in OTP
                            test.SerialNumber = deviceInfo.SerialNumber;
                            test.Pac = deviceInfo.Pac;
                            test.Key = deviceInfo.Key;

                            await writeRealSerialNumberToDatabase(newtestResults.TestId, deviceInfo);

                            _gpioOrchestrator.ToggleExternalRFPower();

                            Thread.Sleep(2500);

                            //Attempt to login and enter production mode
                            for (int i = 0; i < 3; i++)
                            {
                                try
                                {

                                    if (UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter))
                                    {
                                        //writeSigfoxCountToDatabase(testID, externalrfAdapter.GetSigfoxCounter());

                                        if (_externalRFSerialAdapter.GetReadoutProtectionValue().Equals("0"))
                                        {
                                            _logger.LogInformation("Read out protection is disabled erasing flash");
                                            await _stlinkHelper.EraseFlashAsync();
                                            _gpioOrchestrator.ToggleExternalRFPower();
                                        }
                                        else
                                        {
                                            _logger.LogInformation("Disable read out protection");
                                            _externalRFSerialAdapter.DisableReadOutProtection();
                                            //Wait for the device to finish erasing its flash
                                            Thread.Sleep(1000);

                                            //Reset the unit under test and internal usb power to reset the stlink
                                            _gpioOrchestrator.ToggleExternalRFPower();
                                            _gpioOrchestrator.ToggleInternalUSBPower();
                                        }

                                        _logger.LogInformation("Read out protection disabled and device erased");
                                        test.Result = $"{deviceInfo.SerialNumber}";
                                        test.TestStatus = TestStatus.Passed;
                                        break;
                                    }
                                    else
                                    {
                                        _logger.LogInformation("Unable to enter production mode and disable read out protection");
                                        test.Result = $"Serial number found in OTP. Unable to enter production mode {deviceInfo.SerialNumber}";
                                        test.TestStatus = TestStatus.Failed;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    //No firmware is on the device so a timeout exception occurs
                                    _logger.LogInformation(ex.ToString());
                                    if (await _stlinkHelper.EraseFlashAsync())
                                    {
                                        _logger.LogInformation("Read out protection was not enabled and device has been erased");
                                        test.Result = $"{deviceInfo.SerialNumber} Read out protection was not enabled and flash erased";
                                        test.TestStatus = TestStatus.Passed;
                                    }
                                    else
                                    {
                                        _logger.LogInformation("Unable to disable read out protection");
                                        test.Result = "Unable to disable read out protection";
                                        test.TestStatus = TestStatus.Failed;
                                    }
                                }
                            }
                        }
                        #endregion
                    }
                }
                else
                {
                    _logger.LogInformation("Device not connected to st link");
                    test.Result = "St link cannot find the device";
                    test.TestStatus = TestStatus.Failed;
                }

                await _repo.UpdateTestResult(newtestResults);
                return test;
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex.ToString());
                test.Result = "Exception thrown";
                test.TestStatus = TestStatus.Failed;
                return test;
            }
        }

        private async Task<bool> RewriteSerialNumber(string serialNo)
        {
            try
            {
                await _stlinkHelper.WriteFailedSerialNumber(serialNo);
                return true;
            }
            catch
            {
                _logger.LogInformation("Unable to rewrite serial number");
                return false;
            }
        }

        private async Task writeFailedSerialNumberToDatabase(Guid testID, string failedSerialNumber)
        {
            var test = await _repo.GetTestById(testID);
            test.FailedSerialNumber = failedSerialNumber;

            await _repo.UpdateTest(test);
        }

        private async Task writeRealSerialNumberToDatabase(Guid testID, DeviceInformation deviceInfo)
        {
            var test = await _repo.GetTestById(testID);
            test.SerialNumber = deviceInfo.SerialNumber;
            test.Key = deviceInfo.Key;
            test.Pac = deviceInfo.Pac;

            await _repo.UpdateTest(test);
        }
    }
}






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

//// "DCS01EnableDisableReadSigfoxSerialNumber": true, //  [ "SFXSerialNumber" ],

//namespace ASA110_Test_Jig.Tests.DCS01Tests
//{
//    public class DCS01ReadSigfoxSerialNumber
//    {
//        private readonly TestJigRepository _repo;
//        private readonly JSONConfiguration _jsonConfiguration;
//        private readonly PhoenixSerialAdapter _phoenixAdapter;
//        private readonly ILogger<DCS01ReadSigfoxSerialNumber> _logger;
//        private readonly InternalRFSerialAdapter _internalRFSerialAdapter;
//        private readonly STLinkHelper _stlinkHelper;
//        private readonly ExternalRFSerialAdapter _externalRFSerialAdapter;
//        private readonly GPIOOrchestrator _gpioOrchestrator;

//        public DCS01ReadSigfoxSerialNumber(IOptions<JSONConfiguration> jSONConfiguration,
//            TestJigRepository repo, STLinkHelper stlinkHelper,
//            ExternalRFSerialAdapter externalRFSerialAdapter,
//            ILogger<DCS01ReadSigfoxSerialNumber> logger,
//            GPIOOrchestrator gpioOrchestrator)
//        {
//            _jsonConfiguration = jSONConfiguration.Value;
//            _repo = repo;
//            _stlinkHelper = stlinkHelper;
//            _externalRFSerialAdapter = externalRFSerialAdapter;
//            _logger = logger;
//            _gpioOrchestrator = gpioOrchestrator;

//            //_repo = testJigRepository;
//            // _phoenixAdapter = phoenixAdapter;
//            //_logger = logger;
//            //_internalRFSerialAdapter = new InternalRFSerialAdapter(_repo, internalRFLogger, jsonConfiguration);
//            //_jsonConfiguration = jSONConfiguration.Value;
//            //_repo = repo;
//            //_stlinkHelper = stlinkHelper;
//            //_externalRFSerialAdapter = externalRFSerialAdapter;
//            //_logger = logger;
//            //_gpioOrchestrator = gpioOrchestrator;
//        }

//        //For now to test if the Serial can be extracted, all DBase calls are removed due to EF
//        //All lines marked as oxo must be revised

//        public async Task<TestResultDTO> dcs01ReadSigfoxSerialNumber(TestResultDTO test, Guid testID)
//        {
//            //try
//            //{
//            bool isConnected = false;
//            _logger.LogInformation("*****************************************************************************");
//                _logger.LogInformation("*******************Read SigFox Serial Number*********************************");
//                _logger.LogInformation("*****************************************************************************");

//                var newtestResults = await _repo.GetTestResultByTestId(testID);
//                _logger.LogInformation($"*******Test ID Used       {testID}*************");

//                Thread.Sleep(1000);

//                _logger.LogInformation("Check if st-link is active");
//                _logger.LogInformation("1 -------------------------------------------------------------------------");
//                isConnected = await _stlinkHelper.IsConnectedAsync();
//                if (!isConnected)
//                {
//                    _logger.LogInformation("CheckForSerialNumberExistence  *****DEVICE NOT CONNECTED*****************");
//                }
//                else
//                {
//                    _logger.LogInformation("CheckForSerialNumberExistence********DEVICE CONNECTED");
//                }

//                if (await _stlinkHelper.IsConnectedAsync())
//                {
//                    //Read and extract the serial number from OTP
//                    // _gpioOrchestrator.ToggleExternalRFReset();

//                    _logger.LogInformation("2 -----check files stlinkoutputfile--------------------------");
//                    if (File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
//                    {
//                        File.Delete(_jsonConfiguration.FilePaths.StLinkOutputFile);
//                    }
//                    await _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.OTPSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile);

//                    if (!File.Exists(_jsonConfiguration.FilePaths.StLinkOutputFile))
//                    {
//                        throw new FileNotFoundException(_jsonConfiguration.FilePaths.StLinkOutputFile);
//                    }

//                    //_gpioOrchestrator.ToggleExternalRFReset();

//                    var deviceInfo = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile);
//                    _logger.LogInformation($"CheckForSerialNumber ------- Read serial number: {deviceInfo.SerialNumber}");

//                    //039ACB93
//                    //039ACB8A

//                    _logger.LogInformation($"-----------------------Serial Number In OTP     {deviceInfo.SerialNumber}");
//                    test.Result = $"Serial Number In OTP: {deviceInfo.SerialNumber}";
//                    test.TestStatus = TestStatus.Passed;

//                //Serial number found in OTP
//                                test.SerialNumber = deviceInfo.SerialNumber;
//                                test.Pac = deviceInfo.Pac;
//                                test.Key = deviceInfo.Key;

//                //**************************************************REST NOT NEEDED ANY MORE - But Will KEEP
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


//                //        _logger.LogInformation("3 ----if (deviceInfo.SerialNumber.Equals(\"FFFFFFFF\") || deviceInfo.SerialNumber.Equals(\"00000000\"))--");
//                //        if (deviceInfo.SerialNumber.Equals("FFFFFFFF") || deviceInfo.SerialNumber.Equals("00000000"))
//                //        {
//                //            _logger.LogInformation(" 4 ------------ CheckForSerialNumber ----------No serial in OTP checking flash");
//                //            #region Check flash for serial number
//                //            //No serial number in OTP check flash next

//                //            _gpioOrchestrator.ToggleExternalRFReset();
//                //            await _stlinkHelper.GetInfoAsync(_jsonConfiguration.FlashLocations.FlashSerialNumberAddress, _jsonConfiguration.FilePaths.StLinkOutputFile);
//                //            var deviceFlashInfo = _stlinkHelper.GetInfoFromFile(_jsonConfiguration.FilePaths.StLinkOutputFile);
//                //            test.SerialNumber = deviceFlashInfo.SerialNumber;
//                //            test.Pac = deviceFlashInfo.Pac;
//                //            test.Key = deviceFlashInfo.Key;

//                //            if (deviceFlashInfo.SerialNumber.Equals("FFFFFFFF") || deviceFlashInfo.SerialNumber.Equals("00000000") || deviceFlashInfo.SerialNumber.Equals(DefaultValues.DefaultSerialNumber))
//                //            {
//                //                _logger.LogInformation("CheckForSerialnuber ----------No serial found in flash------------------");

//                //                //No serial number found at all assign a temp serial
//                //                _gpioOrchestrator.ToggleExternalRFReset();
//                //                _stlinkHelper.GenerateTempSerialBinaryFile($"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}", _jsonConfiguration.FilePaths.TempSerialNumberFile);
//                //                if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
//                //                {
//                //                    test.SerialNumber = $"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}";
//                //                    _logger.LogInformation("No serial number found in OTP or flash device has been serialized with temp serial");
//                //                    test.Result = "Temp serial written to flash";
//                //                    test.TestStatus = TestStatus.Passed;
//                //                }
//                //                else
//                //                {
//                //                    //Reset internal power
//                //                    //gpioOrchestator.TogglePinValue(ConstGPIOPins.InternalUSBPower, PinValue.Low);
//                //                    _logger.LogInformation("-----CheckForSerialNumber--------Unable to write temp serial to flash");
//                //                    test.Result = "Unknown error:No serial number found in flash or OTP. Cannot assign new temporary serial number";
//                //                    test.TestStatus = TestStatus.Failed;
//                //                }
//                //            }
//                //            else if (test.SerialNumber.StartsWith($"DEADBEE"))
//                //            {
//                //                _logger.LogInformation("Temp serial number found in flash");
//                //                _stlinkHelper.GenerateTempSerialBinaryFile($"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}", _jsonConfiguration.FilePaths.TempSerialNumberFile);


//                //                if (await _stlinkHelper.EraseFlashAsync())
//                //                {
//                //                    _gpioOrchestrator.ToggleExternalRFReset();
//                //                    if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.TempSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
//                //                    {
//                //                        _logger.LogInformation($"--Check for serial number -  using Jasson Serial Number {test.SerialNumber}");
//                //                        test.Result = $"Temp serial number found in flash and flash erased: {test.SerialNumber}";
//                //                        test.TestStatus = TestStatus.Passed;
//                //                    }
//                //                    else
//                //                    {
//                //                        test.Result = $"Temp serial number found in flash and flash erased unable to rewrite temp serial number";
//                //                        test.TestStatus = TestStatus.Failed;
//                //                    }
//                //                }
//                //                else
//                //                {
//                //                    test.Result = $"Temp serial number found in flash and unknown error occurred while erasing device: {test.SerialNumber}";
//                //                    test.TestStatus = TestStatus.Failed;
//                //                }
//                //            }
//                //            else if (test.SerialNumber.StartsWith($"F"))
//                //            {
//                //                //Failed serial number found in flash
//                //                _logger.LogInformation($"Failed serial number found in flash: {test.SerialNumber}");
//                //                _gpioOrchestrator.ToggleExternalRFReset();
//                //                if (await _stlinkHelper.EraseFlashAsync())
//                //                {
//                //                    _logger.LogInformation("Flash erased");
//                //                    _gpioOrchestrator.ToggleExternalRFReset();
//                //                    if (await RewriteSerialNumber(test.SerialNumber))
//                //                    {
//                //                        _logger.LogInformation("Failed serial number rewritten");
//                //                        test.Result = $"Failed serial number found in flash and flash erased: {test.SerialNumber}";
//                //                        test.TestStatus = TestStatus.Passed;
//                //                        // await _stlinkHelper.DisconnectStLinkAsync();
//                //                    }
//                //                    else
//                //                    {
//                //                        _logger.LogInformation("Could not rewrite serial number");
//                //                        test.Result = $"Failed serial number found in flash and flash erased and unable to rewrite serial number: {test.SerialNumber}";
//                //                        test.TestStatus = TestStatus.Failed;
//                //                        //  await _stlinkHelper.DisconnectStLinkAsync();
//                //                    }
//                //                    //Write the failed serial number to the db
//                //                    await writeFailedSerialNumberToDatabase(testID, test.SerialNumber);
//                //                }
//                //                else
//                //                {
//                //                    _logger.LogInformation("Failed serial number found in flash and unknown error occurred while erasing device");

//                //                    test.Result = "Failed serial number found in flash and unknown error occurred while erasing device";
//                //                    test.TestStatus = TestStatus.Failed;
//                //                    //Write the failed serial number to the db
//                //                    await writeFailedSerialNumberToDatabase(testID, test.SerialNumber);
//                //                    //  await _stlinkHelper.DisconnectStLinkAsync();
//                //                }
//                //            }
//                //            else
//                //            {
//                //                //Real serial number found in flash
//                //               //oxo await writeRealSerialNumberToDatabase(newtestResults.TestId, deviceFlashInfo);

//                //                if (await _stlinkHelper.EraseFlashAsync())
//                //                {
//                //                    _logger.LogInformation($"Real serial number found in flash and device erased: {test.SerialNumber}");

//                //                    //Rewrite the serial number to flash
//                //                    var config = _stlinkHelper.GenerateConfigurationData(0, 0);
//                //                    _stlinkHelper.GenerateSerializationFile(deviceFlashInfo.SerialNumber, deviceFlashInfo.Pac, deviceFlashInfo.Key, config, _jsonConfiguration.FilePaths.RewriteSerialNumberFile);

//                //                    if (await _stlinkHelper.WriteFileToFlashAsync(_jsonConfiguration.FilePaths.RewriteSerialNumberFile, _jsonConfiguration.FlashLocations.FlashSerialNumberAddress))
//                //                    {
//                //                        _logger.LogInformation("Serial number found in flash and device erased serial number has been written back to flash");
//                //                        test.Result = $"Serial number found in flash: {test.SerialNumber}";
//                //                        test.TestStatus = TestStatus.Passed;
//                //                    }
//                //                }
//                //                else
//                //                {
//                //                    _logger.LogInformation("Unable to erase the serial number in flash");
//                //                    test.Result = "Unable to erase device flash";
//                //                    test.TestStatus = TestStatus.Failed;
//                //                }
//                //            }
//                //            #endregion
//                //        }
//                //        else
//                //        {
//                //            if (!await _stlinkHelper.IsConnectedAsync())
//                //            {
//                //                throw new Exception("Stlink is not connected");
//                //            }

//                //            _logger.LogInformation("Serial number found in OTP");
//                //            #region Serial number found in OTP
//                //            if (deviceInfo.SerialNumber.Equals($"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}"))
//                //            {
//                //                //Device has been serialized previously but has a temp serial number in its OTP
//                //                _logger.LogInformation("Temporary serial number found in OTP");
//                //                test.Result = "Temporary serial number found in OTP please contact Amber IoT";
//                //                test.TestStatus = TestStatus.Failed;
//                //            }
//                //            else if (deviceInfo.SerialNumber.StartsWith($"F{_jsonConfiguration.JigConfiguration.JigNumber}"))
//                //            {
//                //                //Device was serialized with a failed serial number
//                //                _logger.LogInformation("Failed serial number found in OTP");
//                //                test.Result = "Failed serial number found in OTP please contact Amber IoT";
//                //                test.TestStatus = TestStatus.Failed;
//                //            }
//                //            else
//                //            {
//                //                //Serial number found in OTP
//                //                test.SerialNumber = deviceInfo.SerialNumber;
//                //                test.Pac = deviceInfo.Pac;
//                //                test.Key = deviceInfo.Key;

//                //               //oxo await writeRealSerialNumberToDatabase(newtestResults.TestId, deviceInfo);

//                //                _gpioOrchestrator.ToggleExternalRFPower();

//                //                Thread.Sleep(2500);

//                //                //Attempt to login and enter production mode
//                //                for (int i = 0; i < 3; i++)
//                //                {
//                //                    try
//                //                    {

//                //                        if (UUTLoginHelper.LoginAndEnterProductionMode(PasswordProvider.GeneratePassword(test.SerialNumber), _externalRFSerialAdapter))
//                //                        {
//                //                            //writeSigfoxCountToDatabase(testID, externalrfAdapter.GetSigfoxCounter());

//                //                            if (_externalRFSerialAdapter.GetReadoutProtectionValue().Equals("0"))
//                //                            {
//                //                                _logger.LogInformation("Read out protection is disabled erasing flash");
//                //                                await _stlinkHelper.EraseFlashAsync();
//                //                                _gpioOrchestrator.ToggleExternalRFPower();
//                //                            }
//                //                            else
//                //                            {
//                //                                _logger.LogInformation("Disable read out protection");
//                //                                _externalRFSerialAdapter.DisableReadOutProtection();
//                //                                //Wait for the device to finish erasing its flash
//                //                                Thread.Sleep(1000);

//                //                                //Reset the unit under test and internal usb power to reset the stlink
//                //                                _gpioOrchestrator.ToggleExternalRFPower();
//                //                                _gpioOrchestrator.ToggleInternalUSBPower();
//                //                            }

//                //                            _logger.LogInformation("Read out protection disabled and device erased");
//                //                            test.Result = $"{deviceInfo.SerialNumber}";
//                //                            test.TestStatus = TestStatus.Passed;
//                //                            break;
//                //                        }
//                //                        else
//                //                        {
//                //                            _logger.LogInformation("Unable to enter production mode and disable read out protection");
//                //                            test.Result = $"Serial number found in OTP. Unable to enter production mode {deviceInfo.SerialNumber}";
//                //                            test.TestStatus = TestStatus.Failed;
//                //                        }
//                //                    }
//                //                    catch (Exception ex)
//                //                    {
//                //                        //No firmware is on the device so a timeout exception occurs
//                //                        _logger.LogInformation(ex.ToString());
//                //                        if (await _stlinkHelper.EraseFlashAsync())
//                //                        {
//                //                            _logger.LogInformation("Read out protection was not enabled and device has been erased");
//                //                            test.Result = $"{deviceInfo.SerialNumber} Read out protection was not enabled and flash erased";
//                //                            test.TestStatus = TestStatus.Passed;
//                //                        }
//                //                        else
//                //                        {
//                //                            _logger.LogInformation("Unable to disable read out protection");
//                //                            test.Result = "Unable to disable read out protection";
//                //                            test.TestStatus = TestStatus.Failed;
//                //                        }
//                //                    }
//                //                }
//                //            }
//                //            #endregion
//                //        }
//                //    }
//                //    else
//                //    {
//                //        _logger.LogInformation("Device not connected to st link");
//                //        test.Result = "St link cannot find the device";
//                //        test.TestStatus = TestStatus.Failed;
//                //    }

//                // //oco   await _repo.UpdateTestResult(newtestResults);
//                //    return test;
//                //}
//                //catch (Exception ex)
//                //{
//                //    _logger.LogInformation(ex.ToString());
//                //    test.Result = "Exception thrown";
//                //    test.TestStatus = TestStatus.Failed;
//                return test;
//                }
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