namespace Core.ConfigurationData.JigConfiguration
{
    public class JigConfiguration
    {
        public bool SketchyJigHardware { get; set; }
        public string Factory { get; set; }
        public string JigName { get; set; }
        public int JigNumber { get; set; }
        public string ProductName { get; set; }
        public int ProductCode { get; set; }
        public string ProductModel { get; set; }
        public string HardwareVersion { get; set; }
        public string FirmwareVersion { get; set; }
        public string BleBuildVersion { get; set; }
        public int ProductionRun { get; set; }
        public int ProductionBatch { get; set; }
        public string AppName { get; set; }
        public string Assembly { get; set; }
        public string Build { get; set; }
        public int RFChannel { get; set; }
        public string ICASA { get; set; }
        public string PrintProduct { get; set; }
    }
}
