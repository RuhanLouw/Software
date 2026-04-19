namespace Core.Exceptions
{
    public class RSSIException : Exception
    {
        public RSSIException()
        {
        }

        public RSSIException(string message)
            : base(message)
        {
        }

        public RSSIException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
