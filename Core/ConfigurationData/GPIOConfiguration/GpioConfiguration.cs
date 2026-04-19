namespace Core.ConfigurationData.GPIOConfiguration
{
    public class GpioConfiguration
    {
        /// <summary>
        /// Switch between high and low current mode.
        /// </summary>
        public CurrentConsumptionSwitch CurrentConsumptionSwitch { get; set; } = new CurrentConsumptionSwitch();
        public ExternalRFUnitPower ExternalRFUnitPower { get; set; } = new ExternalRFUnitPower();
        public ExternalRFUnitReset ExternalRFUnitReset { get; set; } = new ExternalRFUnitReset();
        public InternalRFBoardReset InternalRFBoardReset { get; set; } = new InternalRFBoardReset();
        public InternalUsbPower InternalUsbPower { get; set; } = new InternalUsbPower();
        public LidSwitch LidSwitch { get; set; } = new LidSwitch();
        public ReedSwitch ReedSwitch { get; set; } = new ReedSwitch();
        public Stm32MiniEnableLine Stm32MiniEnableLine { get; set; } = new Stm32MiniEnableLine();
        public SystemFansSwitch SystemFansSwitch { get; set; } = new SystemFansSwitch();
    }
}
