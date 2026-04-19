using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Exceptions
{
    public class DeviceInInstallationModeException : Exception
    {
        public DeviceInInstallationModeException()
        {
        }

        public DeviceInInstallationModeException(string message)
            : base(message)
        {
        }

        public DeviceInInstallationModeException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
