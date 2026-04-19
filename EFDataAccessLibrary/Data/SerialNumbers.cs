using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace EFDataAccessLibrary.Data
{
    [Index(nameof(SerialNo), IsUnique = true)]
    [Index(nameof(SerialNumberFetched), IsUnique = false)]
    [Index(nameof(SerialNumberWrittenToOTP), IsUnique = false)]
    public class SerialNumber
    {
        [Key]
        [Required]
        public string SerialNo { get; set; } = null!;

        [Required]
        public string Pac { get; set; } = null!;

        [Required]

        public Guid Key { get; set; }
        //public string Key { get; set; } = null!;

        public bool SerialNumberFetched { get; set; } = false;

        public bool SerialNumberWrittenToOTP { get; set; } = false;

        public bool SyncStatus { get; set; } = false;
    }
}
