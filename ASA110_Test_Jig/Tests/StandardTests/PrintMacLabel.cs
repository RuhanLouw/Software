using ASA110_Test_Jig.Orchestrator_s;
using Core.Adapters;
using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Helpers;
using Core.Providers;
using Core.Repositories;
using Microsoft.Extensions.Options;
using System.Text;


namespace ASA110_Test_Jig.Tests.StandardTests
{
    public class PrintMacLabel
    {
        private readonly ILogger<PrintMacLabel> _logger;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;


        public PrintMacLabel(ILogger<PrintMacLabel> logger, IOptions<JSONConfiguration> options, TestJigRepository repo)
        {
            _logger = logger;
            _jsonConfiguration = options.Value;
            _repo = repo;
        }

        public async Task<TestResultDTO> printMacLabel(TestResultDTO test, Guid testID)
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

//string templateFile = "C:\\temp\\DSC01_ICASA_TA_2025_2062.txt";
//if (!File.Exists(templateFile))
//{
//    MessageBox.Show("Template file not found!");
//    return;
//}

//string script = File.ReadAllText(templateFile);

////string mac = "RR:ss:ww:yy:11:22";
//string mac = txtSVR.Text; // "RR:ss:ww:yy:11:22";



//// split into byte pairs
//string[] bytes = mac.Split(':');

//// group into 3 bytes each
//var groups = Enumerable.Range(0, bytes.Length / 3)
//                       .Select(i => string.Join(":", bytes.Skip(i * 3).Take(3)));


//string Part1 = groups.ElementAt(0);
//string Part2 = groups.ElementAt(1);

//// Replace placeholders
//script = script.Replace("NAME", "DSC01");
//script = script.Replace("MAC1", groups.ElementAt(0));
//script = script.Replace("MAC2", groups.ElementAt(1));
//script = script.Replace("VER", "V0.4");
//script = script.Replace("ICASA1", "TA-2025");
//script = script.Replace("ICASA2", "2062");

////script = script.Replace("SERIALNUMBER", "DCS01");
////script = script.Replace("BUILD", groups.ElementAt(0));
////script = script.Replace("FIRMWAREQR", groups.ElementAt(1));
////script = script.Replace("FIRMWARE", "V0.4");


//// Send to Zebra printer (replace with your printer’s name in Windows)
//string printerName = "cab EOS2 (300 dpi)"; // find this in Control Panel → Devices & Printers
//if (RawPrinterHelper.SendStringToPrinter(printerName, script))
//    MessageBox.Show("Label sent successfully!");
//else
//    MessageBox.Show("Failed to print. Check printer connection.");
//