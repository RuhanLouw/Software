using Core.ConfigurationData;
using Core.Helpers;
using EFDataAccessLibrary.DataAccess;
using EFDataAccessLibrary.Models;

namespace MSTests.DBSeeding
{
    [TestClass]
    public class SeedTestResults
    {
        private TestJigContext _context = null!;
        private JSONConfiguration _jsonConfiguration = null!;
        Guid testGuid = Guid.Parse("92BC58A5-4373-4ED0-8446-B7EF69441540");
        string testerUsername = "Marco";

        [TestInitialize]
        public void Initialize()
        {
            _context = new TestJigContext("Data Source=D:\\TestJig2.0\\Data\\Database\\TestJig.db");
            _jsonConfiguration = JSONHelper.GetConfiguration("D:\\TestJig2.0\\Data\\Configuration\\Configuration.json");
        }

        [TestMethod]
        public void SeedTest()
        {
            var userctx = _context.Users.Where(x => x.UserName == testerUsername).First();

            var test = new Test
            {
                TestId = testGuid,
                UserId = userctx.UserId,
                JigName = _jsonConfiguration.JigName,
                JigNumber = _jsonConfiguration.JigNumber,
                ProductName = _jsonConfiguration.ProductName,
                ProductCode = _jsonConfiguration.ProductCode,
                HardwareVersion = _jsonConfiguration.HardwareVersion,
                FirmwareVersion = _jsonConfiguration.FirmwareVersion,
                Assembly = _jsonConfiguration.Assembly,
                Build = _jsonConfiguration.Build,
                ProductionRun = _jsonConfiguration.ProductionRun,
                ProductionBatch = _jsonConfiguration.ProductionBatch,
                TestUtc = DateTime.UtcNow,
                ReportedUtc = DateTime.UtcNow,
                TestResult = "Passed",
                FailedSerialNumber = "F0000001",
                SerialNumber = "FEDCBA98",
                Pac = "5445535420504143",
                Key = "0123456789ABCDEF0123456789ABCDEF",
                SyncStatus = false,
                TestComplete = true,
                Factory = _jsonConfiguration.Factory,
                PassedTests = true
            };

            _context.Add(test);
            _context.SaveChanges();
        }

        [TestMethod]
        public void SeedTestResult()
        {
            var test = _context.TestResults.Where(x => x.TestId == testGuid).First();

            test.InternalTemperature = 22;
            test.ExternalTemperature = 20;
            test.BatteryVoltage = 4000;
            test.VoltageMCU = 4000;
            test.VoltageProtection = 4000;
            test.ImaxUnprogrammed = 13;
            test.ReedSwitchPresent = true;
            test.EEPROMPresent = true;
            test.ImaxTX14 = 44;
            test.RFTXLevel14 = -35;
            test.RFFrequencyCorrection = 22000;
            test.RFTXLevelLowPower = -63;
            test.RFRSSICorrection = 2;
            test.ImaxRX = 10;
            test.RFTXLevel22 = -45;
            test.ImaxTX22 = 85;
            test.ImaxShutdown = 4;

            _context.Update(test);
            _context.SaveChanges();
        }
    }
}
