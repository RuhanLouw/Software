using Core.Constants;

namespace Core.Classes
{
    public class TestResultDTO
    {
        public EFDataAccessLibrary.Enums.Tests Tests { get; set; }
        public string TestName { get; set; } = null!;
        public string SerialNumber { get; set; } = null!;
        public string Pac { get; set; } = null!;
        public string Key { get; set; } = null!;
        public string ExpectedOutcome { get; set; } = null!;
        public string Result { get; set; } = null!;
        public TestStatus TestStatus { get; set; }
    }
}
