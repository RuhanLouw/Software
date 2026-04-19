using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EFDataAccessLibrary.Data
{
    public class TestResults
    {
        [Key]
        public Guid TestResultId { get; set; }

        [ForeignKey("TestId")]
        public Guid TestId { get; set; }
        public float InternalTemperature { get; set; } = 0;
        public float ExternalTemperature { get; set; } = 0;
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
        public int SigfoxCounter { get; set; } = 0;
        //DCS01 Data Model Changes
        public float? DCS01InternalTemperature { get; set; } = 0;
        public float? DCS01BattInpVoltage { get; set; } = 0;

        public float? DCS01ProtInpVoltage { get; set; } = 0;

        public float? DCS01RegVoltage { get; set; } = 0;

        public float? DCS01UnprogrammedCurrent { get; set; } = 0;

        public float? DCS01LowPowerCurrent { get; set; } = 0;

        public string? DCS01SigfoxSerialNumber { get; set; }

        public int? DSC01ReedSwitchStatus { get; set; } = 0;

        public int? DSC01EEPROMTest { get; set; } = 0;

        public float? DSC01CalTemp { get; set; } = 0;

        public float? DSC01RFCenterFreqTuning { get; set; } = 0;

        public float? DCS01RSSICalibration { get; set; } = 0;

        public float? DCS01RFTXRSSI { get; set; } = 0;

        public int? DCS01FlashFirmwareToSfxMCU { get; set; } = 0;

        public string? DCS01SigfoxFirmwareVersion { get; set; }

        public int? DCS01EnterShutdownMode { get; set; } = 0;

        public int? DCS01FlashFirmwareToBTMCU { get; set; } = 0;

        public string? DCS01ReadBtMacAddress { get; set; }

        public string? DCS01ReadBtKey { get; set; }

        public string? DCS01ReadBTFirmwareVersion { get; set; }

        


        //This is just a bunch of tests
        // public float DCS01EnableDisableReadBTTestSuite { get; set; } = 0;

        public float? DCS01ReadBTBeaconMode { get; set; } = 0;

        // public float? DCS01LowPowerCurrent { get; set; } = 0;

        public int? DCS01FieldMode { get; set; } = 0;

        public string? DSC01SerialNumberAssignment { get; set; }

        public int? DCS01PrintLabel { get; set; } = 0;
        // public string? DCS01SigfoxFirmwareVersion { get; set; }

        public int? DCS01PrintLabelWithMac { get; set; } = 0;


    }
}


