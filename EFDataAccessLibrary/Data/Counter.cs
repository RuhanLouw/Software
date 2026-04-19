using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EFDataAccessLibrary.Data
{
    public class Counter
    {
        [Key]
        public int Id { get; set; }

        public int Count { get; set; } = 0;
    }
}
