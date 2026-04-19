using EFDataAccessLibrary.DataAccess;
using EFDataAccessLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO.Ports;

namespace MSTests.DBSeeding
{
    [TestClass]
    public class SeedSerialPorts
    {
        private TestJigContext _context = null!;
        [TestInitialize]
        public void Initialize()
        {
            _context = new TestJigContext("Data Source=D:\\TestJig2.0\\Data\\Database\\TestJig.db");
        }

        [TestMethod]
        public void seedInternalRFBoard()
        {
            var board = new SerialPortConfiguration();

            board.SerialPortType = EFDataAccessLibrary.Enums.SerialPortTypes.InternalRFBoard;
            board.SerialPort = "/dev/ttyAML0";
            board.BaudRate = 115200;
            board.DataBits = 8;
            board.Parity = Parity.None;
            board.StopBit = StopBits.One;
            board.EndOfMessage = "\r";
            board.WaitForMessageTimeout = 1000;
            board.WriteTimeout = 500;
            board.ReadTimeout = 500;

            _context.SerialPortConfigurations.Add(board);
            _context.SaveChanges();
        }

        [TestMethod]
        public void seedExternalRFBoard()
        {
            var board = new SerialPortConfiguration();

            board.SerialPortType = EFDataAccessLibrary.Enums.SerialPortTypes.InternalPhoenixBoard;
            board.SerialPort = "/dev/ttyUSB0";
            board.BaudRate = 115200;
            board.DataBits = 8;
            board.Parity = Parity.None;
            board.StopBit = StopBits.One;
            board.EndOfMessage = "\r";
            board.WaitForMessageTimeout = 10_000;
            board.WriteTimeout = 1000;
            board.ReadTimeout = 1000;

            _context.SerialPortConfigurations.Add(board);
            _context.SaveChanges();
        }

        [TestMethod]
        public void seedInternalPhoenixBoard()
        {
            var board = new SerialPortConfiguration();

            board.SerialPortType = EFDataAccessLibrary.Enums.SerialPortTypes.ExternalRFBoard;
            board.SerialPort = "/dev/ttyACM0";
            board.BaudRate = 115200;
            board.DataBits = 8;
            board.Parity = Parity.None;
            board.StopBit = StopBits.One;
            board.EndOfMessage = "\r";
            board.WaitForMessageTimeout = 1000;
            board.WriteTimeout = 500;
            board.ReadTimeout = 500;

            _context.SerialPortConfigurations.Add(board);
            _context.SaveChanges();
        }
    }
}
