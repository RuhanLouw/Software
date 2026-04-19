using EFDataAccessLibrary.Enums;
using System.ComponentModel.DataAnnotations;
using System.IO.Ports;
using System.Text;

namespace EFDataAccessLibrary.Models
{
    public class SerialPortConfiguration
    {
        [Key]
        [Required]
        public SerialPortTypes SerialPortType { get; set; }

        [Required]
        public string SerialPort { get; set; } = null!;
        
        [Required]
        public int BaudRate { get; set; } = 0;

        [Required]
        public Parity Parity { get; set; }

        [Required]
        public int DataBits { get; set; }

        [Required]
        public StopBits StopBit { get; set; }

        [Required]
        public int ReadTimeout { get; set; }

        [Required]
        public int WriteTimeout { get; set; }

        [Required]
        public string EndOfMessage { get; set; } = null!;

        [Required]
        public int WaitForMessageTimeout { get; set; }

    }
}
