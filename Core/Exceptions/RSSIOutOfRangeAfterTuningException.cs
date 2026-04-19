namespace Core.Exceptions
{
    public class RSSIOutOfRangeAfterTuningException : Exception
    {
        public RSSIOutOfRangeAfterTuningException()
        {
        }

        public RSSIOutOfRangeAfterTuningException(string message)
            : base(message)
        {
        }

        public RSSIOutOfRangeAfterTuningException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
