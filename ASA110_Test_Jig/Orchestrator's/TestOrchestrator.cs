//using ASA110_Test_Jig.Printing;
//using ASA110_Test_Jig.Tests.DCS01Tests;
using ASA110_Test_Jig.Tests.DCS01Tests;
using ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests;
using ASA110_Test_Jig.Tests.StandardTests;
using Core.Classes;
using Core.ConfigurationData;
//using Core.ConfigurationData.TestConfiguration.TestThresholds;
using Core.Constants;
using Core.Exceptions;
using Core.Helpers;
using Core.Repositories;
//using EFDataAccessLibrary.Data;
using EFDataAccessLibrary.Models;

//using EFDataAccessLibrary.Models;
using Microsoft.Extensions.Options;

namespace ASA110_Test_Jig.Orchestrator_s
{
    public class TestOrchestrator
    {
        private readonly TestJigRepository _repo;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly STLinkHelper _stlinkHelper;
        private readonly ILogger<TestOrchestrator> _logger;
        private readonly GPIOOrchestrator _gpioOrchestrator;

        //Standard Tests
        private readonly CheckInternalTemperature checkInternalTemperature;
        private readonly MeasureBatteryInputVoltage measureBatteryInputVoltage;
        private readonly MeasureProtectedInputVoltage measureProtectedInputVoltage;
        private readonly MeasureRegulatedVoltage regulatedVoltage;
        private readonly CheckForSerialNumberExistence checkForSerialNumberExistence;
        private readonly EnableDisableMeasureUnprogrammedCurrentConsumption enableDisableMeasureUnprogrammedCurrentConsumption;
        private readonly CheckReedSwitchStatus checkReedSwitchStatus;
        private readonly FlashFirmwareToDevice flashFirmwareToDevice;
        private readonly ConfigureTemperatureOffset configureTemperatureOffset;
        private readonly EEPROMAccessAndStorageTest eEPROMAccessAndStorageTest;
        private readonly RFCenterFrequencyTuning rFCenterFrequencyTuning;
        private readonly RFReceiverAndRSSICalibration rFReceiverAndRSSICalibration;
        private readonly RFTransmissionPower rFTransmissionPower;
        private readonly EnterShutdownMode enterShutdownMode;
        private readonly MeasureShutdownCurrentConsumption measurementShutdownCurrentConsumption;
        private readonly AssignSerialNumber assignSerialNumber;
        // private readonly PrintLabelWithSerialNumber printLabelWithSerialNumber;
        private readonly MeasureRegulatedVoltage measureRegulatedVoltage;
        private readonly SFXSerialNumber sFXSerialNumber;
        private readonly SfxTxRSSI sfxTxRSSI;
        private readonly SfxRxRSSI sfxRxRSSI;
        private readonly SfxTxCurrent sfxTxCurrent;
        //private readonly SfxRxRSSI sfxRxCurrent;
        private readonly SFXFirmwareVersion sFXFirmwareVersion;

        //Use BLEPackage and call the following tests
        // Flash, Mac, Key
        private readonly BLEPackage bLEPackage;
        private readonly BLEFlashFirmware bLEFlashFirmware;
        // private readonly ReadBLEMACandKeyAddress readBLEMACandKeyAddress;
        private readonly BlEMacAddress bleMacAddress;
        private readonly ReadBLEKey readBLEKey;
        private readonly BleFirmWareBuild bleFirmWareBuild;
        private readonly DeepSleepCurrent deepSleepCurrent;
        private readonly BLEHibernationCurrent blehibernationCurrent;
        private readonly SFXFlashFirWare sFXFlashFirWare;
        private readonly ImaxRun imaxRun;
        private readonly VoltageMCU voltageMCU;
        private readonly BleFieldMode bleFieldMode;
        private readonly BLEAssignHubbleKey bleAssignHubbleKey;
        //----------------------------------------------

        private readonly BleAdvertiseRSSI bleAdvertiseRSSI;
        private readonly BleAdvertiseCurrent bleAdvertiseCurrent;
        private readonly EnableDisablePrintLabel enableDisablePrintLabel;
        private readonly PrintMacLabel printMacLabel;
        private readonly DCS01PrintMacIcasa printLabel;

        //FFO Tests
        private readonly FFOCheckInternalTemperature ffoCheckInternalTemperature;
        private readonly FFODisableReadOutProtection ffoDisableReadOutProtection;
        private readonly FFOFlashFirmwareToDevice fFoFlashFirmwareToDevice;
        private readonly FFOConfigureTemperatureOffset ffoConfigureTemperatureOffset;
        private readonly FFOEnableReadOutProtection ffoEnableReadOutProtection;

        //DSC01EnableDisableStandardTests
        //private readonly DCS01BattInpVoltage DCS01BattInpVoltage;          //ok
        //private readonly DCS01ProtInpVoltage DCS01ProtInpVoltage;  //ok  //needs to check AT command
        //private readonly DCS01RegulatedVoltage dcs01RegulatedVoltage;  //ok //needs to check AT command
        //private readonly DCS01UnprogrammedCurrentConsumption dcs01UnprogrammedCurrentConsumption; //needs to check AT command


        //private readonly DCS01LowPowerCurrent dcs01MeasureLowPowerCurrentConsumption; //needs to check AT command

        ////private readonly DCS01SigfoxFirmwareVersion DCS01SigfoxFirmwareVersion;
        //private readonly DCS01SigfoxSerialNumber DCS01SigfoxSerialNumber;// ok
        //private readonly DCS01RSSICalibration dcs01RSSICalibration;
        //private readonly DCS01RFTXRSSI DCS01RFTXRSSI;
        //private readonly DCS01FlashFirmwareToSfxMCU dcs01FlashFirmwareToSfxMCU;
        //private readonly DCS01EnterShutdownMode dcS01EnterShutdownMode;
        ////private readonly DCS01FlashFirmwareToBTMCU dcS01FlashFirmwareToBTMCU;
        //private readonly DCS01ReadBtMacAddress dsc01ReadBtMacAddress;
        //private readonly DCS01ReadBtKey dcs01ReadBtKey;
        //private readonly DCS01ShutdownCurrent dcs01ShutdownCurrent;
        //private readonly DCS01PrintLabelWithMac dcs01PrintLabelWithMac;

        public TestOrchestrator(TestJigRepository repo,
            IOptions<JSONConfiguration> options,
            ILogger<TestOrchestrator> logger,
            STLinkHelper stlinkHelper,
            CheckInternalTemperature checkInternalTemperature,
            MeasureBatteryInputVoltage measureBatteryInputVoltage,
            MeasureProtectedInputVoltage measureProtectedInputVoltage,
            MeasureRegulatedVoltage regulatedVoltage,
            CheckForSerialNumberExistence checkForSerialNumberExistence,
            EnableDisableMeasureUnprogrammedCurrentConsumption enableDisableMeasureUnprogrammedCurrentConsumption,
            CheckReedSwitchStatus checkReedSwitchStatus,
            FlashFirmwareToDevice flashFirmwareToDevice,
            ConfigureTemperatureOffset configureTemperatureOffset,
            EEPROMAccessAndStorageTest eEPROMAccessAndStorageTest,
            RFCenterFrequencyTuning rFCenterFrequencyTuning,
            RFReceiverAndRSSICalibration rFReceiverAndRSSICalibration,
            RFTransmissionPower rFTransmissionPower,
            EnterShutdownMode enterShutdownMode,
            MeasureShutdownCurrentConsumption measurementShutdownCurrentConsumption,
            AssignSerialNumber assignSerialNumber,
            // PrintLabelWithSerialNumber printLabelWithSerialNumber,

            MeasureRegulatedVoltage measureRegulatedVoltage,
            SFXSerialNumber sFXSerialNumber,
            SfxTxRSSI sfxTxRSSI,
            SfxTxCurrent sfxTxCurrent,
            SfxRxRSSI sfxRxRSSI,
            //SfxRxRSSI sfxRxCurrent,
            SFXFirmwareVersion sFXFirmwareVersion,
            BLEPackage bLEPackage,
            BleAdvertiseRSSI bleAdvertiseRSSI,
            BleAdvertiseCurrent bleAdvertiseCurrent,
            EnableDisablePrintLabel enableDisablePrintLabel,
            PrintMacLabel printMacLabel,
            DCS01PrintMacIcasa printLabel,
            //ReadBLEMACandKeyAddress readBLEMACandKeyAddress,
            BlEMacAddress bleMacAddress,
            ReadBLEKey readBLEKey,
            BleFirmWareBuild bleFirmWareBuild,
            DeepSleepCurrent deepSleepCurrent,
            BLEHibernationCurrent blehibernationCurrent,
            SFXFlashFirWare sFXFlashFirWare,
            ImaxRun imaxRun,
            VoltageMCU voltageMCU,
            BleFieldMode bleFieldMode,
            BLEAssignHubbleKey bleAssignHubbleKey,

            GPIOOrchestrator gpioOrchestrator,
            FFOCheckInternalTemperature ffoCheckInternalTemperature,
            FFODisableReadOutProtection ffoDisableReadOutProtection,
            FFOFlashFirmwareToDevice fFOFlashFirmwareToDevice,
            FFOConfigureTemperatureOffset ffoConfigureTemperatureOffset,
            FFOEnableReadOutProtection ffoEnableReadOutProtection)

        //DSC01EnableDisableStandardTests
        // DCS01BattInpVoltage DCS01BattInpVoltage,  //ok
        // DCS01ProtInpVoltage DCS01ProtInpVoltage,  //0k
        //  DCS01RegulatedVoltage dcs01RegulatedVoltage,
        //  DCS01UnprogrammedCurrentConsumption dcs01UnprogrammedCurrentConsumption,

        //  DCS01LowPowerCurrent dcs01MeasureLowPowerCurrentConsumption,
        // DCS01SigfoxSerialNumber DCS01SigfoxSerialNumber,
        //DCS01SigfoxFirmwareVersion DCS01SigfoxFirmwareVersion,
        //  DCS01RSSICalibration dcs01RSSICalibration,
        //  DCS01RFTXRSSI DCS01RFTXRSSI,                     //inverse of the RSSI Test
        //  DCS01FlashFirmwareToSfxMCU dcs01FlashFirmwareToSfxMCU,
        //  DCS01EnterShutdownMode dcs01EnterShutdownMode,
        // DCS01ShutdownCurrent dcs01ShutdownCurrent,


        //DCS01FlashFirmwareToBTMCU dcS01FlashFirmwareToBTMCU,
        //  DCS01ReadBtMacAddress DCS01ReadBtMacAddress,
        // DCS01ReadBtKey dcs01ReadBtKey,
        //DCS01ReadBtKey dcS01ReadBtKey,
        //DCS01ReadBTFirmwareVersion dcS01ReadBTFirmwareVersion,
        //DCS01ReadBTTestSuite dcS01ReadBTTestSuite,
        //DCS01ReadBTBeaconMode dcS01ReadBTBeaconMode,
        //DCS01LowPowerCurrent DCS01LowPowerCurrent,
        //DSC01EnableDisableFieldMode DSCS01EnableDisableFieldMode)
        // DCS01PrintLabelWithMac dcS01PrintLabelWithMac)
        // DCS02PrintLabel dcS02PrintLabel)
        {
            _jsonConfiguration = options.Value;
            _repo = repo;
            _logger = logger;
            _stlinkHelper = stlinkHelper;
            _gpioOrchestrator = gpioOrchestrator;

            this.checkInternalTemperature = checkInternalTemperature;
            this.measureBatteryInputVoltage = measureBatteryInputVoltage;
            this.measureProtectedInputVoltage = measureProtectedInputVoltage;
            this.regulatedVoltage = regulatedVoltage;
            this.checkForSerialNumberExistence = checkForSerialNumberExistence;
            this.checkReedSwitchStatus = checkReedSwitchStatus;
            this.flashFirmwareToDevice = flashFirmwareToDevice;
            this.configureTemperatureOffset = configureTemperatureOffset;
            this.eEPROMAccessAndStorageTest = eEPROMAccessAndStorageTest;
            this.rFCenterFrequencyTuning = rFCenterFrequencyTuning;
            this.rFReceiverAndRSSICalibration = rFReceiverAndRSSICalibration;
            this.rFTransmissionPower = rFTransmissionPower;
            this.enterShutdownMode = enterShutdownMode;
            this.enableDisableMeasureUnprogrammedCurrentConsumption = enableDisableMeasureUnprogrammedCurrentConsumption;
            this.assignSerialNumber = assignSerialNumber;
            // this.printLabelWithSerialNumber = printLabelWithSerialNumber;
            this.measureRegulatedVoltage = measureRegulatedVoltage;
            this.sFXSerialNumber = sFXSerialNumber;
            this.sfxTxRSSI = sfxTxRSSI;
            this.sfxTxCurrent = sfxTxCurrent;
            this.sfxRxRSSI = sfxRxRSSI;
            //this.sfxRxCurrent = sfxRxCurrent;
            this.sFXFirmwareVersion = sFXFirmwareVersion;
            this.bLEPackage = bLEPackage;
            this.bleAdvertiseRSSI = bleAdvertiseRSSI;
            this.bleAdvertiseCurrent = bleAdvertiseCurrent;
            this.enableDisablePrintLabel = enableDisablePrintLabel;
            this.printMacLabel = printMacLabel;
            this.printLabel = printLabel;
            //this.readBLEMACandKeyAddress = readBLEMACandKeyAddress;
            this.bleMacAddress = bleMacAddress;
            this.readBLEKey = readBLEKey;
            this.bleFirmWareBuild = bleFirmWareBuild;
            this.deepSleepCurrent = deepSleepCurrent;
            this.blehibernationCurrent = blehibernationCurrent;
            this.sFXFlashFirWare = sFXFlashFirWare;
            this.imaxRun = imaxRun;
            this.voltageMCU = voltageMCU;
            this.measurementShutdownCurrentConsumption = measurementShutdownCurrentConsumption;
            this.bleFieldMode = bleFieldMode;
            this.bleAssignHubbleKey = bleAssignHubbleKey;


            _gpioOrchestrator.InitializeStartupGpioPins();

            //FFO Tests
            this.ffoCheckInternalTemperature = ffoCheckInternalTemperature;
            this.ffoDisableReadOutProtection = ffoDisableReadOutProtection;
            this.fFoFlashFirmwareToDevice = fFOFlashFirmwareToDevice;
            this.ffoConfigureTemperatureOffset = ffoConfigureTemperatureOffset;
            this.ffoEnableReadOutProtection = ffoEnableReadOutProtection;
         
        }


        public List<TestResultDTO> Initialize()
        {
            _logger.LogInformation("Initializing the test");
            return IntitializeTestResults();
        }

        public async Task<TestResultDTO> RunTest(TestResultDTO testResult, Guid testID, Guid OperatorID)
        {
            try
            {
                _logger.LogInformation("▶ RunTest started for TestID {TestID}, OperatorID {OperatorID}", testID, OperatorID);

                if (testResult == null)
                {
                    _logger.LogError("testResult is NULL in RunTest for TestID {TestID}", testID);
                    return null; // or create a default TestResultDTO
                }

                switch (testResult.Tests)
                {

                    case EFDataAccessLibrary.Enums.Tests.CheckInternalTemperature:
                        _gpioOrchestrator.InitializeGpioPinsForTest();
                        //Wait for the internal rf board to power back on
                        await Task.Delay(1000);
                        await InitializeDatabase(testID, OperatorID);

                        return await checkInternalTemperature.CheckTheInternalTemperature(testResult, testID);

                    case EFDataAccessLibrary.Enums.Tests.MeasureBatteryInputVoltage:
                        return await WriteFailedTestAndSerialNumber(await measureBatteryInputVoltage.MeasureInputVoltage(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.MeasureProtectedInputVoltage:
                        return await WriteFailedTestAndSerialNumber(await measureProtectedInputVoltage.MeasureProtectedVoltage(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.MeasureRegulatedVoltage:
                        return await WriteFailedTestAndSerialNumber(await regulatedVoltage.MeasureRegulatedVoltages(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.CheckForSerialNumberExistance:
                        var result = await WriteFailedTestAndSerialNumber(await checkForSerialNumberExistence.CheckForSerialNumber(testResult, testID), testID);
                        await SaveSerialNumberToDB(result, testID);
                        return result;

                    case EFDataAccessLibrary.Enums.Tests.EnableDisableMeasureUnprogrammedCurrentConsumption:
                        //return await WriteFailedTestAndSerialNumber(await measureUnprogrammedCurrent.MeasureUnprogrammed(testResult, testID), testID);
                        return await WriteFailedTestAndSerialNumber(await enableDisableMeasureUnprogrammedCurrentConsumption.MeasureUnprogrammed(testResult, testID), testID);

                    //case EFDataAccessLibrary.Enums.Tests.CheckReedSwitchStatus:
                    //    return await WriteFailedTestAndSerialNumber(await checkReedSwitchStatus.CheckReedSwitch(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.FlashFirmwareToMCU:
                        return await WriteFailedTestAndSerialNumber(await flashFirmwareToDevice.FlashDevice(testResult, testID), testID);

                    //case EFDataAccessLibrary.Enums.Tests.EEPROMAccessAndStorageTest:
                    //    return await WriteFailedTestAndSerialNumber(await eEPROMAccessAndStorageTest.TestEEPROM(testResult, testID), testID);

                    //case EFDataAccessLibrary.Enums.Tests.CalibrateTemperature:
                    //    return await WriteFailedTestAndSerialNumber(await configureTemperatureOffset.TuneTemperature(testResult, testID), testID);

                    //case EFDataAccessLibrary.Enums.Tests.RFCenterFrequencyTuning:
                    //    return await WriteFailedTestAndSerialNumber(await rFCenterFrequencyTuning.TuneFrequency(testResult, testID), testID);

                    //case EFDataAccessLibrary.Enums.Tests.RSSICalibration:
                    //    return await WriteFailedTestAndSerialNumber(await rFReceiverAndRSSICalibration.CalibrateRSSI(testResult, testID), testID);

                    //case EFDataAccessLibrary.Enums.Tests.RFTransmissionPower:
                    //    return await WriteFailedTestAndSerialNumber(await rFTransmissionPower.CheckRFTransmissionPower(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.EnterShutdownMode:
                        return await WriteFailedTestAndSerialNumber(await enterShutdownMode.ShutDownDevice(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.MeasureShutdownCurrentConsumption:
                        return await WriteFailedTestAndSerialNumber(await measurementShutdownCurrentConsumption.MeasureShutdown(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.SerialNumberAssignment:
                        return await WriteFailedTestAndSerialNumber(await assignSerialNumber.AssignSerial(testResult, testID), testID);

                    //case EFDataAccessLibrary.Enums.Tests.PrintLabelWithSerialNumber:
                    //     return await printLabelWithSerialNumber.printLabelWithSerialNumber(testResult, testID);

                    //oxo From here
                    case EFDataAccessLibrary.Enums.Tests.SFXSerialNumber:
                        return await WriteFailedTestAndSerialNumber(await sFXSerialNumber.sFXSerialNumber(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.SfxTxRSSI:
                        return await WriteFailedTestAndSerialNumber(await sfxTxRSSI.sfxTxRSSI(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.SfxTxCurrent:
                        return await sfxTxCurrent.sfxTxCurrent(testResult, testID);

                    case EFDataAccessLibrary.Enums.Tests.sfxRxRSSI:
                        return await WriteFailedTestAndSerialNumber(await sfxRxRSSI.sfxRxRSSI(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.SFXFirmwareVersion:
                        return await WriteFailedTestAndSerialNumber(await sFXFirmwareVersion.sFXFirmwareVersion(testResult, testID), testID);


                    //Better best proctise would be to split the 3 tests
                    case EFDataAccessLibrary.Enums.Tests.BLEPackage:
                       return await WriteFailedTestAndSerialNumber(await bLEPackage.bLEPackage(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.BleAdvertiseRSSI:
                        return await bleAdvertiseRSSI.bleAdvertiseRSSI(testResult, testID);

                    case EFDataAccessLibrary.Enums.Tests.BleAdvertiseCurrent:
                        return await bleAdvertiseCurrent.bleAdvertiseCurrent(testResult, testID);

                    case EFDataAccessLibrary.Enums.Tests.PrintMacLabel:
                        return await printMacLabel.printMacLabel(testResult, testID);

                    case EFDataAccessLibrary.Enums.Tests.PrintLabel:
                        return await WriteFailedTestAndSerialNumber(await printLabel.PrintLabel(testResult, testID), testID);

                    //oxo To Here
                    //FFO Tests
                    case EFDataAccessLibrary.Enums.Tests.FFOCheckInternalTemperature:
                        _gpioOrchestrator.InitializeGpioPinsForTest();
                        await InitializeDatabase(testID, OperatorID);

                        return await ffoCheckInternalTemperature.CheckTheInternalTemperature(testResult, testID);

                    case EFDataAccessLibrary.Enums.Tests.FFODisableReadOutProtection:
                        var disablReadOutProtectionResult = await ffoDisableReadOutProtection.DisableReadOutProtection(testResult, testID);
                        await SaveSerialNumberToDB(disablReadOutProtectionResult, testID);
                        return disablReadOutProtectionResult;

                    case EFDataAccessLibrary.Enums.Tests.FFOFlashFirmware:
                        return await WriteFailedTestAndSerialNumber(await fFoFlashFirmwareToDevice.FlashDevice(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.FFOCalibrateTemperature:
                        return await WriteFailedTestAndSerialNumber(await ffoConfigureTemperatureOffset.TuneTemperature(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.FFOEnableReadOutProtection:
                        return await WriteFailedTestAndSerialNumber(await ffoEnableReadOutProtection.EnableReadOutProtection(testResult, testID), testID);

                                           
                    case EFDataAccessLibrary.Enums.Tests.HibernationCurrent:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - HibernationCurrent");
                        _logger.LogInformation("TestOrchestrator - HibernationCurrent");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - HibernationCurrent");
                        return await WriteFailedTestAndSerialNumber(await blehibernationCurrent.blehibernationCurrent(testResult, testID), testID);

                    case EFDataAccessLibrary.Enums.Tests.DeepSleepCurrent:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - DeepSleepCurrent");
                        _logger.LogInformation("TestOrchestrator - DeepSleepCurrent");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - DeepSleepCurrent");
                        return await WriteFailedTestAndSerialNumber(await deepSleepCurrent.deepSleepCurrent(testResult, testID), testID);
                    //BleMacAddress
                    case EFDataAccessLibrary.Enums.Tests.BleMacAddress:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - BleMacAddress");
                        _logger.LogInformation("TestOrchestrator - BleMacAddress");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - BleMacAddress");
                        return await WriteFailedTestAndSerialNumber(await bleMacAddress.bLEMacAddress(testResult, testID), testID);
                    
                    //ReadBLEKey
                    case EFDataAccessLibrary.Enums.Tests.ReadBLEKey:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - ReadBLEKey");
                        _logger.LogInformation("TestOrchestrator - ReadBLEKey");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - ReadBLEKey");
                        return await WriteFailedTestAndSerialNumber(await readBLEKey.readBLEKey(testResult, testID), testID);
                   
                    //bleFirmWareBuild
                    case EFDataAccessLibrary.Enums.Tests.BleFirmWareBuild:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - bleFirmWareBuild");
                        _logger.LogInformation("TestOrchestrator - bleFirmWareBuild");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - bleFirmWareBuild");
                        return await WriteFailedTestAndSerialNumber(await bleFirmWareBuild.ReadBleFirmwareBuild(testResult, testID), testID);

                    //SFXFlashFirWare
                    case EFDataAccessLibrary.Enums.Tests.SFXFlashFirWare:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - SFXFlashFirWare");
                        _logger.LogInformation("TestOrchestrator - SFXFlashFirWare");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - SFXFlashFirWare");
                        return await WriteFailedTestAndSerialNumber(await sFXFlashFirWare.sFXFlashFirWare(testResult, testID), testID);
                    //ImaxRun
                    case EFDataAccessLibrary.Enums.Tests.ImaxRun:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - ImaxRun");
                        _logger.LogInformation("TestOrchestrator - ImaxRun");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - ImaxRun");
                        return await WriteFailedTestAndSerialNumber(await imaxRun.imaxRun(testResult, testID), testID);
                    
                    // BLE assigne extra key
                    case EFDataAccessLibrary.Enums.Tests.BLEAssignHubbleKey:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - BLEAssignHubbleKey");
                        _logger.LogInformation("TestOrchestrator - BLEAssignHubbleKey");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - BLEAssignHubbleKey");
                        return await WriteFailedTestAndSerialNumber(await bleAssignHubbleKey.bleAssignHubbleKey(testResult, testID), testID);

                    // BLE field mode
                    case EFDataAccessLibrary.Enums.Tests.BleFieldMode:
                        _logger.LogInformation("@@@@@@START@@@@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - BleFieldMode");
                        _logger.LogInformation("TestOrchestrator - BleFieldMode");
                        _logger.LogInformation("@@@@@@@END@@@@@@@@@@@@@@@@@@@@@@@TestOrchestrator - BleFieldMode");
                        return await WriteFailedTestAndSerialNumber(await bleFieldMode.bleFieldMode(testResult, testID), testID);

                    default:
                        throw new Exception("The specified test was not found");
                }
            }
            catch (STLinkTimeoutException e)
            {
                //Toggle the internal power to reset the st-link
                _gpioOrchestrator.DisableExternalRFUnitPower();
                _gpioOrchestrator.DisableStLink();
                Thread.Sleep(500);
                _gpioOrchestrator.ToggleInternalUSBPower();
                Thread.Sleep(500);
                _gpioOrchestrator.EnableStLink();
                _gpioOrchestrator.EnableExternalRFPower();

                _logger.LogError($"ST-Link is unresponsive  | Command sent: {e.Message}");
                testResult.Result = "ST-Link timed out. If the problem persists please do a hard reset of the jig";
                testResult.TestStatus = TestStatus.Failed;

                await WriteFailedTestAndSerialNumber(testResult, testID);

                return testResult;
            }
            catch (Exception e)
            {
                //Log the error to the DB and set the test result to stop the test
                _logger.LogError(e.ToString());
                testResult.Result = $"Exception occured: {e.Message}";
                testResult.TestStatus = TestStatus.Failed;

                //Update the DB with the reason for the test failing
                var failedTest = await _repo.GetTestById(testID);
                failedTest.TestResult = "Error occurred";
                failedTest.PassedTests = false;
                failedTest.TestComplete = true;

                var failedTestTestResult = await _repo.GetTestResultByTestId(testID);
                await _repo.UpdateTest(failedTest);

                await WriteFailedTestAndSerialNumber(testResult, testID);
                return testResult;
            }
        }

        private async Task SaveSerialNumberToDB(TestResultDTO result, Guid testID)
        {
            var test = await _repo.GetTestById(testID);

            test.SerialNumber = result.SerialNumber;
            test.Pac = result.Pac;
            test.Key = result.Key;

            await _repo.UpdateTest(test);
        }

        #region Process Failed Test
        private async Task<TestResultDTO> WriteFailedTestAndSerialNumber(TestResultDTO result, Guid testToBeUpdatedId)
        {
            if (result.TestStatus == TestStatus.Failed)
            {
                var test = await _repo.GetTestById(testToBeUpdatedId);
                if (test.SerialNumber.StartsWith($"DEADBEE") && !test.FailedSerialNumber.StartsWith("F"))
                {
                    /*_logger.LogInformation($"Assigning failed serial number. Current serial number is: {result.SerialNumber}");
                    _gpioOrchestrator.ToggleExternalRFPower();
                    //Toggle unit under test reset pin 
                    _gpioOrchestrator.ToggleExternalRFReset();
                    //Enable the st link
                    _gpioOrchestrator.EnableStLink();
                    //Wait for the device to restart
                    Thread.Sleep(500);*/

                    var serialNumber = await _stlinkHelper.GenerateFailedSerialNumber();
                    //await _stlinkHelper.WriteFailedSerialNumber(serialNumber);

                    test.FailedSerialNumber = serialNumber;
                    test.PassedTests = false;
                    test.TestResult = result.Result;
                    test.TestComplete = true;

                    await _repo.UpdateTest(test);

                    await _repo.UpdateTest(test);
                }
                else
                {
                    test.PassedTests = false;
                    test.TestResult = result.Result;
                    test.TestComplete = true;
                    await _repo.UpdateTest(test);
                }

                _logger.LogInformation($"TEST FAILED: {test.PassedTests} | {test.TestResult} | {test.TestComplete}");
            }
            // Old behavior retained for traceability:
            // pass finalization only happened for specific named last tests.
            // else if (result.TestStatus == TestStatus.Passed && (result.Tests == EFDataAccessLibrary.Enums.Tests.PrintLabel || result.Tests == EFDataAccessLibrary.Enums.Tests.FFOEnableReadOutProtection))
            else if (result.TestStatus == TestStatus.Passed && IsFinalEnabledTest(result.Tests))
            {
                //Write to test result if all of the tests passed
                var test = await _repo.GetTestById(testToBeUpdatedId);
                test.PassedTests = true;
                test.TestResult = "Passed";
                test.TestComplete = true;
                
                _logger.LogInformation($"TEST PASSED: {test.PassedTests} | {test.TestResult} | {test.TestComplete}");
                await _repo.UpdateTest(test);
            }
            return result;
        }

        private bool IsFinalEnabledTest(EFDataAccessLibrary.Enums.Tests currentTest)
        {
            var initializedTests = IntitializeTestResults();

            if (initializedTests.Count == 0)
            {
                return false;
            }

            return initializedTests.Last().Tests == currentTest;
        }
        #endregion

        #region Test Initialization
        private async Task InitializeDatabase(Guid id, Guid OperatorID)
        {
            var newTest = new Test();
            // newTest.MessageID  =_jsonConfiguration.JigConfiguration.MessageID;
            newTest.TestId = id;
            newTest.UserId = OperatorID;
            newTest.Factory = _jsonConfiguration.JigConfiguration.Factory;
            newTest.JigName = _jsonConfiguration.JigConfiguration.JigName;
            newTest.ProductName = _jsonConfiguration.JigConfiguration.ProductName;
            newTest.ProductCode = _jsonConfiguration.JigConfiguration.ProductCode.ToString();
            newTest.HardwareVersion = _jsonConfiguration.JigConfiguration.HardwareVersion;
            newTest.FirmwareVersion = _jsonConfiguration.JigConfiguration.FirmwareVersion;
            newTest.Assembly = _jsonConfiguration.JigConfiguration.Assembly;
            newTest.Build = _jsonConfiguration.JigConfiguration.Build;
            newTest.ProductionRun = _jsonConfiguration.JigConfiguration.ProductionRun;
            newTest.ProductionBatch = _jsonConfiguration.JigConfiguration.ProductionBatch;
            newTest.TestUtc = DateTime.UtcNow;
            newTest.FailedSerialNumber = "";
            newTest.SerialNumber = "";
            newTest.Key = "";
            newTest.Pac = "";
            newTest.TestResult = "";

            await _repo.AddTest(newTest);

            var newTestResult = new TestResults
            {
                TestId = id,
            };

            await _repo.AddTestResult(newTestResult);
        }

        private List<TestResultDTO> IntitializeTestResults()
        {
            //DTO is data transfer object
            var test = new List<TestResultDTO>();
            string tempSerial = $"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}";

            if (!_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyMode)
            {
                //Firmware flash only mode is disable add the standard tests
                _logger.LogWarning("The jig is in Standard Operating mode and will perform the standard tests");

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableCheckInternalTemperature)
                {
                    //Check internal temperature
                    var CheckInternalTemperature = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.CheckInternalTemperature,
                        TestName = "Internal temperature",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"X<{_jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(CheckInternalTemperature);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureBatteryInputVoltage)
                {
                    //Measure battery input voltage
                    var MeasureBatteryInputVoltage = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureBatteryInputVoltage,
                        TestName = "Measure battery input voltage",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(MeasureBatteryInputVoltage);
                }


                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureProtectedInputVoltage)
                {
                    //Measure protected input voltage
                    var MeasureProtectedInputVoltage = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureProtectedInputVoltage,
                        TestName = "Protected input voltage",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MaxValue}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(MeasureProtectedInputVoltage);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureRegulatedVoltage)
                {
                    //Measure regulated input voltage
                    var MeasureRegulatedVoltage = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureRegulatedVoltage,
                        TestName = "Regulated voltage",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.MaxValue}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(MeasureRegulatedVoltage);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableCheckForSerialNumberExistence)
                {
                    //Check For SerialNumber Existence
                    var CheckForSerialNumberExistence = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.CheckForSerialNumberExistance,
                        TestName = "SFX serial number",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = tempSerial,
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(CheckForSerialNumberExistence);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureUnprogrammedCurrentConsumption)
                {
                    ////---------Measure unprogrammed current consumption
                    var MeasureUnprogrammedCurrentConsumption = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.EnableDisableMeasureUnprogrammedCurrentConsumption,
                        TestName = "SFX run mode current",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureUnprogrammedCurrent.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureUnprogrammedCurrent.MaxValue}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete

                    };
                    test.Add(MeasureUnprogrammedCurrentConsumption);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableSfxTxRSSI)
                {

                    var sfxTxRSSI = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.SfxTxRSSI,
                        TestName = "SFX TX RSSI Level",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"X>{_jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinTxPowerLevels}, Y<{_jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMaxCurrentConsumption}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(sfxTxRSSI);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableSfxRxRSSI)
                {
                    //RF receiver and RSSI calibration + current consumption
                    var sfxRxRSSI = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.sfxRxRSSI,
                        TestName = "SFX RX RSSI Level",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"X>{_jsonConfiguration.TestThresholds.RFTransmissionPower.RFTransmissionMinRxPowerLevels} Y<{_jsonConfiguration.TestThresholds.RFReceiverAndRSSICalibration.ListenModeMaxCurrentConsumption}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(sfxRxRSSI);
                }

                // Old behavior: this single step mixed "enter shutdown mode" with a shutdown-current expectation.
                // Retained for traceability during the shutdown-current refactor.
                //if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableEnterShutdownMode)
                //{
                //    //Enter shutdown mode
                //    var EnterShutdownMode = new TestResultDTO
                //    {
                //        Tests = EFDataAccessLibrary.Enums.Tests.EnterShutdownMode,
                //        TestName = "SFX Shutdown Mode",
                //        SerialNumber = tempSerial,
                //        Pac = "",
                //        Key = "",
                //        ExpectedOutcome = $"X<{_jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption}",
                //        Result = string.Empty,
                //        TestStatus = TestStatus.Incomplete,
                //    };
                //    test.Add(EnterShutdownMode);
                //}

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableEnterShutdownMode)
                {
                    var enterShutdownMode = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.EnterShutdownMode,
                        TestName = "SFX Shutdown Mode",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = "Device enters shutdown mode",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete,
                    };
                    test.Add(enterShutdownMode);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureShutdownCurrentConsumption)
                {
                    var measureShutdownCurrentConsumption = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureShutdownCurrentConsumption,
                        TestName = "Shutdown current consumption",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MinShutdownCurrentConsumption}<X<{_jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete,
                    };
                    test.Add(measureShutdownCurrentConsumption);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.BleFirmWareBuild)
                {
                    //This is splitted into 3 tests (write firmware,  get mac, get key)
                    var BleFirmWareBuild = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.BleFirmWareBuild,
                        TestName = "BLE Flash Firmware",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"X={_jsonConfiguration.JigConfiguration.BleBuildVersion}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(BleFirmWareBuild);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.BleMacAddress)
                {
                    //Read BT Mac Address     1
                    var BleMacAddress = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.BleMacAddress,
                        TestName = "BLE MAC Address",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(BleMacAddress);
                }

                //ReadBLEKey
                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.ReadBLEKey)
                {
                    //Read BT Key    1
                    var ReadBLEKey = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.ReadBLEKey,
                        TestName = "BLE Key",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(ReadBLEKey);
                }

                //BLEAssignHubbleKey
                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.BLEAssignHubbleKey)
                {
                    var bleAssignHubbleKey = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.BLEAssignHubbleKey,
                        TestName = "BLE Assign Hubble Key",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(bleAssignHubbleKey);
                }

                //if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableBLEPackage)
                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.BLEPackage)
                {

                    var BLEPackage = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.BLEPackage,
                        TestName = "BLE Beacon RSSI Level",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"X>{_jsonConfiguration.TestThresholds.BLETransmissionPower.BLETransmissionMinTxPowerLevels}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(BLEPackage);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.HibernationCurrent)
                {
                    //Enter Shutdown Mode
                    var HibernationCurrent = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.HibernationCurrent,
                        TestName = "BLE Hibernation Current",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"X<{_jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(HibernationCurrent);
                }

                //if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.BleFirmWareBuild)
                //{
                //    //This is splitted into 3 tests (write firmware,  get mac, get key)
                //    var BleFirmWareBuild = new TestResultDTO
                //    {
                //        Tests = EFDataAccessLibrary.Enums.Tests.BleFirmWareBuild,
                //        TestName = "BLE Flash Firmware",
                //        SerialNumber = tempSerial,
                //        Pac = "",
                //        Key = "",
                //        ExpectedOutcome = $"X={_jsonConfiguration.JigConfiguration.BleBuildVersion}",
                //        Result = string.Empty,
                //        TestStatus = TestStatus.Incomplete
                //    };
                //    test.Add(BleFirmWareBuild);
                //}

                //Flash firmware to SFX mcu
                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableFlashFirmwareToMCU)
                {
                    var sFXFlashFirWare = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.FlashFirmwareToMCU,
                        TestName = "SFX Flash Firmware",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"X=v{_jsonConfiguration.JigConfiguration.FirmwareVersion}",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(sFXFlashFirWare);
                }

                //bleFieldMode
                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.BleFieldMode)
                {
                    var bleFieldMode = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.BleFieldMode,
                        TestName = "BLE Field Mode",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(bleFieldMode);
                }

                //if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableFlashFirmwareToMCU)
                //{
                //    //Flash firmware to mcu
                //    var sFXFlashFirWare = new TestResultDTO
                //    {
                //        Tests = EFDataAccessLibrary.Enums.Tests.FlashFirmwareToMCU,
                //        TestName = "SFX Flash Firmware",
                //        SerialNumber = tempSerial,
                //        Pac = "",
                //        Key = "",
                //        ExpectedOutcome = $"X=v{_jsonConfiguration.JigConfiguration.FirmwareVersion}",
                //        Result = string.Empty,
                //        TestStatus = TestStatus.Incomplete
                //    };
                //    test.Add(sFXFlashFirWare);
                //}

                //if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableReadFirmwareFromMCU)
                //{

                //    var EnableDisableReadFirmwareFromMCU = new TestResultDTO
                //    {
                //        Tests = EFDataAccessLibrary.Enums.Tests.EnableDisableReadFirmwareFromMCU,
                //        TestName = "Read Firmware From MCU",
                //        SerialNumber = tempSerial,
                //        Pac = "",
                //        Key = "",
                //        ExpectedOutcome = $"0",
                //        Result = string.Empty,
                //        TestStatus = TestStatus.Incomplete
                //    };
                //    test.Add(EnableDisableReadFirmwareFromMCU);
                //}

                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisablePrintMacLabel)
                {
                    //Print sticker
                    var PrintLabel = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.PrintLabel,
                        TestName = "Print MAC label",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(PrintLabel);
                }
            }
            else
            {
                //Firmware flash only mode is enabled, add the flash only mode tests
                _logger.LogWarning("The jig is in Flash Firmware mode and will perform the flash firmware tests");

                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOCheckInternalTemperature)
                {
                    //FFO Check Internal Temperature
                    var FFOCheckInternalTemperature = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.FFOCheckInternalTemperature,
                        TestName = "FFO Check Internal Temperature",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"0",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(FFOCheckInternalTemperature);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFODisableReadOutProtection)
                {
                    //FFO Disable Read Out Protection
                    var FFODisableReadOutProtection = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.FFODisableReadOutProtection,
                        TestName = "FFO Disable Read Out Protection",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"0",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(FFODisableReadOutProtection);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOFlashFirmware)
                {
                    //FFO Flash Firmware
                    var FFOFlashFirmware = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.FFOFlashFirmware,
                        TestName = "FFO Flash Firmware",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"0",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(FFOFlashFirmware);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOCalibrateTemperature)
                {
                    //FFO Calibrate Temperature
                    var FFOCalibrateTemperature = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.FFOCalibrateTemperature,
                        TestName = "FFO Calibrate Temperature",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"0",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(FFOCalibrateTemperature);
                }

                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOEnableReadOutProtection)
                {
                    //FFO Calibrate Temperature
                    var FFOEnableReadOutProtection = new TestResultDTO
                    {
                        Tests = EFDataAccessLibrary.Enums.Tests.FFOEnableReadOutProtection,
                        TestName = "FFO Enable Read Out Protection",
                        SerialNumber = tempSerial,
                        Pac = "",
                        Key = "",
                        ExpectedOutcome = $"0",
                        Result = string.Empty,
                        TestStatus = TestStatus.Incomplete
                    };
                    test.Add(FFOEnableReadOutProtection);
                }
            }

            //BleFieldMode

            if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOEnableReadOutProtection)
            {
                //FFO Calibrate Temperature
                var FFOEnableReadOutProtection = new TestResultDTO
                {
                    Tests = EFDataAccessLibrary.Enums.Tests.FFOEnableReadOutProtection,
                    TestName = "FFO Enable Read Out Protection",
                    SerialNumber = tempSerial,
                    Pac = "",
                    Key = "",
                    ExpectedOutcome = $"0",
                    Result = string.Empty,
                    TestStatus = TestStatus.Incomplete
                };
                test.Add(FFOEnableReadOutProtection);
            }
            _logger.LogInformation("The following tests have been configured to run:");
            foreach (var value in test)
            {
                _logger.LogInformation("{0}", value.TestName);
            }

            return test;
        }
        #endregion
    }
}



//using ASA110_Test_Jig.Tests.FirmwareFlashOnlyTests;
//using ASA110_Test_Jig.Tests.StandardTests;
//using Core.Adapters;
//using Core.Classes;
//using Core.ConfigurationData;
//using Core.Constants;
//using Core.Exceptions;
//using Core.Helpers;
//using Core.Repositories;
//using EFDataAccessLibrary.Models;
//using Microsoft.Extensions.Options;
//using System.Device.Gpio;

//namespace ASA110_Test_Jig.Orchestrator_s
//{
//    public class TestOrchestrator
//    {
//        private readonly TestJigRepository _repo;
//        private readonly JSONConfiguration _jsonConfiguration;
//        private readonly STLinkHelper _stlinkHelper;
//        private readonly ILogger<TestOrchestrator> _logger;
//        private readonly GPIOOrchestrator _gpioOrchestrator;

//        //Standard Tests
//        private readonly CheckInternalTemperature checkInternalTemperature;
//        private readonly MeasureBatteryInputVoltage measureBatteryInputVoltage;
//        private readonly MeasureProtectedInputVoltage measureProtectedInputVoltage;
//        private readonly MeasureRegulatedVoltage regulatedVoltage;
//        private readonly CheckForSerialNumberExistence checkForSerialNumberExistence;
//        private readonly MeasureUnprogrammedCurrent measureUnprogrammedCurrent;
//        private readonly CheckReedSwitchStatus checkReedSwitchStatus;
//        private readonly FlashFirmwareToDevice flashFirmwareToDevice;
//        private readonly ConfigureTemperatureOffset configureTemperatureOffset;
//        private readonly EEPROMAccessAndStorageTest eEPROMAccessAndStorageTest;
//        private readonly RFCenterFrequencyTuning rFCenterFrequencyTuning;
//        private readonly RFReceiverAndRSSICalibration rFReceiverAndRSSICalibration;
//        private readonly RFTransmissionPower rFTransmissionPower;
//        private readonly EnterShutdownMode enterShutdownMode;
//        private readonly MeasureShutdownCurrentConsumption measurementShutdownCurrentConsumption;
//        private readonly AssignSerialNumber assignSerialNumber;
//        private readonly PrintLabelWithSerialNumber printLabelWithSerialNumber;

//        //FFO Tests
//        private readonly FFOCheckInternalTemperature ffoCheckInternalTemperature;
//        private readonly FFODisableReadOutProtection ffoDisableReadOutProtection;
//        private readonly FFOFlashFirmwareToDevice fFoFlashFirmwareToDevice;
//        private readonly FFOConfigureTemperatureOffset ffoConfigureTemperatureOffset;
//        private readonly FFOEnableReadOutProtection ffoEnableReadOutProtection;

//       //rivate readonly GPIOAdapter _adapter;
//        public TestOrchestrator(TestJigRepository repo,
//            IOptions<JSONConfiguration> options,
//            ILogger<TestOrchestrator> logger,
//            STLinkHelper stlinkHelper,
//            CheckInternalTemperature checkInternalTemperature,
//            MeasureBatteryInputVoltage measureBatteryInputVoltage,
//            MeasureProtectedInputVoltage measureProtectedInputVoltage,
//            MeasureRegulatedVoltage regulatedVoltage,
//            CheckForSerialNumberExistence checkForSerialNumberExistence,
//            MeasureUnprogrammedCurrent measureUnprogrammedCurrent,
//            CheckReedSwitchStatus checkReedSwitchStatus,
//            FlashFirmwareToDevice flashFirmwareToDevice,
//            ConfigureTemperatureOffset configureTemperatureOffset,
//            EEPROMAccessAndStorageTest eEPROMAccessAndStorageTest,
//            RFCenterFrequencyTuning rFCenterFrequencyTuning,
//            RFReceiverAndRSSICalibration rFReceiverAndRSSICalibration,
//            RFTransmissionPower rFTransmissionPower,
//            EnterShutdownMode enterShutdownMode,
//            MeasureShutdownCurrentConsumption measurementShutdownCurrentConsumption,
//            AssignSerialNumber assignSerialNumber,
//            PrintLabelWithSerialNumber printLabelWithSerialNumber,
//            GPIOOrchestrator gpioOrchestrator,
//            FFOCheckInternalTemperature ffoCheckInternalTemperature,
//            FFODisableReadOutProtection ffoDisableReadOutProtection,
//            FFOFlashFirmwareToDevice fFOFlashFirmwareToDevice,
//            FFOConfigureTemperatureOffset ffoConfigureTemperatureOffset,
//            FFOEnableReadOutProtection ffoEnableReadOutProtection)
//        {
//            _jsonConfiguration = options.Value;
//            _repo = repo;
//            _logger = logger;
//            _stlinkHelper = stlinkHelper;
//            _gpioOrchestrator = gpioOrchestrator;


//            this.checkInternalTemperature = checkInternalTemperature;
//            this.measureBatteryInputVoltage = measureBatteryInputVoltage;
//            this.measureProtectedInputVoltage = measureProtectedInputVoltage;
//            this.regulatedVoltage = regulatedVoltage;
//            this.checkForSerialNumberExistence = checkForSerialNumberExistence;
//            this.measureUnprogrammedCurrent = measureUnprogrammedCurrent;
//            this.checkReedSwitchStatus = checkReedSwitchStatus;
//            this.flashFirmwareToDevice = flashFirmwareToDevice;
//            this.configureTemperatureOffset = configureTemperatureOffset;
//            this.eEPROMAccessAndStorageTest = eEPROMAccessAndStorageTest;
//            this.rFCenterFrequencyTuning = rFCenterFrequencyTuning;
//            this.rFReceiverAndRSSICalibration = rFReceiverAndRSSICalibration;
//            this.rFTransmissionPower = rFTransmissionPower;
//            this.enterShutdownMode = enterShutdownMode;
//            this.measurementShutdownCurrentConsumption = measurementShutdownCurrentConsumption;
//            this.assignSerialNumber = assignSerialNumber;
//            this.printLabelWithSerialNumber = printLabelWithSerialNumber;

//            _gpioOrchestrator.InitializeStartupGpioPins();

//            //FFO Tests
//            this.ffoCheckInternalTemperature = ffoCheckInternalTemperature;
//            this.ffoDisableReadOutProtection = ffoDisableReadOutProtection;
//            this.fFoFlashFirmwareToDevice = fFOFlashFirmwareToDevice;
//            this.ffoConfigureTemperatureOffset = ffoConfigureTemperatureOffset;
//            this.ffoEnableReadOutProtection = ffoEnableReadOutProtection;
//        }

//        public List<TestResultDTO> Initialize()
//        {
//            _logger.LogInformation("Initializing the test");
//            return IntitializeTestResults();
//        }

//        public async Task<TestResultDTO> RunTest(TestResultDTO testResult, Guid testID, Guid OperatorID)
//        {
//            try
//            {
//                switch (testResult.Tests)
//                {
//                    case EFDataAccessLibrary.Enums.Tests.CheckInternalTemperature:
//                        _gpioOrchestrator.InitializeGpioPinsForTest();
//                        //Wait for the internal rf board to power back on
//                        await Task.Delay(1000);
//                        await InitializeDatabase(testID, OperatorID);

//                        return await checkInternalTemperature.CheckTheInternalTemperature(testResult, testID);

//                    case EFDataAccessLibrary.Enums.Tests.MeasureBatteryInputVoltage:
//                        return await measureBatteryInputVoltage.MeasureInputVoltage(testResult, testID);

//                    case EFDataAccessLibrary.Enums.Tests.MeasureProtectedInputVoltage:
//                        return await measureProtectedInputVoltage.MeasureProtectedVoltage(testResult, testID);

//                    case EFDataAccessLibrary.Enums.Tests.MeasureRegulatedVoltage:
//                        return await regulatedVoltage.MeasureRegulatedVoltages(testResult, testID);

//                    case EFDataAccessLibrary.Enums.Tests.CheckForSerialNumberExistance:
//                        var result = await checkForSerialNumberExistence.CheckForSerialNumber(testResult, testID);
//                        await SaveSerialNumberToDB(result, testID);
//                        return result;

//                    case EFDataAccessLibrary.Enums.Tests.MeasureUnprogrammedCurrentConsumption:
//                        return await WriteFailedTestAndSerialNumber(await measureUnprogrammedCurrent.MeasureUnprogrammed(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.CheckReedSwitchStatus:
//                        return await WriteFailedTestAndSerialNumber(await checkReedSwitchStatus.CheckReedSwitch(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.FlashFirmwareToMCU:
//                        return await WriteFailedTestAndSerialNumber(await flashFirmwareToDevice.FlashDevice(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.EEPROMAccessAndStorageTest:
//                        return await WriteFailedTestAndSerialNumber(await eEPROMAccessAndStorageTest.TestEEPROM(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.CalibrateTemperature:
//                        return await WriteFailedTestAndSerialNumber(await configureTemperatureOffset.TuneTemperature(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.RFCenterFrequencyTuning:
//                        return await WriteFailedTestAndSerialNumber(await rFCenterFrequencyTuning.TuneFrequency(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.RSSICalibration:
//                        return await WriteFailedTestAndSerialNumber(await rFReceiverAndRSSICalibration.CalibrateRSSI(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.RFTransmissionPower:
//                        return await WriteFailedTestAndSerialNumber(await rFTransmissionPower.CheckRFTransmissionPower(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.EnterShutdownMode:
//                        return await WriteFailedTestAndSerialNumber(await enterShutdownMode.ShutDownDevice(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.MeasureShutdownCurrentConsumption:
//                        return await WriteFailedTestAndSerialNumber(await measurementShutdownCurrentConsumption.MeasureShutdown(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.SerialNumberAssignment:
//                        return await WriteFailedTestAndSerialNumber(await assignSerialNumber.AssignSerial(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.PrintLabel:
//                        return await WriteFailedTestAndSerialNumber(await printLabelWithSerialNumber.PrintLabel(testResult, testID), testID);

//                    //FFO Tests
//                    case EFDataAccessLibrary.Enums.Tests.FFOCheckInternalTemperature:
//                        _gpioOrchestrator.InitializeGpioPinsForTest();
//                        await InitializeDatabase(testID, OperatorID);

//                        return await ffoCheckInternalTemperature.CheckTheInternalTemperature(testResult, testID);

//                    case EFDataAccessLibrary.Enums.Tests.FFODisableReadOutProtection:
//                        var disablReadOutProtectionResult = await ffoDisableReadOutProtection.DisableReadOutProtection(testResult, testID);
//                        await SaveSerialNumberToDB(disablReadOutProtectionResult, testID);
//                        return disablReadOutProtectionResult;

//                    case EFDataAccessLibrary.Enums.Tests.FFOFlashFirmware:
//                        return await WriteFailedTestAndSerialNumber(await fFoFlashFirmwareToDevice.FlashDevice(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.FFOCalibrateTemperature:
//                        return await WriteFailedTestAndSerialNumber(await ffoConfigureTemperatureOffset.TuneTemperature(testResult, testID), testID);

//                    case EFDataAccessLibrary.Enums.Tests.FFOEnableReadOutProtection:
//                        return await WriteFailedTestAndSerialNumber(await ffoEnableReadOutProtection.EnableReadOutProtection(testResult, testID), testID);

//                    default:
//                        throw new Exception("The specified test was not found");
//                }
//            }
//            catch (STLinkTimeoutException e)
//            {
//                //Toggle the internal power to reset the st-link
//                _gpioOrchestrator.ToggleInternalUSBPower();

//                _logger.LogError($"ST-Link is unresponsive  | Command sent: {e.Message}");
//                testResult.Result = "ST-Link timed out. If the problem persists please do a hard reset of the jig";
//                testResult.TestStatus = TestStatus.Failed;

//                await WriteFailedTestAndSerialNumber(testResult, testID);

//                return testResult;
//            }
//            catch (Exception e)
//            {
//                //Log the error to the DB and set the test result to stop the test
//                _logger.LogError(e.ToString());
//                testResult.Result = "Exception occured";
//                testResult.TestStatus = TestStatus.Failed;

//                //Update the DB with the reason for the test failing
//                var failedTest = await _repo.GetTestById(testID);
//                failedTest.TestResult = "Error occurred";
//                failedTest.PassedTests = false;
//                failedTest.TestComplete = true;

//                var failedTestTestResult = await _repo.GetTestResultByTestId(testID);
//                await _repo.UpdateTest(failedTest);

//                await WriteFailedTestAndSerialNumber(testResult, testID);
//                return testResult;
//            }
//        }

//        private async Task SaveSerialNumberToDB(TestResultDTO result, Guid testID)
//        {
//            var test = await _repo.GetTestById(testID);

//            test.SerialNumber = result.SerialNumber;
//            test.Pac = result.Pac;
//            test.Key = result.Key;

//            await _repo.UpdateTest(test);
//        }

//        #region Process Failed Test
//        private async Task<TestResultDTO> WriteFailedTestAndSerialNumber(TestResultDTO result, Guid testToBeUpdatedId)
//        {
//            if (result.TestStatus == TestStatus.Failed)
//            {
//                var test = await _repo.GetTestById(testToBeUpdatedId);
//                if (test.SerialNumber.StartsWith($"DEADBEE") && !test.FailedSerialNumber.StartsWith("F"))
//                {
//                    _logger.LogInformation($"Assigning failed serial number. Current serial number is: {result.SerialNumber}");
//                    _gpioOrchestrator.ToggleExternalRFPower();
//                    //Toggle unit under test reset pin 
//                    _gpioOrchestrator.ToggleExternalRFReset();
//                    //Enable the st link
//                    _gpioOrchestrator.EnableStLink();
//                    //Wait for the device to restart
//                    Thread.Sleep(500);

//                    var serialNumber = await _stlinkHelper.GenerateFailedSerialNumber();
//                    await _stlinkHelper.WriteFailedSerialNumber(serialNumber);

//                    test.FailedSerialNumber = serialNumber;
//                    test.PassedTests = false;
//                    test.TestResult = result.Result;
//                    test.TestComplete = true;

//                    await _repo.UpdateTest(test);

//                    await _repo.UpdateTest(test);
//                }
//                else
//                {
//                    test.PassedTests = false;
//                    test.TestResult = result.Result;
//                    test.TestComplete = true;
//                    await _repo.UpdateTest(test);
//                }
//            }
//            else if (result.TestStatus == TestStatus.Passed && (result.Tests == EFDataAccessLibrary.Enums.Tests.PrintLabel || result.Tests == EFDataAccessLibrary.Enums.Tests.FFOEnableReadOutProtection))
//            {
//                //Write to test result if all of the tests passed
//                var test = await _repo.GetTestById(testToBeUpdatedId);
//                test.PassedTests = true;
//                test.TestResult = "Passed";
//                test.TestComplete = true;

//                await _repo.UpdateTest(test);
//            }
//            return result;
//        }
//        #endregion

//        #region Test Initialization
//        private async Task InitializeDatabase(Guid id, Guid OperatorID)
//        {
//            var newTest = new Test();
//            newTest.TestId = id;
//            newTest.UserId = OperatorID;
//            newTest.Factory = _jsonConfiguration.JigConfiguration.Factory;
//            newTest.JigName = _jsonConfiguration.JigConfiguration.JigName;
//            newTest.ProductName = _jsonConfiguration.JigConfiguration.ProductName;
//            newTest.ProductCode = _jsonConfiguration.JigConfiguration.ProductCode.ToString();
//            newTest.HardwareVersion = _jsonConfiguration.JigConfiguration.HardwareVersion;
//            newTest.FirmwareVersion = _jsonConfiguration.JigConfiguration.FirmwareVersion;
//            newTest.Assembly = _jsonConfiguration.JigConfiguration.Assembly;
//            newTest.Build = _jsonConfiguration.JigConfiguration.Build;
//            newTest.ProductionRun = _jsonConfiguration.JigConfiguration.ProductionRun;
//            newTest.ProductionBatch = _jsonConfiguration.JigConfiguration.ProductionBatch;
//            newTest.TestUtc = DateTime.UtcNow;
//            newTest.FailedSerialNumber = "";
//            newTest.SerialNumber = "";
//            newTest.Key = "";
//            newTest.Pac = "";
//            newTest.TestResult = "";

//            await _repo.AddTest(newTest);

//            var newTestResult = new TestResults
//            {
//                TestId = id,
//            };

//            await _repo.AddTestResult(newTestResult);
//        }

//        private List<TestResultDTO> IntitializeTestResults()
//        {
//            //DTO is data transfer object
//            var test = new List<TestResultDTO>();
//            string tempSerial = $"DEADBEE{_jsonConfiguration.JigConfiguration.JigNumber}";

//            if (!_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyMode)
//            {
//                //Firmware flash only mode is disable add the standard tests
//                _logger.LogWarning("The jig is in Standard Operating mode and will perform the standard tests");

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableCheckInternalTemperature)
//                {
//                    //Check internal temperature
//                    var CheckInternalTemperature = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.CheckInternalTemperature,
//                        TestName = "Check internal temperature",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"X<{_jsonConfiguration.TestThresholds.CheckInternalTemperature.MaxAmbientTemperature}",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(CheckInternalTemperature);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureBatteryInputVoltage)
//                {
//                    //Measure battery input voltage
//                    var MeasureBatteryInputVoltage = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureBatteryInputVoltage,
//                        TestName = "Measure battery input voltage",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureBatteryInputVoltage.MaxValue}",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(MeasureBatteryInputVoltage);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureProtectedInputVoltage)
//                {
//                    //Measure protected input voltage
//                    var MeasureProtectedInputVoltage = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureProtectedInputVoltage,
//                        TestName = "Measure protected input voltage",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureProtectedInputVoltage.MaxValue}",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(MeasureProtectedInputVoltage);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureRegulatedVoltage)
//                {
//                    //Measure regulated input voltage
//                    var MeasureRegulatedVoltage = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureRegulatedVoltage,
//                        TestName = "Measure regulated voltage",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureRegulatedVoltage.MaxValue}",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(MeasureRegulatedVoltage);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableCheckForSerialNumberExistence)
//                {
//                    //Check For SerialNumber Existence
//                    var CheckForSerialNumberExistence = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.CheckForSerialNumberExistance,
//                        TestName = "Check for serial numbed existence",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = tempSerial,
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(CheckForSerialNumberExistence);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureUnprogrammedCurrentConsumption)
//                {
//                    ////Measure unprogrammed current consumption
//                    var MeasureUnprogrammedCurrentConsumption = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureUnprogrammedCurrentConsumption,
//                        TestName = "Measure unprogrammend current consumption",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureUnprogrammedCurrent.MinValue}<X<{_jsonConfiguration.TestThresholds.MeasureUnprogrammedCurrent.MaxValue}",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(MeasureUnprogrammedCurrentConsumption);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableCheckReedSwitchStatus)
//                {
//                    //Check reed switch status
//                    var CheckReedSwitchStatus = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.CheckReedSwitchStatus,
//                        TestName = "Check reed switch status",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"1",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(CheckReedSwitchStatus);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableFlashFirmwareToMCU)
//                {
//                    //Flash firmware to mcu
//                    var FlashFirmware = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.FlashFirmwareToMCU,
//                        TestName = "Flash firmware to MCU",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(FlashFirmware);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableEEPROMAccessandStorageTest)
//                {
//                    //EEPROM access and storage test
//                    var EEPROMAccessAndStorageTest = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.EEPROMAccessAndStorageTest,
//                        TestName = "EEPROM access and storage test",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(EEPROMAccessAndStorageTest);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableCalibrateTemperatue)
//                {
//                    //Calibrate the temperature offset
//                    var CalibrateTemperatureOffset = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.CalibrateTemperature,
//                        TestName = "Calibrate temperature offset",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(CalibrateTemperatureOffset);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableRFCenterFrequencyTuning)
//                {
//                    //RF center frequency tuning
//                    var RFCenterFrequencyTuning = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.RFCenterFrequencyTuning,
//                        TestName = "RF center frequency tuning and check RF power levels",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(RFCenterFrequencyTuning);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableRSSICalibration)
//                {
//                    //RF receiver and RSSI calibration + current consumption
//                    var RFReceiverAndRSSICalibration = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.RSSICalibration,
//                        TestName = "RF receiver and RSSI calibration + current consumption",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(RFReceiverAndRSSICalibration);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableRFTransmissionPower)
//                {
//                    //RF transmission power, 22dBm + current consumption
//                    var RFTransmissionPower = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.RFTransmissionPower,
//                        TestName = "RF transmission power, 22dBm + current consumption",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete,
//                    };
//                    test.Add(RFTransmissionPower);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableEnterShutdownMode)
//                {
//                    //Enter shutdown mode
//                    var EnterShutdownMode = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.EnterShutdownMode,
//                        TestName = "Enter shutdown mode",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete,
//                    };
//                    test.Add(EnterShutdownMode);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableMeasureShutdownCurrentConsumption)
//                {
//                    //Measure shutdown current consumption
//                    var MeasureShutdownCurrentConsumption = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.MeasureShutdownCurrentConsumption,
//                        TestName = "Measure shutdown current consumption",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"{_jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MinShutdownCurrentConsumption}<X<{_jsonConfiguration.TestThresholds.MeasureShutdownCurrentConsumption.MaxShutdownCurrentConsumption}",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(MeasureShutdownCurrentConsumption);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisableSerialNumberAssignment)
//                {
//                    //assign serial number
//                    var SerialNumberAssignment = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.SerialNumberAssignment,
//                        TestName = "Assign serial number",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(SerialNumberAssignment);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableStandardTests.EnableDisablePrintLabel)
//                {
//                    //Print sticker
//                    var PrintSticker = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.PrintLabel,
//                        TestName = "Print label",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(PrintSticker);
//                }
//            }
//            else
//            {
//                //Firmware flash only mode is enabled, add the flash only mode tests
//                _logger.LogWarning("The jig is in Flash Firmware mode and will perform the flash firmware tests");

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOCheckInternalTemperature)
//                {
//                    //FFO Check Internal Temperature
//                    var FFOCheckInternalTemperature = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.FFOCheckInternalTemperature,
//                        TestName = "FFO Check Internal Temperature",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(FFOCheckInternalTemperature);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFODisableReadOutProtection)
//                {
//                    //FFO Disable Read Out Protection
//                    var FFODisableReadOutProtection = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.FFODisableReadOutProtection,
//                        TestName = "FFO Disable Read Out Protection",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(FFODisableReadOutProtection);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOFlashFirmware)
//                {
//                    //FFO Flash Firmware
//                    var FFOFlashFirmware = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.FFOFlashFirmware,
//                        TestName = "FFO Flash Firmware",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(FFOFlashFirmware);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOCalibrateTemperature)
//                {
//                    //FFO Calibrate Temperature
//                    var FFOCalibrateTemperature = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.FFOCalibrateTemperature,
//                        TestName = "FFO Calibrate Temperature",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(FFOCalibrateTemperature);
//                }

//                if (_jsonConfiguration.EnableDisableTests.EnableDisableFirmwareFlashOnlyModeTests.FFOEnableReadOutProtection)
//                {
//                    //FFO Calibrate Temperature
//                    var FFOEnableReadOutProtection = new TestResultDTO
//                    {
//                        Tests = EFDataAccessLibrary.Enums.Tests.FFOEnableReadOutProtection,
//                        TestName = "FFO Enable Read Out Protection",
//                        SerialNumber = tempSerial,
//                        Pac = "",
//                        Key = "",
//                        ExpectedOutcome = $"0",
//                        Result = string.Empty,
//                        TestStatus = TestStatus.Incomplete
//                    };
//                    test.Add(FFOEnableReadOutProtection);
//                }
//            }

//            _logger.LogInformation("The following tests have been configured to run:");
//            foreach (var value in test)
//            {
//                _logger.LogInformation("{0}", value.TestName);
//            }

//            return test;
//        }
//        #endregion
//    }
//}
