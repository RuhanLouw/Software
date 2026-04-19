//using Core.ConfigurationData.GPIOConfiguration;
//using Core.ConfigurationData.TestConfiguration;
//using Core.ConfigurationData.TestConfiguration.TestThresholds;

//namespace Core.ConfigurationData
//{
//    public class JSONConfiguration
//    {
//        public const string ConfigurationKey = "Configuration";

//        /// <summary>
//        /// General Jig Configuration
//        /// </summary>
//        public JigConfiguration.JigConfiguration JigConfiguration { get; set; } = new JigConfiguration.JigConfiguration();

//        /// <summary>
//        /// Test thresholds and normalization
//        /// </summary>
//        public TestThresholds TestThresholds { get; set; } = new TestThresholds();

//        /// <summary>
//        /// Locations of important information within the RF device flash
//        /// </summary>
//        public FlashLocations FlashLocations { get; set; } = new FlashLocations();

//        /// <summary>
//        /// The file paths for important binaries and scrips used during testing
//        /// </summary>
//        public FilePaths FilePaths { get; set; } = new FilePaths();

//        /// <summary>
//        /// Enable/Disable FFO(Flash Firmware Only Mode) and tests within each mode
//        /// </summary>
//        public EnableDisableTests EnableDisableTests { get; set; } = new EnableDisableTests();

//        /// <summary>
//        /// Set the Gpio pin numbers and invert the logic of Gpio pins
//        /// </summary>
//        public GpioConfiguration GpioConfiguration { get; set; } = new GpioConfiguration();

//        public CurrentConsumptionConfiguration CurrentConsumptionConfiguration { get; set; } = new CurrentConsumptionConfiguration();
//    }
//}

