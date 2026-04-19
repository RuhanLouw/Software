using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EFDataAccessLibrary.Migrations
{
    /// <inheritdoc />
    public partial class tResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Counter",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Count = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Counter", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SerialNumbers",
                columns: table => new
                {
                    SerialNo = table.Column<string>(type: "TEXT", nullable: false),
                    Pac = table.Column<string>(type: "TEXT", nullable: false),
                    Key = table.Column<string>(type: "TEXT", nullable: false),
                    SerialNumberFetched = table.Column<bool>(type: "INTEGER", nullable: false),
                    SerialNumberWrittenToOTP = table.Column<bool>(type: "INTEGER", nullable: false),
                    SyncStatus = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SerialNumbers", x => x.SerialNo);
                });

            migrationBuilder.CreateTable(
                name: "SerialPortConfigurations",
                columns: table => new
                {
                    SerialPortType = table.Column<int>(type: "INTEGER", nullable: false),
                    SerialPort = table.Column<string>(type: "TEXT", nullable: false),
                    BaudRate = table.Column<int>(type: "INTEGER", nullable: false),
                    Parity = table.Column<int>(type: "INTEGER", nullable: false),
                    DataBits = table.Column<int>(type: "INTEGER", nullable: false),
                    StopBit = table.Column<int>(type: "INTEGER", nullable: false),
                    ReadTimeout = table.Column<int>(type: "INTEGER", nullable: false),
                    WriteTimeout = table.Column<int>(type: "INTEGER", nullable: false),
                    EndOfMessage = table.Column<string>(type: "TEXT", nullable: false),
                    WaitForMessageTimeout = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SerialPortConfigurations", x => x.SerialPortType);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserName = table.Column<string>(type: "TEXT", nullable: false),
                    Password = table.Column<string>(type: "TEXT", nullable: false),
                    UserTypes = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "Tests",
                columns: table => new
                {
                    TestId = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    JigName = table.Column<string>(type: "TEXT", nullable: false),
                    JigNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    Factory = table.Column<string>(type: "TEXT", nullable: false),
                    ProductName = table.Column<string>(type: "TEXT", nullable: false),
                    ProductCode = table.Column<double>(type: "REAL", nullable: false),
                    HardwareVersion = table.Column<string>(type: "TEXT", nullable: false),
                    FirmwareVersion = table.Column<string>(type: "TEXT", nullable: false),
                    Assembly = table.Column<string>(type: "TEXT", nullable: false),
                    Build = table.Column<string>(type: "TEXT", nullable: false),
                    ProductionRun = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductionBatch = table.Column<int>(type: "INTEGER", nullable: false),
                    TestUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ReportedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FailedSerialNumber = table.Column<string>(type: "TEXT", nullable: false),
                    SerialNumber = table.Column<string>(type: "TEXT", nullable: false),
                    Pac = table.Column<string>(type: "TEXT", nullable: false),
                    Key = table.Column<string>(type: "TEXT", nullable: false),
                    TestResult = table.Column<string>(type: "TEXT", nullable: false),
                    TestComplete = table.Column<bool>(type: "INTEGER", nullable: false),
                    PassedTests = table.Column<bool>(type: "INTEGER", nullable: false),
                    SyncStatus = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tests", x => x.TestId);
                    table.ForeignKey(
                        name: "FK_Tests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TestResults",
                columns: table => new
                {
                    TestResultId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TestId = table.Column<Guid>(type: "TEXT", nullable: false),
                    InternalTemperature = table.Column<float>(type: "REAL", nullable: false),
                    ExternalTemperature = table.Column<float>(type: "REAL", nullable: false),
                    BatteryVoltage = table.Column<int>(type: "INTEGER", nullable: false),
                    VoltageMCU = table.Column<int>(type: "INTEGER", nullable: false),
                    VoltageProtection = table.Column<int>(type: "INTEGER", nullable: false),
                    ImaxUnprogrammed = table.Column<int>(type: "INTEGER", nullable: false),
                    ReedSwitchPresent = table.Column<bool>(type: "INTEGER", nullable: false),
                    EEPROMPresent = table.Column<bool>(type: "INTEGER", nullable: false),
                    TemperatureOffset = table.Column<float>(type: "REAL", nullable: false),
                    ImaxTX14 = table.Column<int>(type: "INTEGER", nullable: false),
                    RFTXLevel14 = table.Column<int>(type: "INTEGER", nullable: false),
                    RFFrequencyCorrection = table.Column<int>(type: "INTEGER", nullable: false),
                    RFTXLevelLowPower = table.Column<int>(type: "INTEGER", nullable: false),
                    RFRSSICorrection = table.Column<int>(type: "INTEGER", nullable: false),
                    ImaxRX = table.Column<int>(type: "INTEGER", nullable: false),
                    RFTXLevel22 = table.Column<int>(type: "INTEGER", nullable: false),
                    ImaxTX22 = table.Column<int>(type: "INTEGER", nullable: false),
                    ImaxShutdown = table.Column<int>(type: "INTEGER", nullable: false),
                    DSC01FlashFirmwareToSBTBoard = table.Column<int>(type: "INTEGER", nullable: false),
                    DSC01InternalTemp = table.Column<float>(type: "REAL", nullable: true),
                    DSC01InputVoltage = table.Column<float>(type: "REAL", nullable: true),
                    DSC01ProtectedInputVoltage = table.Column<float>(type: "REAL", nullable: true),
                    DSC01RegulatedVoltage = table.Column<float>(type: "REAL", nullable: true),
                    DSC01UnprogrammedCurrentConsumption = table.Column<float>(type: "REAL", nullable: true),
                    DSC01LowPowerCurrentConsumption = table.Column<float>(type: "REAL", nullable: true),
                    DSC01SigfoxSerialNumber = table.Column<string>(type: "TEXT", nullable: true),
                    DSC01CheckReedSwitchStatus = table.Column<int>(type: "INTEGER", nullable: true),
                    DSC01EEPROMAccessandStorageTest = table.Column<int>(type: "INTEGER", nullable: true),
                    DSC01CalibrateTemperatue = table.Column<float>(type: "REAL", nullable: true),
                    DSC01RFCenterFrequencyTuning = table.Column<float>(type: "REAL", nullable: true),
                    DSC01RSSICalibration = table.Column<float>(type: "REAL", nullable: true),
                    DSC01RFTransmissionPowerTXRSSI = table.Column<float>(type: "REAL", nullable: true),
                    DSC01FlashFirmwareToSfxMCU = table.Column<int>(type: "INTEGER", nullable: true),
                    DSCS01ReadSigfoxFirmwareVersion = table.Column<string>(type: "TEXT", nullable: true),
                    DSC01EnterShutdownMode = table.Column<int>(type: "INTEGER", nullable: true),
                    DCS01FlashFirmwareToBTMCU = table.Column<int>(type: "INTEGER", nullable: true),
                    DSC01ReadBtMacAddress = table.Column<string>(type: "TEXT", nullable: true),
                    DSC01ReadBtKey = table.Column<string>(type: "TEXT", nullable: true),
                    DSC01ReadBTFirmwareVersion = table.Column<string>(type: "TEXT", nullable: true),
                    DCS01BTBeaconMode = table.Column<float>(type: "REAL", nullable: true),
                    DCS01MeasureLowPowerCurrentConsumption = table.Column<float>(type: "REAL", nullable: true),
                    DCS01FieldMode = table.Column<int>(type: "INTEGER", nullable: true),
                    DSC01PrintLabel = table.Column<int>(type: "INTEGER", nullable: true),
                    DSC0foxFirmwareVersion = table.Column<string>(type: "TEXT", nullable: true),
                    BTMACAddress = table.Column<string>(type: "TEXT", nullable: true),
                    DSC01ReadBTTestSuiteRSSI = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestResults", x => x.TestResultId);
                    table.ForeignKey(
                        name: "FK_TestResults_Tests_TestId",
                        column: x => x.TestId,
                        principalTable: "Tests",
                        principalColumn: "TestId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "UserId", "Password", "UserName", "UserTypes" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000001"), "admin", "Admin", 0 },
                    { new Guid("8159432a-4f8e-431c-9de3-17bd42017182"), "password", "Admin", 0 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_SerialNo",
                table: "SerialNumbers",
                column: "SerialNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_SerialNumberFetched",
                table: "SerialNumbers",
                column: "SerialNumberFetched");

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_SerialNumberWrittenToOTP",
                table: "SerialNumbers",
                column: "SerialNumberWrittenToOTP");

            migrationBuilder.CreateIndex(
                name: "IX_TestResults_TestId",
                table: "TestResults",
                column: "TestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tests_UserId",
                table: "Tests",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Counter");

            migrationBuilder.DropTable(
                name: "SerialNumbers");

            migrationBuilder.DropTable(
                name: "SerialPortConfigurations");

            migrationBuilder.DropTable(
                name: "TestResults");

            migrationBuilder.DropTable(
                name: "Tests");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
