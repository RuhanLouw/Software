using System;
using System.Device.Gpio;

namespace Core.Adapters
{
    public static class GPIOAdapter
    {
         private static GpioController _gpioController = new GpioController(PinNumberingScheme.Logical);

       // private static GpioController? _gpioController;

        static GPIOAdapter()
        {
            if (OperatingSystem.IsLinux())
            {
                _gpioController = new GpioController(PinNumberingScheme.Logical);
            }
        }


        public static void Write(int pinNumber, PinValue value)
        {
            _gpioController.Write(pinNumber, value);
        }

        public static void OpenPin(int pinNumber, PinMode mode)
        {
            _gpioController.OpenPin(pinNumber, mode);
        }

        public static void ClosePin(int pinNumber)
        {
            _gpioController.ClosePin(pinNumber);
        }

        public static PinValue GetPinValue(int pinNumber)
        {
            return _gpioController.Read(pinNumber);
        }

        public static PinMode GetPinMode(int pinNumber)
        {
            return _gpioController.GetPinMode(pinNumber);
        }

        public static void DisposeAndReset()
        {
            _gpioController.Dispose();
            _gpioController = new GpioController(PinNumberingScheme.Logical);
        }
    }
}




//using System;
//using System.Device.Gpio;

//namespace Core.Adapters
//{
//    public class GPIOAdapter : IDisposable
//    {
//        private static GpioController? _gpioController; // = new GpioController(PinNumberingScheme.Logical);

//        public static void Write(int pinNumber, PinValue value)
//        {
//            //_gpioController.Write(pinNumber, value);
//            EnsureController();
//            if (_gpioController != null)
//            {
//                if (!_gpioController.IsPinOpen(pinNumber))
//                    _gpioController.OpenPin(pinNumber, PinMode.Output);

//                _gpioController.Write(pinNumber, value);
//            }
//        }

//        public static void OpenPin(int pinNumber, PinMode mode)
//        {
//            EnsureController();
//            if (_gpioController != null && !_gpioController.IsPinOpen(pinNumber))
//            {
//                _gpioController.OpenPin(pinNumber, mode);
//            }

//            //_gpioController.OpenPin(pinNumber, mode);
//        }

//        public static void ClosePin(int pinNumber)
//        {
//            _gpioController.ClosePin(pinNumber);
//        }

//        public static PinValue GetPinValue(int pinNumber)
//        {
//            // return _gpioController.Read(pinNumber);
//            if (_gpioController != null && _gpioController.IsPinOpen(pinNumber))
//                return _gpioController.Read(pinNumber);

//            return PinValue.Low; // default if unavailable
//        }

//        public static PinMode GetPinMode(int pinNumber)
//        {
//            // return _gpioController.GetPinMode(pinNumber);
//            if (_gpioController != null && _gpioController.IsPinOpen(pinNumber))
//                return _gpioController.GetPinMode(pinNumber);

//            return PinMode.Input; // default
//        }

//        public static void DisposeAndReset()
//        {
//            _gpioController.Dispose();
//            _gpioController = new GpioController(PinNumberingScheme.Logical);
//        }

//        private void EnsureController()
//        {
//            if (_gpioController == null)
//            {
//                try
//                {
//                    _gpioController = new GpioController(PinNumberingScheme.Logical);
//                }
//                catch (Exception ex)
//                {
//                    // Log or handle
//                    Console.WriteLine($"GPIO initialization failed: {ex.Message}");
//                }
//            }
//        }


//        public void Dispose()
//        {
//            if (!_disposed)
//            {
//                _gpioController?.Dispose();
//                _gpioController = null;
//                _disposed = true;
//            }
//        }
//    }
//}

