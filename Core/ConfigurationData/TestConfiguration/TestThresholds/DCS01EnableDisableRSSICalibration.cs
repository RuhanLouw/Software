

namespace Core.ConfigurationData.TestConfiguration.TestThresholds
{
    public class DCS01EnableDisableRSSICalibration
    {
        public int RSSICalibrationCenter { get; set; }
        public int RSSIMaxAmountOfTuningAllowed { get; set; }
        public int RSSIMaxAmountOfDeviationAfterTuning { get; set; }
        public int RSSINormalizationValue { get; set; }

        public int ListenModeMaxCurrentConsumption { get; set; }
        public int ListenModeMinCurrentConsumption { get; set; }
        public int ListenModeCurrentConsumptionNormalizationValue { get; set; }
    }
}
