using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class TestResults
{
    [Key]
    public Guid TestResultId { get; set; }

    [ForeignKey("TestId")]
    public Guid TestId { get; set; }

    // existing columns (unchanged)
    public float InternalTemperature { get; set; }
    public float ExternalTemperature { get; set; }
    public int BatteryVoltage { get; set; } = 0;
    public int VoltageMCU { get; set; } = 0;
    public int VoltageProtection { get; set; } = 0;
    public int ImaxUnprogrammed { get; set; } = 0;
    public bool ReedSwitchPresent { get; set; } = false;
    public bool EEPROMPresent { get; set; } = false;
    public float TemperatureOffset { get; set; } = 0;
    public int ImaxTX14 { get; set; } = 0;
    public int RFTXLevel14 { get; set; } = 0;
    public int RFFrequencyCorrection { get; set; } = 0;
    public int RFTXLevelLowPower { get; set; } = 0;
    public int RFRSSICorrection { get; set; } = 0;
    public int ImaxRX { get; set; } = 0;
    public int RFTXLevel22 { get; set; } = 0;
    public int ImaxTX22 { get; set; } = 0;
    public int ImaxShutdown { get; set; } = 0;

    // =========================
    // ✅ NEW COLUMNS (NULLABLE)
    // =========================

    public string? SFXSerialNumber { get; set; }
    public int ImaxRun { get; set; }
    public int SfxTxRSSI { get; set; }
    public int SfxTxCurrent { get; set; }
    public int SfxRxRSSI { get; set; }
    public int SfxRxCurrent { get; set; }
    public string? SFXFlashFirWare { get; set; }
    public string? SFXFirmwareVersion { get; set; }
    public string? BleMacAddress { get; set; }
    public string? BleKey { get; set; }
    public string? BleFirmWareBuild { get; set; }   
  
    public int BleAdvertiseRSSI { get; set; }
    public int BleAdvertiseCurrent { get; set; }
    public int DeepSleepCurrent { get; set; }
    public int HibernationCurrent { get; set; }
    public string? BLEEncryptionKey { get; set; }
}


// Ignore Spelling: Unprogrammed Imax

//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace EFDataAccessLibrary.Models
//{
//    public class TestResults
//    {
//        [Key]
//        public Guid TestResultId { get; set; }

//        [ForeignKey("TestId")]
//        public Guid TestId { get; set; }
//        public float InternalTemperature { get; set; }
//        public float ExternalTemperature { get; set; }
//        public int BatteryVoltage { get; set; } = 0;
//        public int VoltageMCU { get; set; } = 0;
//        public int VoltageProtection { get; set; } = 0;
//        public int ImaxUnprogrammed { get; set; } = 0;
//        public bool ReedSwitchPresent { get; set; } = false;
//        public bool EEPROMPresent { get; set; } = false;
//        public float TemperatureOffset { get; set; } = 0;
//        public int ImaxTX14 { get; set; } = 0;
//        public int RFTXLevel14 { get; set; } = 0;
//        public int RFFrequencyCorrection { get; set; } = 0;
//        public int RFTXLevelLowPower { get; set; } = 0;
//        public int RFRSSICorrection { get; set; } = 0;
//        public int ImaxRX { get; set; } = 0;
//        public int RFTXLevel22 { get; set; } = 0;
//        public int ImaxTX22 { get; set; } = 0;
//        public int ImaxShutdown { get; set; } = 0;


//        //From here is all the new columns
//        public string SFXSerialNumber { get; set; }
//        public int ImaxRun { get; set; } = 0;
//        public int SfxTxRSSI { get; set; } = 0;
//        public int SfxTxCurrent { get; set; } = 0;
//        public int SfxRxRSSI { get; set; } = 0;
//        public int SfxRxCurrent { get; set; } = 0;
//        public string SFXFlashFirWare { get; set; }
//        public string SFXFirmwareVersion { get; set; }
//        public string BleMacAddress { get; set; }
//        public string BleKey { get; set; }
//        public string BleFirmWareBuild { get; set; }
//        public int BleAdvertiseRSSI { get; set; } = 0;
//        public int BleAdvertiseCurrent { get; set; } = 0;
//        public int DeepSleepCurrent { get; set; } = 0;
//        public int HibernationCurrent { get; set; } = 0;
//        public string BLEEncryptionKey { get; set; }

//    }
//}
