using System;
using System.Collections.Generic;

namespace ASA110_Test_Jig.Models;

public partial class SerialNumber
{
    public string SerialNo { get; set; } = null!;

    public string Pac { get; set; } = null!;

    public string Key { get; set; } = null!;

    public int SerialNumberFetched { get; set; }

    public int SerialNumberWrittenToOtp { get; set; }

    public int SyncStatus { get; set; }
}
