using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantCare.Core.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationEnhancements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Link",
                schema: "core",
                table: "Notifications",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReadAt",
                schema: "core",
                table: "Notifications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "RelatedEntityId",
                schema: "core",
                table: "Notifications",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RelatedEntityType",
                schema: "core",
                table: "Notifications",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SenderId",
                schema: "core",
                table: "Notifications",
                type: "bigint",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "core",
                table: "ExpertProfiles",
                columns: new[] { "Id", "AverageRating", "CreatedAt", "Description", "IsDeleted", "RatingCount", "Specialization", "UpdatedAt", "UserId" },
                values: new object[] { 1L, 4.7999999999999998, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Chuyên gia chăm sóc cây cảnh nhiệt đới với hơn 5 năm kinh nghiệm. Chuyên trị các loại bệnh cây trồng nhà kính.", false, 1, "Cây cảnh nhiệt đới & Monstera", null, 2L });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "core",
                table: "ExpertProfiles",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DropColumn(
                name: "Link",
                schema: "core",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "ReadAt",
                schema: "core",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "RelatedEntityId",
                schema: "core",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "RelatedEntityType",
                schema: "core",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "SenderId",
                schema: "core",
                table: "Notifications");
        }
    }
}
