namespace Core.ConfigurationData.TestConfiguration.TestThresholds
{
    public class TestThresholds
    {
        public CheckInternalTemperature CheckInternalTemperature { get; set; } = new CheckInternalTemperature();
        public MeasureBatteryInputVoltage MeasureBatteryInputVoltage { get; set; } = new MeasureBatteryInputVoltage();
        public MeasureProtectedInputVoltage MeasureProtectedInputVoltage { get; set; } = new MeasureProtectedInputVoltage();
        public MeasureRegulatedVoltage MeasureRegulatedVoltage { get; set; } = new MeasureRegulatedVoltage();
        public MeasureUnprogrammedCurrent MeasureUnprogrammedCurrent { get; set; } = new MeasureUnprogrammedCurrent();
        public ConfigureTemperatureOffset ConfigureTemperatureOffset { get; set; } = new ConfigureTemperatureOffset();
        public RFCenterFrequencyTuning RFCenterFrequencyTuning { get; set; } = new RFCenterFrequencyTuning();
        public RFReceiverAndRSSICalibration RFReceiverAndRSSICalibration { get; set; } = new RFReceiverAndRSSICalibration();
        public RFTransmissionPower RFTransmissionPower { get; set; } = new RFTransmissionPower();
        public BLETransmissionPower BLETransmissionPower { get; set; } = new BLETransmissionPower();
        public MeasureShutdownCurrentConsumption MeasureShutdownCurrentConsumption { get; set; } = new MeasureShutdownCurrentConsumption();

        public BDeepSleepCurrent BDeepSleepCurrent { get; set; } = new BDeepSleepCurrent();

        public BLEHibernationCurrent BLEHibernationCurrent { get; set; } = new BLEHibernationCurrent();
        public CurrentConsumptionConfiguration CurrentConsumptionConfiguration { get; set; } = new CurrentConsumptionConfiguration();
        public BleBeaconCurrent BleBeaconCurrent { get; set; } = new BleBeaconCurrent();
    }
}
