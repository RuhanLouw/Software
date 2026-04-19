namespace Core.ConfigurationData.TestConfiguration
{
    public class EnableDisableTests
    {
        public bool EnableDisableFirmwareFlashOnlyMode { get; set; }
        public EnableDisableStandardTests EnableDisableStandardTests { get; set; } = new EnableDisableStandardTests();
        public EnableDisableFirmwareFlashOnlyModeTests EnableDisableFirmwareFlashOnlyModeTests { get; set; } = new EnableDisableFirmwareFlashOnlyModeTests();
    }
}
