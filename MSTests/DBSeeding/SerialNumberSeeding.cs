using EFDataAccessLibrary.DataAccess;
using EFDataAccessLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MSTests.DBSeeding
{
    [TestClass]
    public class SerialNumberSeeding
    {
        private TestJigContext _context = null!;
        [TestInitialize]
        public void Initialize()
        {
            _context = new TestJigContext("Data Source=D:\\TestJig2.0\\Data\\Database\\TestJig.db");
        }

        [TestMethod]
        public void SeedSerializationInfo()
        {
            var serialInfo = new SerialNumber
            {
                SerialNo = "FEDCBA98",
                Pac = "5445535420504143",
                Key = "0123456789ABCDEF0123456789ABCDEF",
                SerialNumberFetched = false,
                SerialNumberWrittenToOTP = false,
                SyncStatus = false
            };
            _context.Add(serialInfo);
            _context.SaveChanges();
        }

        [TestMethod]
        public void SetSerialNumberUsedStatusToTrue()
        { 
            var ctx = _context.SerialNumbers.Where(x => x.SerialNo == "FEDCBA98").First();

            ctx.SerialNumberFetched = true;
            ctx.SerialNumberWrittenToOTP = true;

            _context.Update(ctx);
            _context.SaveChanges();
        }

        [TestMethod]
        public void SetSerialNumberUsedStatusToFalse()
        {
            var ctx = _context.SerialNumbers.Where(x => x.SerialNo == "FEDCBA98").First();

            ctx.SerialNumberFetched = false;
            ctx.SerialNumberWrittenToOTP = false;

            _context.Update(ctx);
            _context.SaveChanges();
        }
    }
}
