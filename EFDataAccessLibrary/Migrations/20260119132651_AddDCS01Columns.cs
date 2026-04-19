using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFDataAccessLibrary.Migrations
{
    /// <inheritdoc />
    public partial class AddDCS01Columns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserId",
                keyValue: "00000000-0000-0000-0000-000000000001",
                column: "CreatedAt",
                value: new DateTime(2026, 1, 19, 13, 26, 51, 359, DateTimeKind.Utc).AddTicks(7473));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserId",
                keyValue: "00000000-0000-0000-0000-000000000001",
                column: "CreatedAt",
                value: new DateTime(2026, 1, 19, 13, 25, 54, 297, DateTimeKind.Utc).AddTicks(6571));
        }
    }
}
