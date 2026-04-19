using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFDataAccessLibrary.Migrations
{
    /// <inheritdoc />
    public partial class AddingMoreIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_SerialNumberFetched",
                table: "SerialNumbers",
                column: "SerialNumberFetched",
                unique: false);

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_SerialNumberWrittenToOTP",
                table: "SerialNumbers",
                column: "SerialNumberWrittenToOTP",
                unique: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SerialNumbers_SerialNumberFetched",
                table: "SerialNumbers");

            migrationBuilder.DropIndex(
                name: "IX_SerialNumbers_SerialNumberWrittenToOTP",
                table: "SerialNumbers");
        }
    }
}
