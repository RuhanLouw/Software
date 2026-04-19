namespace Core.ConfigurationData.TestConfiguration
{
    public class FilePaths
    {
        //TODO: Improve the naming and remove unnecessary serialization files to avoid confusion when working with the code
        public string PrintingScript { get; set; }

        public string ProductionTestingFirmware { get; set; }
        public string DeviceFirmware { get; set; }
        public string TestFirmware { get; set; }

        public string StLinkOutputFile { get; set; }

        public string SerilizeDeviceFile { get; set; }
        public string TempSerialNumberFile { get; set; }
        public string RewriteSerialNumberFile { get; set; }
        public string SVRBinFile { get; set; }

        public string BLEFile { get; set; }

        public string PrintingScript1 { get; set; }

        public string PrintingScript2 { get; set; }
        public string PrintingScript3 { get; set; }
        public string PrintingScript4 { get; set; }
    }
}
