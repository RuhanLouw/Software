using System;
using System.Collections.Generic;

namespace ASA110_Test_Jig.Models;

public partial class Test
{
    public Guid TestId { get; set; }

    public decimal Assembly { get; set; }

    public decimal Build { get; set; }

    public string Factory { get; set; } = null!;

    public string FailedSerialNumber { get; set; } = null!;

    public decimal FirmwareVersion { get; set; }

    public string HardwareVersion { get; set; } = null!;

    public string JigName { get; set; } = null!;

    public int JigNumber { get; set; }

    public string Key { get; set; } = null!;

    public string Pac { get; set; } = null!;

    public int PassedTests { get; set; }

    public string ProductName { get; set; } = null!;

    public int ProductionBatch { get; set; }

    public int ProductionRun { get; set; }
    public DateTime TestUtc { get; set; } = new DateTime();

    public DateTime ReportedUtc { get; set; }

    public string SerialNumber { get; set; } = null!;

    public int SyncStatus { get; set; }

    public int TestComplete { get; set; }

    public string TestResult { get; set; } = null!;    

    public Guid UserId { get; set; }

    public int? ProductCode { get; set; }

    public virtual ICollection<TestResult> TestResults { get; set; } = new List<TestResult>();

    public virtual User User { get; set; } = null!;
}
