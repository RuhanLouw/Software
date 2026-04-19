using Core.Repositories;
using EFDataAccessLibrary.Enums;
using System.Diagnostics;
using System.IO.Ports;
using System.Text;

namespace Core.Adapters
{
    public abstract class SerialAdapter
    {
        internal readonly SerialPort _serialPort;
        public readonly byte eoLine = 0xD;
        private readonly int _waitForMessageTimeout = 0;

        //Create a lock object
        private static readonly object lockObject = new object();

        public SerialAdapter(TestJigRepository repo, SerialPortTypes _serialPortTypes)
        {
            //* Create the serial port
            // Old behavior retained for traceability:
            // var serialPortConfiguration = repo.GetSerialPortConfiguration(_serialPortTypes).Result;
            // _waitForMessageTimeout = serialPortConfiguration.WaitForMessageTimeout;
            // _serialPort = new SerialPort(serialPortConfiguration.SerialPort, serialPortConfiguration.BaudRate, serialPortConfiguration.Parity, serialPortConfiguration.DataBits, serialPortConfiguration.StopBit)
            // {
            //     ReadTimeout = serialPortConfiguration.ReadTimeout,
            //     Encoding = Encoding.UTF8,
            //     WriteTimeout = serialPortConfiguration.WriteTimeout,
            //     NewLine = serialPortConfiguration.EndOfMessage
            // };

            var serialPortConfiguration = repo.GetSerialPortConfiguration(_serialPortTypes).Result;
            if (serialPortConfiguration == null)
            {
                throw new InvalidOperationException($"Missing serial port configuration for '{_serialPortTypes}'.");
            }

            _waitForMessageTimeout = serialPortConfiguration.WaitForMessageTimeout;
            _serialPort = new SerialPort(serialPortConfiguration.SerialPort, serialPortConfiguration.BaudRate, serialPortConfiguration.Parity, serialPortConfiguration.DataBits, serialPortConfiguration.StopBit)
            {
                ReadTimeout = serialPortConfiguration.ReadTimeout,
                Encoding = Encoding.UTF8,
                WriteTimeout = serialPortConfiguration.WriteTimeout,
                NewLine = serialPortConfiguration.EndOfMessage
            };
        }

        public bool SetBaud(int newBaud)
        {
            try
            {
                if (!_serialPort.IsOpen)
                {
                    _serialPort.Open();
                }

                _serialPort.BaudRate = newBaud;

                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool Open()
        {
            try
            {
                if (!_serialPort.IsOpen)
                {
                    _serialPort.Open();
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool Close()
        {
            try
            {
                if (_serialPort.IsOpen)
                {
                    _serialPort.Close();
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Write(string text)
        {
            _serialPort.Write(text);
        }

        public byte[] ReadLine()
        {
            WaitForMessage();
            var line = new List<byte>();
            byte b = 0;
            while (b != eoLine)
            {
                b = (byte)_serialPort.ReadByte();
                if (b != eoLine)
                {
                    line.Add(b);
                }
            }
            return line.ToArray();
        }

        public void FlushBuffer()
        {
            Open();
            _serialPort.DiscardOutBuffer();
            _serialPort.DiscardInBuffer();
            Close();
        }


        public byte[] ReadByteBuffer(byte? endFlag = null)
        {
            WaitForMessage();
            var byteList = new List<byte>();
            while (true)
            {
                try
                {
                    var readValue = (byte)_serialPort.ReadByte();

                    if (readValue == endFlag)
                    {
                        return byteList.ToArray();
                    }

                    byteList.Add(readValue);
                }
                catch (TimeoutException)
                {
                    return byteList.ToArray();
                }
            }
        }

        public void Dispose()
        {
            if (_serialPort.IsOpen)
            {
                _serialPort.Close();
            }
        }

        public void WaitForMessage()
        {
            var timer = new Stopwatch();
            timer.Start();
            int bytestoread = _serialPort.BytesToRead;
            while (bytestoread <= 0)
            {
                Thread.Sleep(2);
                bytestoread = _serialPort.BytesToRead;
                if (timer.ElapsedMilliseconds > _waitForMessageTimeout)
                {
                    throw new TimeoutException("Bytes to read is 0 / Fatal error executing serial command");
                }
            }

        }


    }
}


//using Core.Repositories;
//using EFDataAccessLibrary.Enums;
//using System.Diagnostics;
//using System.IO.Ports;
//using System.Text;

//namespace Core.Adapters
//{
//    public abstract class SerialAdapter
//    {
//        internal readonly SerialPort _serialPort;
//        public readonly byte eoLine = 0xD;
//        private readonly int _waitForMessageTimeout = 0;

//        //Create a lock object
//        private static readonly object lockObject = new object();

//        public SerialAdapter(TestJigRepository repo, SerialPortTypes _serialPortTypes)
//        {
//            //* Create the serial port
//            var serialPortConfiguration = repo.GetSerialPortConfiguration(_serialPortTypes).Result;
//            _waitForMessageTimeout = serialPortConfiguration.WaitForMessageTimeout;
//            _serialPort = new SerialPort(serialPortConfiguration.SerialPort, serialPortConfiguration.BaudRate, serialPortConfiguration.Parity, serialPortConfiguration.DataBits, serialPortConfiguration.StopBit)
//            {
//                ReadTimeout = serialPortConfiguration.ReadTimeout,
//                Encoding = Encoding.UTF8,
//                WriteTimeout = serialPortConfiguration.WriteTimeout,
//                NewLine = serialPortConfiguration.EndOfMessage
//            };
//        }

//        public bool Open()
//        {
//            try
//            {
//                if (!_serialPort.IsOpen)
//                {
//                    _serialPort.Open();
//                }

//                return true;
//            }
//            catch
//            {
//                return false;
//            }
//        }

//        public bool Close()
//        {
//            try
//            {
//                if (_serialPort.IsOpen)
//                {
//                    _serialPort.Close();
//                }

//                return true;
//            }
//            catch
//            {
//                return false;
//            }
//        }

//        public void Write(string text)
//        {
//            _serialPort.Write(text);
//        }

//        public byte[] ReadLine()
//        {
//            WaitForMessage();
//            var line = new List<byte>();
//            byte b = 0;
//            while (b != eoLine)
//            {
//                b = (byte)_serialPort.ReadByte();
//                if (b != eoLine)
//                {
//                    line.Add(b);
//                }
//            }
//            return line.ToArray();
//        }

//        public void FlushBuffer()
//        {
//            Open();
//            _serialPort.DiscardOutBuffer();
//            _serialPort.DiscardInBuffer();
//            Close();
//        }


//        public byte[] ReadByteBuffer(byte? endFlag = null)
//        {
//            WaitForMessage();
//            var byteList = new List<byte>();
//            while (true)
//            {
//                try
//                {
//                    var readValue = (byte)_serialPort.ReadByte();

//                    if (readValue == endFlag)
//                    {
//                        return byteList.ToArray();
//                    }

//                    byteList.Add(readValue);
//                }
//                catch (TimeoutException)
//                {
//                    return byteList.ToArray();
//                }
//            }
//        }

//        public void Dispose()
//        {
//            if (_serialPort.IsOpen)
//            {
//                _serialPort.Close();
//            }
//        }

//        public void WaitForMessage()
//        {
//            var timer = new Stopwatch();
//            timer.Start();
//            int bytestoread = _serialPort.BytesToRead;
//            while (bytestoread <= 0)
//            {
//                Thread.Sleep(2);
//                bytestoread = _serialPort.BytesToRead;
//                if (timer.ElapsedMilliseconds > _waitForMessageTimeout)
//                {
//                    throw new TimeoutException("Bytes to read is 0");
//                }
//            }

//        }
//    }
//}
