using System;
using System.Collections.Generic;

namespace ASA110_Test_Jig.Models;

public partial class User
{
    public Guid UserId { get; set; }

    public string UserName { get; set; } = null!;

    public string Password { get; set; } = null!;

    public int UserTypes { get; set; }

    public virtual ICollection<Test> Tests { get; set; } = new List<Test>();
}
