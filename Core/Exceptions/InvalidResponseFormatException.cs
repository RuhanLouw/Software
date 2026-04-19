namespace Core.Exceptions
{
    public class InvalidResponseFormatException : Exception
    {
        public InvalidResponseFormatException()
        {
        }

        public InvalidResponseFormatException(string message)
            : base(message)
        {
        }

        public InvalidResponseFormatException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
