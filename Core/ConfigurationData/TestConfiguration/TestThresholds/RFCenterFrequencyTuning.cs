namespace Core.ConfigurationData.TestConfiguration.TestThresholds
{
    public class RFCenterFrequencyTuning
    {
        public int ConstantWaveRequiredRFPower { get; set; }
        public int ConstantWaveRFPowerNormalizationValue { get; set; }

        public int MaxConstantWaveCurrentConsumption { get; set; }
        public int MinConstantWaveCurrentConsumption { get; set; }
        public int ConstantWaveCurrentConsumptionNormalizationValue { get; set; }

        public int CenterFrequency { get; set; }
        public int MaxAmountOfFrequencyDeviationsAfterTuning { get; set; }
    }
}
