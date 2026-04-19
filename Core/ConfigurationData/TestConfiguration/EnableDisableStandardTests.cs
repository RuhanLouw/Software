namespace Core.ConfigurationData.TestConfiguration
{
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

        public bool EnableDisablePrintMacLabel { get; set; }

        public bool EnableDisableBatteryInputVoltage { get; set; }
              
        public bool EnableDisableRFTXLevel22 { get; set; }

        public bool EnabledisableImaxTX22 { get; set; }

        public bool EnableDisableSfxTxRSSI { get; set; }
        public bool EnableDisableSfxRxRSSI { get; set; }

        public bool BleMacAddress {  get; set; }
        public bool ReadBLEKey { get; set; }

        public bool BleFirmWareBuild {  get; set; }
        // public bool ReadBLEMACandKeyAddress { get; set;  }

        public bool BLEAssignHubbleKey { get; set; }
        public bool BleFieldMode {  get; set; }
        public bool DeepSleepCurrent {  get; set; }

        public bool HibernationCurrent { get; set; }

        public bool EnableDisableImaxRX { get; set; }
        
        public bool EnableDisableReadFirmwareFromMCU { get; set; }
        public bool BLEPackage { get; set; }

        public bool WriteBLEFirmware {  get; set; }
        public bool EnableDisableBleAdvertiseRSSI { get; set; }
        public bool EnableDisableBleAdvertiseCurrent { get; set; }
        public bool EnableDisableDeepSleepCurrent { get; set; }

        public bool EnableDisableHibernationCurrent { get; set; }
         
        public bool EnableDisableBLEEncryptionKey { get; set; }

        public bool BLEFlashFirmware {  get; set; }
        public bool ImaxRun {  get; set; }

        public bool VoltageMCU {  get; set; }
        public bool VoltageProtection { get; set; }

       

    }
}
