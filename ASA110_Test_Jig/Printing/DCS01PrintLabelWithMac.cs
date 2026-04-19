//using Core.Classes;
//using Core.ConfigurationData;
//using Core.Constants;
//using Core.Repositories;
//using Microsoft.Extensions.Options;
//using System.Net.Mail;
//using System.Runtime.InteropServices;
//using System.Text;
//using System.Text.RegularExpressions;
//using System.Web.WebPages;
//using CliWrap;
//using CliWrap.Buffered;
//using Cli = CliWrap.Cli;

//// "DCS01EnableDisablePrintLabel": true, //   "(QR" "code",  "with" "BT",  "MAC)"
////2025-09-15
////Changes for SVR Test jig
////1    get and flush the binary filr to the  device
////2    read the mac from the device
////3    print the lable, with the mac anddress and not serial number
////4    print 1 stickers 1 eith ICASA - see Jasson file for SVR Test Jig
////5    print 3 stickers with MAC Address and MAC Number

////root@radxa-zero:/home/testjig/svr-test-jig# sudo ./program.py -p
////root@radxa-zero: /home/amber/svr-test-jig# sudo ./program.py -p --read-mac


//namespace ASA110_Test_Jig.Printing
//{
//    public class DCS01PrintLabelWithMac
//    {
//        private readonly ILogger<PrintLabelWithSerialNumber> _logger;
//        private readonly JSONConfiguration _jsonConfiguration;
//        private readonly TestJigRepository _repo;
//        public DCS01PrintLabelWithMac(ILogger<PrintLabelWithSerialNumber> logger, IOptions<JSONConfiguration> options, TestJigRepository repo)
//        {
//            _logger = logger;
//            _jsonConfiguration = options.Value;
//            _repo = repo;
//        }

//        public async Task<TestResultDTO> dcS01PrintLabelWithMac(TestResultDTO test, Guid testID)
//        {

//            string printerSerialPortDirectory = "/dev/usb";
//            string printerSerialPortFilePath = null!;

//            if (!File.Exists(_jsonConfiguration.FilePaths.PrintDCS01_Mac_ICASA))
//            {
//                _logger.LogError($"Printing script could not be found :{_jsonConfiguration.FilePaths.PrintDCS01_Mac_ICASA}");
//                test.Result = "Printing script could not be found";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }

//            if (printerSerialPortFilePath is null)
//            {
//                _logger.LogError("No serial port found for the printer");
//                test.Result = "No serial port found for the printer";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }

//            DirectoryInfo directory = new DirectoryInfo(printerSerialPortDirectory);

//            var newtestResults = await _repo.GetTestResultByTestId(testID);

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
//            }
//            else
//            {
//                _logger.LogError($"Printer directory could not be found :{directory.FullName}");
//                test.Result = "Printer bas directory could not be found";
//                test.TestStatus = TestStatus.Failed;
//                return test;
//            }

//            //Needs to inject MAC address or get from the local DB
//            var result = await Cli.Wrap("sudo")
//                     .WithArguments(new[]
//                     {
//                        "/home/testjig/svr-test-jig/program.py  --read-mac"

//                         //, "--read-mac"
//                     })
//                     .WithValidation(CommandResultValidation.None)
//                     .ExecuteBufferedAsync();

//            var MACAddress = ""  ;
//            _logger.LogInformation($"Mac address ", result.StandardOutput);
            

//            if (!string.IsNullOrEmpty(result.StandardOutput)) {
//            string mac = result.StandardOutput; // "RR:ss:ww:yy:11:22";

//            // split into byte pairs
//            string[] bytes = mac.Split(':');

//                // group into 3 bytes each
//             var groups = Enumerable.Range(0, bytes.Length / 3).Select(i => string.Join(":", bytes.Skip(i * 3).Take(3)));

//                string Part1 = groups.ElementAt(0);
//                string Part2 = groups.ElementAt(1);
//                var ctx = await _repo.GetTestById(testID);

//                //read script from the file
//                string script = File.ReadAllText(_jsonConfiguration.FilePaths.PrintDCS01_Mac_ICASA);
//                // Replace placeholders

//                script = script.Replace("NAME", "DSC01");
//                script = script.Replace("MAC1", groups.ElementAt(0));
//                script = script.Replace("MAC2", groups.ElementAt(1));
//                script = script.Replace("VER", "V0.4");
//                script = script.Replace("ICASA1", "TA-2025");
//                script = script.Replace("ICASA2", "2062");

//                //convert script to byte array to send to the printer
//                byte[] zplData1 = Encoding.ASCII.GetBytes(script);
//                //Write the byte array to the printer
//                File.WriteAllBytes(printerSerialPortFilePath, zplData1);

//                test.Result = "Sticker has been printed";
//                test.TestStatus = TestStatus.Passed;
//                return test;
//            }
//            await _repo.UpdateTestResult(newtestResults);
//            return test;
//        }
              
//    }
//}
