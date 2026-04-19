using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.dtos
{
    public class FetchSerialNumberDTO
    {
        public string SerialNo { get; set; } = string.Empty;
        public string Pac { get; set; } = string.Empty;
        public string DecryptedKey { get; set; } = string.Empty;
    }
}
