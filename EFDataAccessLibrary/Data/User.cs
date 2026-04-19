using EFDataAccessLibrary.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EFDataAccessLibrary.Data
{
    public class User
    {
        public Guid UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public UserTypes UserTypes { get; set; } = UserTypes.TestUser;
        public DateTime CreatedAt { get; set; }

        //[Key]
        //[Required]
        //public Guid UserId { get; set; }

        //[Required]
        //public string UserName { get; set; } = null!;

        //[Required]
        //public string Password { get; set; } = null!;

        //public List<Test> Tests { get; set; } = new List<Test>();

        //public UserTypes UserTypes { get; set; } = UserTypes.Unkown;
    }
}
