using Serilog;
using System.Text;

namespace Core.Providers
{
    public static class PasswordProvider
    {
        public static string GeneratePassword(string SerialNumber)
        {
            Log.Information($"Serial number used for password: {SerialNumber}");
            //Use the default password for temp and failed serial numbers
            if (SerialNumber.StartsWith("DEADBEE") || SerialNumber.StartsWith("F"))
            {
                Log.Information("Default password used");
                return "000000";
            }

            int[] aSerialNum = { 0, 0, 0, 0, 0, 0, 0, 0 };
            string sSerialNumber = "";
            string sTempString = "";
            int serialIndex = 0;
            int tempIndex = 0;

            int passwordIndex = 0;
            int[] aPassword = { 0, 0, 0, 0, 0, 0, 0, 0 };
            string sMasterPassword = "Q55^Pn@$";
            string sStringPassword = "";
            StringBuilder sb = new StringBuilder();
            // Get serial number
            sSerialNumber = SerialNumber;

            // Extract serial
            passwordIndex = 0;
            serialIndex = 3;

            while (tempIndex < 8 && serialIndex >= 0)
            {
                sTempString = sSerialNumber.Substring(tempIndex, 2);
                aSerialNum[serialIndex--] = Convert.ToInt32(sTempString, 16);

                tempIndex += 2;
            }

            // Encode
            passwordIndex = 0;

            for (serialIndex = 0; serialIndex < 8; serialIndex++)
            {
                if (serialIndex < 4)
                    aPassword[passwordIndex++] = aSerialNum[serialIndex] ^ Convert.ToInt32(sMasterPassword[serialIndex]);

                if (serialIndex > 3 && serialIndex < 8)
                    aPassword[passwordIndex++] = aSerialNum[serialIndex - 4] ^ Convert.ToInt32(sMasterPassword[serialIndex]);
            }

            // Stick to printable characters
            for (passwordIndex = 0; passwordIndex < 8; passwordIndex++)
            {
                //--lower bound
                if (aPassword[passwordIndex] < 0x21)
                    aPassword[passwordIndex] += 0x21;

                //--upper bound
                if (aPassword[passwordIndex] > 0x7E)
                    aPassword[passwordIndex] = aPassword[passwordIndex] / 2 - 2;
            }

            // Convert password to string
            for (passwordIndex = 0; passwordIndex < 8; passwordIndex++)
            {
                //sb.Append = (Convert.ToChar(aPassword[passwordIndex])).ToString();
                sb.Append(Convert.ToChar(aPassword[passwordIndex]));
            }

            sStringPassword = sb.ToString();

            //Return Password
            return sStringPassword;
        }
    }
}
