using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;
using System.Text;

namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class PrintLabelWithSerialNumber
    {
        private readonly ILogger<PrintLabelWithSerialNumber> _logger;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;


        public PrintLabelWithSerialNumber(ILogger<PrintLabelWithSerialNumber> logger, IOptions<JSONConfiguration> options, TestJigRepository repo)
        {
            _logger = logger;
            _jsonConfiguration = options.Value;
            _repo = repo;
        }

        public async Task<TestResultDTO> printLabelWithSerialNumber(TestResultDTO test, Guid testID)
        {

            string printerSerialPortDirectory = "/dev/usb";
            string printerSerialPortFilePath = null!;

            DirectoryInfo directory = new DirectoryInfo(printerSerialPortDirectory);

            if (directory.Exists)
            {
                FileInfo[] fileInfos = directory.GetFiles();
                foreach (FileInfo fileInfo in fileInfos)
                {
                    //Printers start with lp and then ends with the number the number can be anything
                    if (fileInfo.Name.Contains("lp"))
                    {
                        printerSerialPortFilePath = fileInfo.FullName;
                        break;
                    }
                }
                if (printerSerialPortFilePath is null)
                {
                    _logger.LogError("No serial port found for the printer");
                    test.Result = "No serial port found for the printer";
                    test.TestStatus = TestStatus.Failed;
                    return test;
                }

            }
            else
            {
                _logger.LogError($"Printer directory could not be found :{directory.FullName}");
                test.Result = "Printer bas directory could not be found";
                test.TestStatus = TestStatus.Failed;
                return test;
            }

            if (!File.Exists(_jsonConfiguration.FilePaths.PrintingScript))
            {
                _logger.LogError($"Printing script could not be found :{_jsonConfiguration.FilePaths.PrintingScript}");
                test.Result = "Printing script could not be found";
                test.TestStatus = TestStatus.Failed;
                return test;
            }

            try
            {
                var ctx = await _repo.GetTestById(testID);

                //read script from the file
                string Script = File.ReadAllText(_jsonConfiguration.FilePaths.PrintingScript);
                //Replace all of the placeholders
                Script = Script.Replace("SERIALNUMBER", ctx.SerialNumber);
                Script = Script.Replace("BUILD", _jsonConfiguration.JigConfiguration.Build.Replace(".", null));
                Script = Script.Replace("FIRMWAREQR", _jsonConfiguration.JigConfiguration.Assembly.Replace(".", null));
                Script = Script.Replace("FIRMWARE", _jsonConfiguration.JigConfiguration.FirmwareVersion);

                //convert script to byte array to send to the printer
                byte[] zplData1 = Encoding.ASCII.GetBytes(Script);
                //Write the byte array to the printer
                File.WriteAllBytes(printerSerialPortFilePath, zplData1);

                test.Result = "Sticker has been printed";
                test.TestStatus = TestStatus.Passed;
                return test;
            }
            catch (Exception ex)
            {
                _logger.LogError($"An unknown printer error occurred: {ex.Message}");
                test.Result = "An unknown printer error occurred";
                test.TestStatus = TestStatus.Failed;
                return test;
            }
        }
    }
}
