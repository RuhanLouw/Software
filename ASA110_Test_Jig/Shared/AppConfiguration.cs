using Core.ConfigurationData.GPIOConfiguration;
using Core.ConfigurationData.JigConfiguration;
using Core.ConfigurationData.TestConfiguration;
using Core.ConfigurationData.TestConfiguration.TestThresholds;
using Microsoft.AspNetCore.Components.Server;

namespace ASA110_Test_Jig.Shared
{
    public class AppSettings
    {

        public class RootAppSettings
        {
            public SerilogSettings Serilog { get; set; }
            public ConnectionStrings ConnectionStrings { get; set; }
            public JobSettings JobSettings { get; set; }
            public CircuitOptions CircuitOptions { get; set; }
            public AppConfiguration Configuration { get; set; }
        }

        public class SerilogSettings
        {
            public List<string> Using { get; set; }
            public SerilogMinimumLevel MinimumLevel { get; set; }
            public List<SerilogWriteTo> WriteTo { get; set; }
        }

        public class SerilogMinimumLevel
        {
            public string Default { get; set; }
            public Dictionary<string, string> Override { get; set; }
        }

        public class SerilogWriteTo
        {
            public string Name { get; set; }
            public Dictionary<string, object> Args { get; set; }
        }

        public class ConnectionStrings
        {
            public string DefaultConnection { get; set; }
        }

        public class CircuitOptions
        {
            public bool DetailedErrors { get; set; }
        }

        public class JobSettings
        {
            public bool ManageFansJobEnabled { get; set; }
            public bool SyncTestResultsJobEnabled { get; set; }
            public bool SyncUsedSerialNumbersJobEnabled { get; set; }
            public bool FetchNewSerialNumbersJobEnabled { get; set; }
        }

        public class AppConfiguration
        {
            public JigConfiguration JigConfiguration { get; set; }
            public OffsetCalculation OffsetCalculation { get; set; }
            public TestThresholds TestThresholds { get; set; }
            public FlashLocations FlashLocations { get; set; }
            public FilePaths FilePaths { get; set; }
            public GpioConfiguration GpioConfiguration { get; set; }
            public EnableDisableTests EnableDisableTests { get; set; }
        }

        public class JigConfiguration
        {
            public string MessageID { get; set; }
            public string Factory { get; set; }
            public string JigName { get; set; }
            public int JigNumber { get; set; }
            public string ProductName { get; set; }
            public decimal ProductCode { get; set; }
            public string ProductModel { get; set; }
            public string HardwareVersion { get; set; }
            public string FirmwareVersion { get; set; }
            public int ProductionRun { get; set; }
            public int ProductionBatch { get; set; }
            public string AppName { get; set; }
            public string Assembly { get; set; }
            public string Build { get; set; }
            public int RFChannel { get; set; }
        }

        public class OffsetCalculation
        {
            public double AConstant { get; set; }
            public double BConstant { get; set; }
            public double CConstant { get; set; }
        }

        public class TestThresholds
        {
            public CheckInternalTemperature CheckInternalTemperature { get; set; }
            public VoltageRange MeasureBatteryInputVoltage { get; set; }
            public VoltageRange MeasureProtectedInputVoltage { get; set; }
            public VoltageRange MeasureRegulatedVoltage { get; set; }
            public CurrentRange MeasureUnprogrammedCurrent { get; set; }
            public ConfigureTemperatureOffset ConfigureTemperatureOffset { get; set; }
            public RFCenterFrequencyTuning RFCenterFrequencyTuning { get; set; }
            public RFReceiverAndRSSICalibration RFReceiverAndRSSICalibration { get; set; }
            public RFTransmissionPower RFTransmissionPower { get; set; }
            public MeasureShutdownCurrentConsumption MeasureShutdownCurrentConsumption { get; set; }

            public VoltageRange DCS01MeasureBatteryInputVoltage { get; set; }

            public RegulatedVoltage  DCS01MeasureRegulatedVoltage { get; set; }
        }

        public class CheckInternalTemperature
        {
            public int MaxAmbientTemperature { get; set; }
            public int InternalTemperatureNormalizationValue { get; set; }
        }

        public class RegulatedVoltage
        {
            public int MaxValue { get; set; }
            public int MinValue { get; set; }
            public int Normalization { get; set; }
        }

        public class VoltageRange
        {
            public int MaxValue { get; set; }
            public int MinValue { get; set; }
            public int Normalization { get; set; }
        }

        public class CurrentRange
        {
            public int MaxValue { get; set; }
            public int MinValue { get; set; }
            public int Normalization { get; set; }
        }

        public class ConfigureTemperatureOffset
        {
            public int MaxTemperatureDeviationAfterTuning { get; set; }
            public int TemperatureNormalizationValue { get; set; }
        }

        public class RFCenterFrequencyTuning
        {
            public int ConstantWaveRequiredRFPower { get; set; }
            public int ConstantWaveRFPowerNormalizationValue { get; set; }
            public int MaxConstantWaveCurrentConsumption { get; set; }
            public int MinConstantWaveCurrentConsumption { get; set; }
            public int ConstantWaveCurrentConsumptionNormalizationValue { get; set; }
            public long CenterFrequency { get; set; }
            public int MaxAmountOfFrequencyDeviationsAfterTuning { get; set; }
        }

        public class RFReceiverAndRSSICalibration
        {
            public int RSSICalibrationCenter { get; set; }
            public int RSSIMaxAmountOfTuningAllowed { get; set; }
            public int RSSIMaxAmountOfDeviationAfterTuning { get; set; }
            public int RSSINormalizationValue { get; set; }
            public int ListenModeMaxCurrentConsumption { get; set; }
            public int ListenModeMinCurrentConsumption { get; set; }
            public int ListenModeCurrentConsumptionNormalizationValue { get; set; }
        }

        public class RFTransmissionPower
        {
            public int RFTransmissionMaxCurrentConsumption { get; set; }
            public int RFTransmissionMinCurrentConsumption { get; set; }
            public int RFTransmissionCurrentConsumptionNormalizationValue { get; set; }
            public int RFReceivingPowerLevelsNormalizationValue { get; set; }
            public int RFTransmissionMinPowerLevels { get; set; }
            public int RFTransmissionPowerLevelsNormalizationValue { get; set; }
        }

        public class MeasureShutdownCurrentConsumption
        {
            public int MaxShutdownCurrentConsumption { get; set; }
            public int MinShutdownCurrentConsumption { get; set; }
            public int ShutdownCurrentConsumptionNormalizationValue { get; set; }
        }

        public class FlashLocations
        {
            public string FlashSerialNumberAddress { get; set; }
            public string OTPSerialNumberAddress { get; set; }
        }

        public class FilePaths
        {
            public string PrintingScript { get; set; }
            public string ProductionTestingFirmware { get; set; }
            public string DeviceFirmware { get; set; }
            public string StLinkOutputFile { get; set; }
            public string SerilizeDeviceFile { get; set; }
            public string TempSerialNumberFile { get; set; }
            public string RewriteSerialNumberFile { get; set; }
        }

        public class GpioConfiguration
        {
            public GpioPin CurrentConsumptionSwitch { get; set; }
            public GpioPin ExternalRFUnitPower { get; set; }
            public GpioPin ExternalRFUnitReset { get; set; }
            public GpioPin InternalRFBoardReset { get; set; }
            public GpioPin InternalUsbPower { get; set; }
            public GpioPin LidSwitch { get; set; }
            public GpioPin ReedSwitch { get; set; }
            public GpioPin Stm32MiniEnableLine { get; set; }
            public GpioPin SystemFansSwitch { get; set; }
        }

        public class GpioPin
        {
            public int PinNumber { get; set; }
            public bool InvertLogic { get; set; }
        }

        public class EnableDisableTests
        {
            public bool EnableDisableFirmwareFlashOnlyMode { get; set; }
            public EnableDisableStandardTests EnableDisableStandardTests { get; set; }
            public EnableDisableFirmwareFlashOnlyModeTests EnableDisableFirmwareFlashOnlyModeTests { get; set; }
        }

        public class EnableDisableStandardTests
        {
            public bool EnableDisableCheckInternalTemperature { get; set; }
            public bool EnableDisableMeasureBatteryInputVoltage { get; set; }
            public bool EnableDisableMeasureProtectedInputVoltage { get; set; }
            public bool EnableDisableMeasureRegulatedVoltage { get; set; }
            public bool EnableDisableCheckForSerialNumberExistence { get; set; }
            public bool EnableDisableMeasureUnprogrammedCurrentConsumption { get; set; }
            public bool EnableDisableCheckReedSwitchStatus { get; set; }
            public bool EnableDisableFlashFirmwareToMCU { get; set; }
            public bool EnableDisableEEPROMAccessandStorageTest { get; set; }
            public bool EnableDisableCalibrateTemperatue { get; set; }
            public bool EnableDisableRFCenterFrequencyTuning { get; set; }
            public bool EnableDisableRSSICalibration { get; set; }
            public bool EnableDisableRFTransmissionPower { get; set; }
            public bool EnableDisableEnterShutdownMode { get; set; }
            public bool EnableDisableMeasureShutdownCurrentConsumption { get; set; }
            public bool EnableDisableSerialNumberAssignment { get; set; }
            public bool EnableDisablePrintLabel { get; set; }

            public bool DCS01MeasureBatteryInputVoltage { get; set; }

            public bool DCS01LowPowerCurrentConsumption { get; set; }

            public bool DCS01MeasureRegulatedVoltage { get; set; }
        }

        public class EnableDisableFirmwareFlashOnlyModeTests
        {
            public bool FFOCheckInternalTemperature { get; set; }
            public bool FFODisableReadOutProtection { get; set; }
            public bool FFOFlashFirmware { get; set; }
            public bool FFOCalibrateTemperature { get; set; }
            public bool FFOEnableReadOutProtection { get; set; }
            public bool FFOContinueTestIfValidSerialNumberIsOnBoard { get; set; }
        }




    }
}
