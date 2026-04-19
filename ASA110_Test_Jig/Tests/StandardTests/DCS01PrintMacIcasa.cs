using Core.Classes;
using Core.ConfigurationData;
using Core.Constants;
using Core.Repositories;
using Microsoft.Extensions.Options;
using System.Text;

namespace ASA110_Test_Jig.Tests.DCS01Tests
{
    public class DCS01PrintMacIcasa
    {
        private readonly ILogger<DCS01PrintMacIcasa> _logger;
        private readonly JSONConfiguration _jsonConfiguration;
        private readonly TestJigRepository _repo;


        public DCS01PrintMacIcasa(ILogger<DCS01PrintMacIcasa> logger, IOptions<JSONConfiguration> options, TestJigRepository repo)
        {
            _logger = logger;
            _jsonConfiguration = options.Value;
            _repo = repo;
        }

        public async Task<TestResultDTO> PrintLabel(TestResultDTO test, Guid testID)
        {
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@ Print MAC & ICASA label @@@@@@@@@@@@@@@@@@@@@@@@");
            _logger.LogInformation("@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@");

            var TestResults = await _repo.GetTestResultByTestId(testID);

            string printerSerialPortDirectory = "/dev/usb";
            string printerSerialPortFilePath = null!;

            DirectoryInfo directory = new DirectoryInfo(printerSerialPortDirectory);
            _logger.LogInformation($"Printer directory:{directory.FullName}");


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
                var PrintProduct = _jsonConfiguration.JigConfiguration.PrintProduct.Replace(".", null);
                _logger.LogInformation("Sticker option: {option}", PrintProduct);

                switch (PrintProduct)
                {
                    case "RF": //                        { 
                        //read script from the file
                        var Script = File.ReadAllText(_jsonConfiguration.FilePaths.PrintingScript);
                        //Replace all of the placeholders
                        Script = Script.Replace("SERIALNUMBER", ctx.SerialNumber);
                        Script = Script.Replace("BUILD", _jsonConfiguration.JigConfiguration.Build.Replace(".", null));
                        Script = Script.Replace("FIRMWAREQR", _jsonConfiguration.JigConfiguration.Assembly.Replace(".", null));
                        Script = Script.Replace("FIRMWARE", _jsonConfiguration.JigConfiguration.FirmwareVersion);
                        //convert script to byte array to send to the printer
                        byte[] zplData1 = Encoding.ASCII.GetBytes(Script);
                        //Write the byte array to the printer
                        File.WriteAllBytes(printerSerialPortFilePath, zplData1);
                        break;

                    case "PULSE":
                        //read script from the file
                        Script = File.ReadAllText(_jsonConfiguration.FilePaths.PrintingScript);
                        //Replace all of the placeholders
                        Script = Script.Replace("SERIALNUMBER", ctx.SerialNumber);
                        Script = Script.Replace("BUILD", _jsonConfiguration.JigConfiguration.Build.Replace(".", null));
                        Script = Script.Replace("FIRMWAREQR", _jsonConfiguration.JigConfiguration.Assembly.Replace(".", null));
                        Script = Script.Replace("FIRMWARE", _jsonConfiguration.JigConfiguration.FirmwareVersion);
                        //convert script to byte array to send to the printer
                        zplData1 = Encoding.ASCII.GetBytes(Script);
                        //Write the byte array to the printer
                        File.WriteAllBytes(printerSerialPortFilePath, zplData1);
                        break;


                    case "DSC01":
                        //This option Print 3 lables with MAC, the last sticker print the ICASA Sticker
                        //This will print NAME - DCS01
                        //                     - MAC
                        //                     - MAC
                        //                     - Version
                        //                     - ICASA
                        //read script from the file
                        string icasaValue = _jsonConfiguration.JigConfiguration.ICASA; // "TA-2025/2062"
                        string icasa1 = string.Empty;
                        string icasa2 = string.Empty;

                        if (!string.IsNullOrWhiteSpace(icasaValue))
                        {
                            string[] parts = icasaValue.Split('/', StringSplitOptions.RemoveEmptyEntries);

                            if (parts.Length >= 1)
                                icasa1 = parts[0] + "/";  // keep the slash if needed

                            if (parts.Length >= 2)
                                icasa2 = parts[1];
                        }
                        
                        Script = File.ReadAllText(_jsonConfiguration.FilePaths.PrintingScript3);
                        
                        string mac = TestResults.BleMacAddress;
                        //string mac = "RR:ss:ww:yy:11:22";
                        string[] bytes = mac.Split(':');

                        var groups = Enumerable.Range(0, bytes.Length / 3)
                                               .Select(i => string.Join(":", bytes.Skip(i * 3).Take(3)));

                        string Part1 = groups.ElementAt(0);
                        string Part2 = groups.ElementAt(1);

                        _logger.LogInformation($"NAME: {PrintProduct}, MAC1: {groups.ElementAt(0)}, MAC2: {groups.ElementAt(1)}, " +
                            $"FIRMWARE: {_jsonConfiguration.JigConfiguration.FirmwareVersion}, ICASA1: {icasa1}, ICASA2: {icasa2}");                        

                        //Replace all of the placeholders
                        Script = Script.Replace("NAME", PrintProduct);
                        Script = Script.Replace("MAC1", groups.ElementAt(0));
                        Script = Script.Replace("MAC2", groups.ElementAt(1));
                        Script = Script.Replace("VER", "v"+_jsonConfiguration.JigConfiguration.FirmwareVersion);
                        Script = Script.Replace("ICASA1", icasa1);
                        Script = Script.Replace("ICASA2", icasa2);
                        //convert script to byte array to send to the printer
                        zplData1 = Encoding.ASCII.GetBytes(Script);
                        //Write the byte array to the printer
                        File.WriteAllBytes(printerSerialPortFilePath, zplData1);
                        break;

                    case "DSC02":
                        //This option Print 3 lables with Serial Numbers, the last sticker print the ICASA Sticker
                        //This will print NAME - DCS02
                        //                     - Serial number1
                        //                     - Version
                        //read script from the file
                        icasaValue = _jsonConfiguration.JigConfiguration.ICASA; // "TA-2025/3701"
                        icasa1 = string.Empty;
                        icasa2 = string.Empty;

                        if (!string.IsNullOrWhiteSpace(icasaValue))
                        {
                            string[] parts = icasaValue.Split('/', StringSplitOptions.RemoveEmptyEntries);

                            if (parts.Length >= 1)
                                icasa1 = parts[0] + "/";  // keep the slash if needed

                            if (parts.Length >= 2)
                                icasa2 = parts[1];
                        }

                        _logger.LogInformation($"ICASA1: {icasa1}, ICASA2: {icasa2}");

                        Script = File.ReadAllText(_jsonConfiguration.FilePaths.PrintingScript2);
                        //Replace all of the placeholders
                        Script = Script.Replace("NAME", PrintProduct);
                        Script = Script.Replace("SERIALNUMBER", ctx.SerialNumber);
                        Script = Script.Replace("ICASA1", icasa1);
                        Script = Script.Replace("ICASA2", icasa2);
                        //convert script to byte array to send to the printer
                        zplData1 = Encoding.ASCII.GetBytes(Script);
                        //Write the byte array to the printer
                        File.WriteAllBytes(printerSerialPortFilePath, zplData1);
                        break;

                    case "DSC02_ICASA":
                        //This option Print 4 lables with the ICASA Sticker
                        //read script from the file
                        icasaValue = _jsonConfiguration.JigConfiguration.ICASA; // "TA-2025/3701"
                        icasa1 = string.Empty;
                        icasa2 = string.Empty;

                        if (!string.IsNullOrWhiteSpace(icasaValue))
                        {
                            string[] parts = icasaValue.Split('/', StringSplitOptions.RemoveEmptyEntries);

                            if (parts.Length >= 1)
                                icasa1 = parts[0] + "/";  // keep the slash if needed

                            if (parts.Length >= 2)
                                icasa2 = parts[1];
                        }

                        _logger.LogInformation($"ICASA1: {icasa1}, ICASA2: {icasa2}");

                        Script = File.ReadAllText(_jsonConfiguration.FilePaths.PrintingScript4);
                        //Replace all of the placeholders
                        Script = Script.Replace("ICASA1", icasa1);
                        Script = Script.Replace("ICASA2", icasa2);
                        //convert script to byte array to send to the printer
                        zplData1 = Encoding.ASCII.GetBytes(Script);
                        //Write the byte array to the printer
                        File.WriteAllBytes(printerSerialPortFilePath, zplData1);
                        break;


                    default:
                        // Code if none of the above match
                        Console.WriteLine("Unknown sticker option: {option}", PrintProduct);
                        test.Result = "Unknown option sticker option";
                        test.TestStatus = TestStatus.Failed;
                        return test;

                }

                _logger.LogError("Sticker has been printed");
                test.Result = "Sticker has been printed";
                test.TestStatus = TestStatus.Passed;
                await _repo.UpdateTestResult(TestResults);
                return test;
            }
            catch (Exception ex)
            {
                _logger.LogError($"An unknown printer error occurred: {ex.Message}");
                test.Result = "An unknown printer error occurred";
                test.TestStatus = TestStatus.Failed;
                await _repo.UpdateTestResult(TestResults);
                return test;
            }
        }
    }
}
