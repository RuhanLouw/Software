// Ignore Spelling: Utc

using EFDataAccessLibrary.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EFDataAccessLibrary.Data
{
    public class Test
    {
        [Key]
        public Guid TestId { get; set; }

        [ForeignKey("UserId")]

       // public string MessageID { get; set; }
        public Guid UserId { get; set; }

        public User User { get; set; }

        [Required]
        public string JigName { get; set; } = null!;

        [Required]
        public int JigNumber { get; set; }

        [Required]
        public string Factory { get; set; } = null!;

        [Required]
        public string ProductName { get; set; } = null!;

        [Required]
        public string ProductCode { get; set; } = null!;

        [Required]
        public string HardwareVersion { get; set; } = null!;

        [Required]
        public string FirmwareVersion { get; set; } = null!;

        [Required]
        public string Assembly { get; set; } = null!;

        [Required]
        public string Build { get; set; } = null!;

        [Required]
        public int ProductionRun { get; set; }

        [Required]
        public int ProductionBatch { get; set; }

        [Required]
        public DateTime TestUtc { get; set; } = new DateTime();

        [Required]
        public DateTime ReportedUtc { get; set; } = new DateTime();

        public string FailedSerialNumber { get; set; } = string.Empty;

        public string SerialNumber { get; set; } = null!;

        public string Pac { get; set; } = null!;

        public string Key { get; set; } = null!;

        public string TestResult { get; set; } = null!;

        public bool TestComplete { get; set; } = false;

        public bool PassedTests { get; set; } = false;

        public TestResults? TestResults { get; set; } = new TestResults();

        public bool SyncStatus { get; set; } = false;
        public int RFTXLevelLowPower { get; set; }

        //public string DCS01ReadBtMacAddress { get; set; }
    }
}
