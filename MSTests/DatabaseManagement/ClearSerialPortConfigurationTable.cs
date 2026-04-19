using EFDataAccessLibrary.DataAccess;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MSTests.DatabaseManagement
{
    [TestClass]
    public class ClearSerialPortConfigurationTable
    {
        public TestJigContext _context = new TestJigContext("Data Source=D:\\TestJig2.0\\Data\\Database\\TestJig.db");

        [TestMethod]
        public void ClearSerialPorts()
        { 
            var ctx = _context.SerialPortConfigurations.ToList();

            foreach (var port in ctx) 
            {
                _context.SerialPortConfigurations.Remove(port);
                _context.SaveChanges();
            }
        }
    }
}
