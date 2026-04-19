using System;
using System.Collections.Generic;

namespace ASA110_Test_Jig.Models;

public partial class TestResult
{
    public Guid TestResultId { get; set; }

    public Guid TestId { get; set; }

    public double InternalTemperature { get; set; }

    public double ExternalTemperature { get; set; }

    public int BatteryVoltage { get; set; }

    public int VoltageMcu { get; set; }

    public int VoltageProtection { get; set; }

    public int ImaxUnprogrammed { get; set; }

    public int ReedSwitchPresent { get; set; }

    public int Eeprompresent { get; set; }

    public double TemperatureOffset { get; set; }

    public int ImaxTx14 { get; set; }

    public int Rftxlevel14 { get; set; }

    public int RffrequencyCorrection { get; set; }

    public int RftxlevelLowPower { get; set; }

    public int Rfrssicorrection { get; set; }

    public int ImaxRx { get; set; }

    public int Rftxlevel22 { get; set; }

    public int ImaxTx22 { get; set; }

    public int ImaxShutdown { get; set; }

    public double Dcs01enableDisableFieldMode { get; set; }

    public double Dcs01enableDisableFlashFirmwareToBtmcu { get; set; }

    public double Dcs01enableDisableFlashFirmwareToSfxMcu { get; set; }

    public double Dcs01enableDisableMeasureLowPowerCurrentConsumption { get; set; }

    public double Dcs01enableDisableMeasureProtectedInputVoltage { get; set; }

    public double Dcs01enableDisablePrintLabel { get; set; }

    public double Dcs01enableDisableRssicalibration { get; set; }

    public double Dcs01enableDisableReadBtbeaconMode { get; set; }

    public double Dcs01enableDisableReadBtfirmwareVersionOld { get; set; }

    public double Dcs01enableDisableReadBttestSuite { get; set; }

    public double Dcs01readSigfoxFirmwareVersionOld { get; set; }

    public double Dcs01measureBatteryInputVoltage { get; set; }

    public double Dcs01measureLowPowerCurrentConsumption { get; set; }

    public double Dcs01measureRegulatedVoltage { get; set; }

    public int Dcs01measureUnprogrammedCurrentConsumption { get; set; }

    public double Dcs01rftransmissionPowerTxrssi { get; set; }

    public double Dsc01enableDisableCalibrateTemperatue { get; set; }

    public double Dsc01enableDisableCheckReedSwitchStatus { get; set; }

    public double Dsc01enableDisableEepromaccessandStorageTest { get; set; }

    public double Dsc01enableDisableRfcenterFrequencyTuning { get; set; }

    public string? Dcs01enableDisableReadBtMacAddress { get; set; }

    public string? Dcs01readBtKey { get; set; }

    public string? Dcs01readSigfoxFirmwareVersion { get; set; }

    public string? Dcs01readSigfoxSerialNumber { get; set; }

    public string? Dcs01enableDisableReadBtfirmwareVersion { get; set; }

    public double? Dcs01enableDisableCheckInternalTemperature { get; set; }

    public int? Dcs01enableDisableEnterShutdownMode { get; set; }

    public string? Dsc01enableDisableSerialNumberAssignment { get; set; }

    public double? Dcs01batteryInputVoltage { get; set; }

    public double? Dcs01protectedInputVoltage { get; set; }

    public double? Dcs01regulatedVoltage { get; set; }

    public double? Dcs01unprogrammedCurrentConsumption { get; set; }

    public double? Dcs01lowPowerCurrentConsumption { get; set; }

    public virtual Test Test { get; set; } = null!;
}
