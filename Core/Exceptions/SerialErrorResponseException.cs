namespace Core.Exceptions
{
    public class SerialErrorResponseException : Exception
    {
        public SerialErrorResponseException()
        {
        }

        public SerialErrorResponseException(string message)
            : base(message)
        {
        }

        public SerialErrorResponseException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
