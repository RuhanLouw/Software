namespace Core.Exceptions
{
    public class RSSIOffsetOutOfRangeException : Exception
    {
        public RSSIOffsetOutOfRangeException()
        {
        }

        public RSSIOffsetOutOfRangeException(string message)
            : base(message)
        {
        }

        public RSSIOffsetOutOfRangeException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
