using Core.Adapters;
using Core.ConfigurationData;
using Microsoft.Extensions.Options;
using System.Device.Gpio;

namespace ASA110_Test_Jig.Orchestrator_s
{
    public class GPIOOrchestrator
    {
        private readonly ILogger<GPIOOrchestrator> _logger;
        private readonly JSONConfiguration _jsonConfiguration;

        public GPIOOrchestrator(ILogger<GPIOOrchestrator> logger, IOptions<JSONConfiguration> options)
        {
            _logger = logger;
            _jsonConfiguration = options.Value;
        }

        //Create a lock object
        private static readonly object lockObject = new object();

        #region Gpio Support Methods
        private void OpenInputPin(int pin)
        {
            try
            {
                GPIOAdapter.OpenPin(pin, PinMode.Input);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error while opening an input pin");
            }
        }

        private void OpenOutputPin(int pin, PinValue value)
        {
            try
            {
                GPIOAdapter.OpenPin(pin, PinMode.Output);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error While Opening an output pin");
            }
        }

        private void SetGPIOPinValue(int pin, PinValue value)
        {
            try
            {
                GPIOAdapter.Write(pin, value);
            }
            catch (InvalidOperationException)
            {
                //The pin is not open open it and try to write again
                OpenOutputPin(pin, value);
                GPIOAdapter.Write(pin, value);
            }
        }

        private void SetGPIOPinMode(int pin, PinMode pinMode)
        {
            try
            {
                GPIOAdapter.OpenPin(pin, pinMode);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error while setting GPIO pin mode");
                GPIOAdapter.DisposeAndReset();
                GPIOAdapter.OpenPin(pin, PinMode.Input);
            }
        }

        private PinValue GetGPIOValue(int pin)
        {
            var value = GPIOAdapter.GetPinValue(pin);
            return value;
        }

        /// <summary>
        /// This method as an optional parameter, it is the time that is waited before the port is toggled back. Changing this without the jig present is risky 
        /// and can cause the jig to be unreliable. In other words, Johan moenie slim probeer wees nie jy los die parameter uit haha
        /// </summary>
        /// <param name="pin"></param>
        /// <param name="value"></param>
        /// <param name="delay"></param>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        private void TogglePinValue(int pin, PinValue value, int delay = 1000)
        {
            lock (lockObject)
            {
                if (value == PinValue.High)
                {
                    SetGPIOPinValue(pin, PinValue.Low);
                    Thread.Sleep(delay);
                    SetGPIOPinValue(pin, PinValue.High);
                }
                else if (value == PinValue.Low)
                {
                    SetGPIOPinValue(pin, PinValue.High);
                    Thread.Sleep(delay);
                    SetGPIOPinValue(pin, PinValue.Low);
                }
                else
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }
            }
        }

        #endregion

        #region Pin Initialization
        public void InitializeGpioPinsForTest()
        {
            EnableInternalUSBPower();
            ToggleInternalRFReset();
            EnableExternalRFPower();
            ToggleExternalRFReset();
            EnableStLink();
        }

        public void InitializeStartupGpioPins()
        {
            EnableExternalRFPower();
            EnableExternalRFtReset();
            EnableStLink();
            EnableReedSwithToListen();
        }
        #endregion

        #region External RF Unit
        public void EnableExternalRFPower()
        {
            if (_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.PinNumber, PinValue.High);
            }
            else
            {
                //Red Board Jigs
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.PinNumber, PinValue.Low);
            }
        }

        public void DisableExternalRFUnitPower()
        {
            if (_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.PinNumber, PinValue.Low);
            }
            else
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.PinNumber, PinValue.High);
            }
        }

        public void ToggleExternalRFPower()
        {
            if (_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.InvertLogic)
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.PinNumber, PinValue.High, 900);
            }
            else
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitPower.PinNumber, PinValue.Low, 900);
            }
        }

        public void ToggleExternalRFReset()
        {
            if (_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.InvertLogic)
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.PinNumber, PinValue.High, 100);
            }
            else
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.PinNumber, PinValue.Low, 100);
            }
        }

        public void EnableExternalRFtReset()
        {
            if (_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.InvertLogic)
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.PinNumber, PinValue.High);
            }
            else
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.PinNumber, PinValue.Low);
            }
        }

        public void DisableUnitUnderTestReset()
        {
            if (_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.InvertLogic)
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.PinNumber, PinValue.Low);
            }
            else
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.ExternalRFUnitReset.PinNumber, PinValue.High);
            }
        }
        #endregion

        #region Internal RF Unit
        public void ToggleInternalRFReset()
        {
            if (_jsonConfiguration.GpioConfiguration.InternalRFBoardReset.InvertLogic)
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.InternalRFBoardReset.PinNumber, PinValue.High, 500);
            }
            else
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.InternalRFBoardReset.PinNumber, PinValue.Low, 500);
            }
        }
        #endregion

        #region Internal USB
        public void EnableInternalUSBPower()
        {
            if (_jsonConfiguration.GpioConfiguration.InternalUsbPower.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.InternalUsbPower.PinNumber, PinValue.High);
            }
            else
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.InternalUsbPower.PinNumber, PinValue.Low);
            }
        }

        public void DisableInternalUSBPower()
        {
            if (_jsonConfiguration.GpioConfiguration.InternalUsbPower.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.InternalUsbPower.PinNumber, PinValue.Low);
            }
            else
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.InternalUsbPower.PinNumber, PinValue.High);
            }
        }

        public void ToggleInternalUSBPower()
        {
            if (_jsonConfiguration.GpioConfiguration.InternalUsbPower.InvertLogic)
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.InternalUsbPower.PinNumber, PinValue.High, 2000);
            }
            else
            {
                TogglePinValue(_jsonConfiguration.GpioConfiguration.InternalUsbPower.PinNumber, PinValue.Low, 2000);
            }
        }
        #endregion

        #region Enable ST Link
        public void EnableStLink()
        {
            if (_jsonConfiguration.GpioConfiguration.Stm32MiniEnableLine.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.Stm32MiniEnableLine.PinNumber, PinValue.Low);
            }
            else
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.Stm32MiniEnableLine.PinNumber, PinValue.High);
            }
        }

        public void DisableStLink()
        {
            if (_jsonConfiguration.GpioConfiguration.Stm32MiniEnableLine.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.Stm32MiniEnableLine.PinNumber, PinValue.High);
            }
            else
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.Stm32MiniEnableLine.PinNumber, PinValue.Low);
            }
        }
        #endregion

        #region Reed Switch
        public void EnableReedSwithToListen()
        {
            OpenInputPin(_jsonConfiguration.GpioConfiguration.ReedSwitch.PinNumber);
        }

        public PinValue GetReedSwithValue()
        {
            if (_jsonConfiguration.GpioConfiguration.ReedSwitch.InvertLogic)
            {
                if (GetGPIOValue(_jsonConfiguration.GpioConfiguration.ReedSwitch.PinNumber) == PinValue.High)
                {
                    return PinValue.Low;
                }
                else
                {
                    return PinValue.High;
                }
            }
            else
            {
                return GetGPIOValue(_jsonConfiguration.GpioConfiguration.ReedSwitch.PinNumber);
            }
        }
        #endregion

        #region System Fans
        public void EnableSystemFans()
        {
            if (_jsonConfiguration.GpioConfiguration.SystemFansSwitch.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.SystemFansSwitch.PinNumber, PinValue.Low);
            }
            else
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.SystemFansSwitch.PinNumber, PinValue.High);
            }
        }

        public void DisableSystemFans()
        {
            if (_jsonConfiguration.GpioConfiguration.SystemFansSwitch.InvertLogic)
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.SystemFansSwitch.PinNumber, PinValue.High);
            }
            else
            {
                SetGPIOPinValue(_jsonConfiguration.GpioConfiguration.SystemFansSwitch.PinNumber, PinValue.Low);
            }
        }
        #endregion

        #region Lid Switch
        public void EnableLidSwithToListen()
        {
            OpenInputPin(_jsonConfiguration.GpioConfiguration.LidSwitch.PinNumber);
        }


        public PinValue GetLidSwithValue()
        {
            if (_jsonConfiguration.GpioConfiguration.LidSwitch.InvertLogic)
            {
                if (GetGPIOValue(_jsonConfiguration.GpioConfiguration.LidSwitch.PinNumber) == PinValue.High)
                {
                    return PinValue.Low;
                }
                else
                {
                    return PinValue.High;
                }
            }
            else
            {
                return GetGPIOValue(_jsonConfiguration.GpioConfiguration.LidSwitch.PinNumber);
            }
        }
        #endregion
    }

}

