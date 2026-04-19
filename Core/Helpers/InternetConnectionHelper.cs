using System.Net.NetworkInformation;

namespace Core.Helpers
{
    public static class InternetConnectionHelper
    {
        public static bool CheckInternetConnection()
        {
            try
            {
                using (var ping = new Ping())
                {
                    var result = ping.Send("8.8.8.8");
                    return result.Status == IPStatus.Success;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
