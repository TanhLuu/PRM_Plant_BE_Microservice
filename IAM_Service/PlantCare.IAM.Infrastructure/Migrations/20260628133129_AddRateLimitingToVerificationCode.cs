using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantCare.IAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRateLimitingToVerificationCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FailedAttempts",
                schema: "iam",
                table: "VerificationCodes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockedUntil",
                schema: "iam",
                table: "VerificationCodes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "iam",
                table: "Users",
                keyColumn: "Id",
                keyValue: 1L,
                column: "PasswordHash",
                value: "$2a$11$R8UEaYHhw8B7VWgP77vAN.jY6ZfZBeKprnPfazdU9WaFpBMBWgBoq");

            migrationBuilder.UpdateData(
                schema: "iam",
                table: "Users",
                keyColumn: "Id",
                keyValue: 2L,
                column: "PasswordHash",
                value: "$2a$11$mviH.1L5PHOhaj2TADNx6urFu.vk7Y9iVMd/TtpIwGrH04cdWVE3u");

            migrationBuilder.UpdateData(
                schema: "iam",
                table: "Users",
                keyColumn: "Id",
                keyValue: 3L,
                column: "PasswordHash",
                value: "$2a$11$BNZ3qEZQJePuZ1YTNMJs4OiHuKnTQLKwv3Pb6dNPfYXi5Xm.min.e");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailedAttempts",
                schema: "iam",
                table: "VerificationCodes");

            migrationBuilder.DropColumn(
                name: "LockedUntil",
                schema: "iam",
                table: "VerificationCodes");

            migrationBuilder.UpdateData(
                schema: "iam",
                table: "Users",
                keyColumn: "Id",
                keyValue: 1L,
                column: "PasswordHash",
                value: "$2a$11$YtI/zzu9sbzivTgGf1/br.HowJjU8ARb6CkhPCe7bJWzEaC9WSwHu");

            migrationBuilder.UpdateData(
                schema: "iam",
                table: "Users",
                keyColumn: "Id",
                keyValue: 2L,
                column: "PasswordHash",
                value: "$2a$11$44IL3U5.La1SCte3ydFxMOXhxepVGvVYf1k552IAt7xw3cEcQvye.");

            migrationBuilder.UpdateData(
                schema: "iam",
                table: "Users",
                keyColumn: "Id",
                keyValue: 3L,
                column: "PasswordHash",
                value: "$2a$11$A4PHtR5O5tyXDY6.y8myz.Nw2UwGxckkIiEIPQKDiRdLQKibmVYdK");
        }
    }
}
