namespace EFDataAccessLibrary.Enums
{
    public enum Tests
    {
        //Revised test sequence
        
        //Standard Tests:
        CheckInternalTemperature = 0,
        MeasureBatteryInputVoltage,
        MeasureProtectedInputVoltage,
        MeasureRegulatedVoltage,
        SFXSerialNumber,
        ImaxRun,
        SfxTxRSSI,
        sfxRxRSSI,
        SfxTxCurrent,
        SFXFlashFirWare,
        SFXFirmwareVersion,
        BleMacAddress,
        ReadBLEKey,
        WriteBLEFirmware,
        BleFirmWareBuild,
        BleAdvertiseRSSI,
        BleAdvertiseCurrent,
        DeepSleepCurrent,
        HibernationCurrent,
        EnableDisableBLEEncryptionKey,
        EnableDisablePrintMacLabel,
        BLEPackage,
        BLEAssignHubbleKey,
        BleFieldMode,

        CheckForSerialNumberExistance,
        EnableDisableMeasureUnprogrammedCurrentConsumption,
        CheckReedSwitchStatus,
        FlashFirmwareToMCU,
        EEPROMAccessAndStorageTest,
        CalibrateTemperature,
        RFCenterFrequencyTuning,
        RSSICalibration,
        RFTransmissionPower,
        EnterShutdownMode,
        MeasureShutdownCurrentConsumption,
        SerialNumberAssignment,
        PrintLabel,
        SfxRxCurrent,
        PrintLabelWithSerialNumber,
        EnableDisableImaxRX,

        //check from here
         EnableDisableBatteryInputVoltage,
        EnableDisableMeasureProtectedInputVoltage,
        EnableDisableMeasureRegulatedVoltage,
        EnableDisableCheckForSerialNumberExistence,
        ReadBLEMACandKeyAddress,

        VoltageMCU,
        VoltageProtection,
        PrintMacLabel,
        EnableDisablePrintLabel,
        EnableDisableRFTXLevel22,
        EnableDisableImaxTX22,
        EnableDisableRSSICalibration,
        EnableDisableImaxR,
        EnableDisableFlashFirmwareToMCU,
        EnableDisableReadFirmwareFromMCU,
       // EnableDisableBLEPackage,
        EnableDisableBleAdvertiseRSSI,
        EnableDisableBleAdvertiseCurrent,
       EnableDisableDeepSleepCurrent,
        //EnableDisableHibernationCurrent,
       // DCS01PrintMacIcasa,
        //ReadBLEMac,

        // EnableDisableImaxRX,

        //Firmware Flash Only Mode Tests:
        FFOCheckInternalTemperature,
        FFODisableReadOutProtection,
        FFOFlashFirmware,
        FFOCalibrateTemperature,
        FFOEnableReadOutProtection
    }
}
