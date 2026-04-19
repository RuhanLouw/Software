using Core.Adapters;
using EFDataAccessLibrary.DataAccess;

namespace MSTests.AdapterTests
{
    /// <summary>
    /// Class that check if commands return ok responses and compares values being set such as frequency center offset
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class SerialAdapterTester
    {

        private TestJigContext _context = null!;
        ExternalRFSerialAdapter rfAdapter = null!;
        private PhoenixSerialAdapter phoenixSerialAdapter = null!;
        private string _oKResponse = "0";

        [TestInitialize]
        public void Initialize()
        {
            //_context = new TestJigContext("Data Source=D:\\TestJig2.0\\Data\\Database\\TestJig.db");
            //rfAdapter = new RFSerialAdapter(_context, SerialPortTypes.InternalRFBoard);
            //phoenixSerialAdapter = new PhoenixSerialAdapter(_context, SerialPortTypes.InternalRFBoard);
        }

        [TestMethod]
        public void Login()
        {
            Assert.AreEqual(_oKResponse, rfAdapter.LoginToSerialDebugInterface("000000"));
        }

        [TestMethod]
        public void EnterProductionMode()
        {
            Assert.AreEqual("1", rfAdapter.EnterProductionMode());
        }

        [TestMethod]
        public void EppromTest()
        {
            string data = "DD";
            string returnVersion = "221";
            rfAdapter.WriteDataToEEPROM("CCCC", data);

            Assert.AreEqual(returnVersion, rfAdapter.ReadDataFromEEPROM("CCCC"));
        }

        [TestMethod]
        public void TestCWTransmission()
        {
            Assert.AreEqual(_oKResponse, rfAdapter.StartCWTransmission());
            Thread.Sleep(1000);
            Assert.AreEqual(_oKResponse, rfAdapter.StopCWTransmission());
        }


        [TestMethod]
        public void TestFrequencyOffset()
        {
            int offset = 200;

            rfAdapter.ConfigureFrequencyCalibrationOffset(offset);

            Assert.AreEqual(offset, rfAdapter.GetFrequencyOffset());
        }

        [TestMethod]
        public void TestTemperature()
        {
            Assert.IsNotNull(rfAdapter.GetTemperature());
        }

        [TestMethod]
        public void SendDataMessage()
        {
            Assert.AreEqual(_oKResponse, rfAdapter.SendDataMessage());
        }

        [TestMethod]
        public void SendDataMessageWithoutWaitingForAResponse()
        {
            rfAdapter.SendDataMessageWithoutWaitingForResponse();
        }

        [TestMethod]
        public void TestRSSIOffset()
        {
            int offset = 5;
            Assert.AreEqual(_oKResponse, rfAdapter.ConfigureRSSICalibration(offset));

            Assert.AreEqual(offset, rfAdapter.GetRSSIOffset());
        }

        [TestMethod]
        public void QueryProprietaryRFMessageQueue()
        {
            string emptyQueueValue = "-1";
            //The queue should be if no messages are received
            Assert.AreEqual(emptyQueueValue, rfAdapter.QueryProprietaryRFMessageQueue());
        }

        [TestMethod]
        public void EmptyProprietaryRFMessageQueue()
        {
            rfAdapter.EmptyProprietaryRFMessageQueue();
        }

        [TestMethod]
        public void TestSerialNumberGetAndSet()
        {
            string serialNumber = "FEDCBA98";

            Assert.AreEqual(serialNumber, rfAdapter.GetSerialNumber());
        }

        [TestMethod]
        public void TestProprietaryRFListenMode()
        {
            Assert.AreEqual(_oKResponse, rfAdapter.EnableProprietaryRFListenMode());
            Thread.Sleep(1000);
            Assert.AreEqual(_oKResponse, rfAdapter.DisableProprietaryRFListenMode());
        }

        [TestMethod]
        public void SerRFPowerLevels()
        {
            Assert.AreEqual(_oKResponse, rfAdapter.SetRFPowerLevels(-10));
        }

        public void GetOptionByteStatus()
        {
            Assert.AreEqual(_oKResponse, rfAdapter.GetOptionBytesSetStatus());
        }

        //[TestMethod]
        //public void PhoenixAdapterTest()
        //{ 
        //    phoenixSerialAdapter.Get3v3Voltage();
        //    phoenixSerialAdapter.GetBATVoltage();
        //    phoenixSerialAdapter.GetV_OPVoltage();
        //    phoenixSerialAdapter.GetAccurateCurrentMeasurement();
        //    phoenixSerialAdapter.GetCurrentMeasurement();
        //}
    }

}
