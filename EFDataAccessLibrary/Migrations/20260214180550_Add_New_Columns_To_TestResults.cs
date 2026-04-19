using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFDataAccessLibrary.Migrations
{
    /// <inheritdoc />
    public partial class Add_New_Columns_To_TestResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SFXSerialNumber",
                table: "TestResults",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImaxRun",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SfxTxRSSI",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SfxTxCurrent",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SfxRxRSSI",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SfxRxCurrent",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SFXFlashFirWare",
                table: "TestResults",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SFXFirmwareVersion",
                table: "TestResults",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BleMacAddress",
                table: "TestResults",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BleKey",
                table: "TestResults",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BleFirmWareBuild",
                table: "TestResults",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BleAdvertiseRSSI",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BleAdvertiseCurrent",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeepSleepCurrent",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HibernationCurrent",
                table: "TestResults",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BLEEncryptionKey",
                table: "TestResults",
                type: "TEXT",
                nullable: true);
        }



        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "SFXSerialNumber", table: "TestResults");
            migrationBuilder.DropColumn(name: "ImaxRun", table: "TestResults");
            migrationBuilder.DropColumn(name: "SfxTxRSSI", table: "TestResults");
            migrationBuilder.DropColumn(name: "SfxTxCurrent", table: "TestResults");
            migrationBuilder.DropColumn(name: "SfxRxRSSI", table: "TestResults");
            migrationBuilder.DropColumn(name: "SfxRxCurrent", table: "TestResults");
            migrationBuilder.DropColumn(name: "SFXFlashFirWare", table: "TestResults");
            migrationBuilder.DropColumn(name: "SFXFirmwareVersion", table: "TestResults");
            migrationBuilder.DropColumn(name: "BleMacAddress", table: "TestResults");
            migrationBuilder.DropColumn(name: "BleKey", table: "TestResults");
            migrationBuilder.DropColumn(name: "BleFirmWareBuild", table: "TestResults");
            migrationBuilder.DropColumn(name: "BleAdvertiseRSSI", table: "TestResults");
            migrationBuilder.DropColumn(name: "BleAdvertiseCurrent", table: "TestResults");
            migrationBuilder.DropColumn(name: "DeepSleepCurrent", table: "TestResults");
            migrationBuilder.DropColumn(name: "HibernationCurrent", table: "TestResults");
            migrationBuilder.DropColumn(name: "BLEEncryptionKey", table: "TestResults");
        }

    }
}
