using System;
using System.Collections.Generic;

namespace ASA110_Test_Jig.Models;

public partial class SerialPortConfiguration
{
    public int SerialPortType { get; set; }

    public string SerialPort { get; set; } = null!;

    public int BaudRate { get; set; }

    public int Parity { get; set; }

    public int DataBits { get; set; }

    public int StopBit { get; set; }

    public int ReadTimeout { get; set; }

    public int WriteTimeout { get; set; }

    public string EndOfMessage { get; set; } = null!;

    public int WaitForMessageTimeout { get; set; }
}
