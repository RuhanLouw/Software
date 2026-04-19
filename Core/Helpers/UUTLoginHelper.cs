using Core.Adapters;
using Core.Adapters.Interfaces;


namespace Core.Helpers
{
    public class UUTLoginHelper
    {
        private readonly ExternalRFSerialAdapter _serialAdapter;

        public UUTLoginHelper(ExternalRFSerialAdapter serialAdapter)
        {
            _serialAdapter = serialAdapter;
        }

        //In would not recommend changing this method without the jig present the login process is very easy to break
        //We send login messages while the device is booting to enter production mode as soon as possible in order to
        //stop the sigfox transmissions. There is no way to know if we have logged in fast enough the timing was figured
        //out while developing the jig. If the device is sending sigfox transmissions we cannot do RF frequency tuning
        public static bool LoginAndEnterProductionMode(string password, IRFSerialAdapter rfAdapter)
        {
            for (int j = 0; j < 5; j++)
            {
                rfAdapter.LoginAndEnterProductionModeWithoutValidation(password);
                Thread.Sleep(150);
            }
            rfAdapter.FlushBufferDynamically();
            //PCB returns a -1 response for the 1st command being sent to it so we send a command and then flush the buffer again
            rfAdapter.EnterProductionModeWithoutValidation();

            Thread.Sleep(500);
            rfAdapter.FlushBufferDynamically();

            try
            {
                rfAdapter.GetTemperature();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
