namespace Core.Exceptions
{
    public class DeviceNotLoggedInException : Exception
    {
        public DeviceNotLoggedInException()
        {
        }

        public DeviceNotLoggedInException(string message)
            : base(message)
        {
        }

        public DeviceNotLoggedInException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
