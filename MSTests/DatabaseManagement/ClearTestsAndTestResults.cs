using EFDataAccessLibrary.DataAccess;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MSTests.DatabaseManagement
{
    [TestClass]
    public class ClearTestsAndTestResults
    {
        public TestJigContext _context = new TestJigContext("Data Source=D:\\TestJig2.0\\Data\\Database\\TestJig.db");
        [TestMethod]
        public void ClearResults()
        {
            var ctx = _context.TestResults.ToList();

            foreach (var item in ctx)
            { 
                _context.TestResults.Remove(item);
                _context.SaveChanges();
            }
        }

        [TestMethod]
        public void ClearTests() 
        {
            var ctx = _context.Tests.ToList();

            foreach (var item in ctx)
            {
                _context.Tests.Remove(item);
                _context.SaveChanges();
            }
        } 

    }
}
