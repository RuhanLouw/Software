using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Exceptions
{
    public class STLinkTimeoutException : Exception
    {
        public STLinkTimeoutException() { }

        public STLinkTimeoutException(string message): base(message)
        {
        }

        public STLinkTimeoutException(string message, Exception innerException): base(message, innerException)
        {
        }
    }
}
