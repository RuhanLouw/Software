
//oxo

////DCS02EnableDisablePrintLabel
//using ASA110_Test_Jig.Orchestrator_s;
//using CliWrap;
//using CliWrap.Buffered;
//using Core.Adapters;
//using Core.Classes;
//using Core.ConfigurationData;
//using Core.Constants;
//using Core.Exceptions;
//using Core.Helpers;
//using Core.Providers;
//using Core.Repositories;
//using Microsoft.Extensions.Options;
//using System.Text;
//using static System.Runtime.InteropServices.JavaScript.JSType;
//using Cli = CliWrap.Cli;

////"DCS02EnableDisablePrintLabel": true //   DSC02, 039ADEDD, V1.0, QRCode 039ADEDD_DSC02_b01_a01

//namespace ASA110_Test_Jig.Printing
//{
//    public class DCS02PrintLabel
//    {
//        private readonly TestJigRepository _repo;
//        private readonly ILogger<DCS02PrintLabel> _logger;
//        private readonly GPIOOrchestrator _gpioOrchestrator;
//        private readonly JSONConfiguration _jsonConfiguration;

//        public DCS02PrintLabel(TestJigRepository repo, ILogger<DCS02PrintLabel> logger, GPIOOrchestrator gpioOrchestrator)
//        {
//            _repo = repo;
//            _logger = logger;
//            _gpioOrchestrator = gpioOrchestrator;
//        }

//        public async Task<TestResultDTO> dcS02PrintLabel(TestResultDTO test, Guid testID)
//        {
//            _logger.LogInformation("*************************DSC02 Label***************************************");
//            _logger.LogInformation("*************************DSC02 Label***************************************");
//            string printerSerialPortDirectory = "/dev/usb";
//            string printerSerialPortFilePath = null!;

//            DirectoryInfo directory = new DirectoryInfo(printerSerialPortDirectory);

//            if (directory.Exists)
//            {
//                FileInfo[] fileInfos = directory.GetFiles();
//                foreach (FileInfo fileInfo in fileInfos)
//                {
//                    //Printers start with lp and then ends with the number the number can be anything
//                    if (fileInfo.Name.Contains("lp"))
//                    {
//                        printerSerialPortFilePath = fileInfo.FullName;
//                        break;
//                    }
//                }
//                if (printerSerialPortFilePath is null)
//                {
//                    _logger.LogError("No serial port found for the printer");
//                    test.Result = "No serial port found for the printer";
//                    test.TestStatus = TestStatus.Failed;
//                    return test;
//                }

//            }
//            else
//            {
//                _logger.LogError($"Printer directory could not be found :{directory.FullName}");
//                test.Result = "Printer bas directory could not be found";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }

//            if (!File.Exists(_jsonConfiguration.FilePaths.SVRPrintingScript))
//            {
//                _logger.LogError($"Printing script could not be found :{_jsonConfiguration.FilePaths.SVRPrintingScript}");
//                test.Result = "Printing script could not be found";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }

//            try
//            {
//                var ctx = await _repo.GetTestById(testID);

//                //read script from the file
//                string script = File.ReadAllText(_jsonConfiguration.FilePaths.DCS02_Small_PanicButton_PrintingScript4Sticker);

//                var tSerial = "";
//                //tSerial = txtSerial.Text;
//                // Replace placeholders
//                script = script.Replace("NAME", "DSC02");
//                script = script.Replace("SERIAL", testID.ToString());
//                script = script.Replace("VER", "V0.1");


//                //convert script to byte array to send to the printer
//                byte[] zplData1 = Encoding.ASCII.GetBytes(script);
//                //Write the byte array to the printer
//                File.WriteAllBytes(printerSerialPortFilePath, zplData1);

//                test.Result = "Sticker has been printed";
//                test.TestStatus = TestStatus.Passed;
//                return test;
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError($"An unknown printer error occurred: {ex.Message}");
//                test.Result = "An unknown printer error occurred";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }
//        }
//    }
//}
