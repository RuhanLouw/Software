namespace Core.Adapters.Interfaces
{
    public interface IRFSerialAdapter
    {
        string ConfigureFrequencyCalibrationOffset(int offset);
        string ConfigureRSSICalibration(int calibration);
        string DisableProprietaryRFListenMode();
        void DisableReadOutProtection();
        string DisableTemperatureCompensation();
        string EmptyProprietaryRFMessageQueue();
        string EnableProprietaryListenModeForSpecificChannel(int channel);
        string EnableProprietaryRFListenMode(int channel);
        string EnableReadOutProtection();
        string EnterProductionMode();
        void EnterProductionModeWithoutValidation();
        string EnterShutdownMode();
        string ExitProductionMode();
        int ExtractRSSILevelFromDataMessage(string input);
        string ExtractSerialNumberFromDataMessage(string input);
        int ExtractVoltageFromDataMessage(string input);
        void FlushBufferDynamically();
        float GetAverageTemperature();
        string GetFirmwareVersion();
        int GetFrequencyOffset();
        string GetOptionBytesSetStatus();
        string GetReadoutProtectionValue();
        int GetRSSIOffset();
        string GetSerialNumber();
        int GetSigfoxCounter();
        float GetTemperature();
        float GetTemperatureOffset();
        bool LoginAndEnterProductionMode(string Password);
        bool LoginAndEnterProductionModeWithoutValidation(string Password);
        string LoginToSerialDebugInterface(string password);
        void LoginToSerialDebugInterfaceWithoutValidation(string password);
        string parseHumanResponse(byte[] response, string command);
        string QueryProprietaryRFMessageQueue();
        string ReadDataFromEEPROM(string address);
        string ResetSoftwareSystem(int resetDelay);
        string RestoreDeviceToFactoryDefaults();
        string SendDataMessage();
        string SendDataMessageUsingChannel(int channel);
        void SendDataMessageUsingChannelWithoutWaitingForResponse(int channel);
        void SendDataMessageWithoutWaitingForResponse();
        string SetProductionModeStatus();
        string SetRFPowerLevels(int level);
        string SetSerialNumber(string serialNumber);
        string SetSigfoxCounter(int counter);
        string SetTemperatureOffset(float offset);
        string StartCWTransmission();
        string StopCWTransmission();
        string WriteDataToEEPROM(string address, string data);
    }
}