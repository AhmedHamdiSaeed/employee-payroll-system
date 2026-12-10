using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeePayroll.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddImportBackgroundJobFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CompletedAtUtc",
                table: "ImportBatches",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErrorMessage",
                table: "ImportBatches",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HangfireJobId",
                table: "ImportBatches",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "SourceFileBytes",
                table: "ImportBatches",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "ImportBatches",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedAtUtc",
                table: "ImportBatches");

            migrationBuilder.DropColumn(
                name: "ErrorMessage",
                table: "ImportBatches");

            migrationBuilder.DropColumn(
                name: "HangfireJobId",
                table: "ImportBatches");

            migrationBuilder.DropColumn(
                name: "SourceFileBytes",
                table: "ImportBatches");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ImportBatches");
        }
    }
}
