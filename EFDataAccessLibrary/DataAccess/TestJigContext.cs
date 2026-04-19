using EFDataAccessLibrary.Models;
using Microsoft.EntityFrameworkCore;

namespace EFDataAccessLibrary.DataAccess
{
    public class TestJigContext : DbContext
    {
        public TestJigContext(DbContextOptions<TestJigContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Test> Tests { get; set; }
        public DbSet<TestResults> TestResults { get; set; }
        public DbSet<SerialPortConfiguration> SerialPortConfigurations { get; set; }
        public DbSet<Counter> Counter { get; set; }
        public DbSet<SerialNumber> SerialNumbers { get; set; }
    }
}
