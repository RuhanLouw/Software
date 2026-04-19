using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Classes
{
    public class SyncUsedSerialNumbersDTO
    {
        public string MessageID { get; set; }
        public string SerialNumber { get; set; }
        public string PacNumber { get; set; }
        public string Key { get; set; }
        public int ProductID {  get; set; }
        public int UsedCred {  get; set; }

    }
}
