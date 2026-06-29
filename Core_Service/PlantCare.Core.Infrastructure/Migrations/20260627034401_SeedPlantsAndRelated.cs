using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PlantCare.Core.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedPlantsAndRelated : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "core",
                table: "Plants",
                columns: new[] { "Id", "AcquiredDate", "CreatedAt", "CurrentHealthScore", "DeletedAt", "ImageUrl", "IsDeleted", "LastFertilizedAt", "LastWateredAt", "Location", "NextWateringAt", "Notes", "PlantName", "SpeciesId", "UpdatedAt", "UserId" },
                values: new object[,]
                {
                    { 1L, new DateTime(2024, 3, 15, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2024, 3, 15, 0, 0, 0, 0, DateTimeKind.Utc), (byte)85, null, "https://example.com/plants/monstera1.jpg", false, new DateTime(2026, 5, 10, 9, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 6, 22, 9, 0, 0, 0, DateTimeKind.Utc), "Phòng khách", new DateTime(2026, 6, 29, 9, 0, 0, 0, DateTimeKind.Utc), "Cây trồng đầu tiên, tưới nước đều đặn mỗi tuần.", "Monstera của mẹ", 1L, null, 3L },
                    { 2L, new DateTime(2024, 5, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2024, 5, 1, 0, 0, 0, 0, DateTimeKind.Utc), (byte)92, null, null, false, null, new DateTime(2026, 6, 15, 8, 0, 0, 0, DateTimeKind.Utc), "Phòng làm việc", new DateTime(2026, 6, 29, 8, 0, 0, 0, DateTimeKind.Utc), "Rất dễ chăm, ít cần tưới.", "Snake Plant bàn làm việc", 2L, null, 3L },
                    { 3L, new DateTime(2024, 6, 10, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2024, 6, 10, 0, 0, 0, 0, DateTimeKind.Utc), (byte)78, null, "https://example.com/plants/pothos1.jpg", false, new DateTime(2026, 4, 20, 7, 30, 0, 0, DateTimeKind.Utc), new DateTime(2026, 6, 24, 7, 30, 0, 0, DateTimeKind.Utc), "Ban công", new DateTime(2026, 7, 1, 7, 30, 0, 0, DateTimeKind.Utc), "Lá hơi vàng gần đây, cần theo dõi.", "Pothos ban công", 3L, null, 3L },
                    { 4L, new DateTime(2024, 2, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2024, 2, 1, 0, 0, 0, 0, DateTimeKind.Utc), (byte)95, null, null, false, new DateTime(2026, 5, 20, 10, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 6, 25, 10, 0, 0, 0, DateTimeKind.Utc), "Văn phòng admin", new DateTime(2026, 7, 2, 10, 0, 0, 0, DateTimeKind.Utc), "Cây trang trí văn phòng.", "Monstera văn phòng", 1L, null, 1L }
                });

            migrationBuilder.InsertData(
                schema: "core",
                table: "UserNotificationSettings",
                columns: new[] { "Id", "IsEnabled", "NotificationType", "UserId" },
                values: new object[,]
                {
                    { 1L, true, 0, 3L },
                    { 2L, true, 1, 3L },
                    { 3L, true, 2, 3L },
                    { 4L, false, 3, 3L },
                    { 5L, true, 4, 3L },
                    { 6L, true, 5, 1L }
                });

            migrationBuilder.InsertData(
                schema: "core",
                table: "CareLogs",
                columns: new[] { "Id", "ActionDate", "ActionType", "CreatedAt", "Notes", "PlantId" },
                values: new object[,]
                {
                    { 1L, new DateTime(2026, 6, 22, 9, 0, 0, 0, DateTimeKind.Utc), 0, new DateTime(2026, 6, 22, 9, 0, 0, 0, DateTimeKind.Utc), "Tưới 200ml nước, đất đã khô.", 1L },
                    { 2L, new DateTime(2026, 5, 10, 9, 0, 0, 0, DateTimeKind.Utc), 1, new DateTime(2026, 5, 10, 9, 0, 0, 0, DateTimeKind.Utc), "Bón phân NPK 20-20-15.", 1L },
                    { 3L, new DateTime(2026, 6, 15, 8, 0, 0, 0, DateTimeKind.Utc), 0, new DateTime(2026, 6, 15, 8, 0, 0, 0, DateTimeKind.Utc), "Tưới nhẹ, đất vẫn còn ẩm.", 2L },
                    { 4L, new DateTime(2026, 6, 24, 7, 30, 0, 0, DateTimeKind.Utc), 0, new DateTime(2026, 6, 24, 7, 30, 0, 0, DateTimeKind.Utc), "Tưới 150ml nước.", 3L },
                    { 5L, new DateTime(2026, 6, 18, 7, 30, 0, 0, DateTimeKind.Utc), 4, new DateTime(2026, 6, 18, 7, 30, 0, 0, DateTimeKind.Utc), "Phun thuốc trừ rệp, lá có dấu hiệu bị côn trùng.", 3L },
                    { 6L, new DateTime(2026, 6, 10, 10, 0, 0, 0, DateTimeKind.Utc), 2, new DateTime(2026, 6, 10, 10, 0, 0, 0, DateTimeKind.Utc), "Cắt tỉa lá vàng, dây leo đã dài.", 4L }
                });

            migrationBuilder.InsertData(
                schema: "core",
                table: "PlantSymptoms",
                columns: new[] { "Id", "Notes", "PlantId", "RecordedAt", "SeverityLevel", "SymptomId" },
                values: new object[,]
                {
                    { 1L, "Một vài lá phía dưới chuyển vàng.", 1L, new DateTime(2026, 6, 20, 9, 0, 0, 0, DateTimeKind.Utc), 1, 1 },
                    { 2L, "Nhiều lá vàng, kiểm tra độ ẩm đất.", 3L, new DateTime(2026, 6, 23, 7, 30, 0, 0, DateTimeKind.Utc), 2, 1 },
                    { 3L, "Phát hiện rệp ở mặt dưới lá.", 3L, new DateTime(2026, 6, 18, 7, 30, 0, 0, DateTimeKind.Utc), 3, 6 }
                });

            // Sync sequence after seeding Plants table
            migrationBuilder.Sql("SELECT setval('core.\"Plants_Id_seq\"', (SELECT MAX(\"Id\") FROM core.\"Plants\"));");
            migrationBuilder.Sql("SELECT setval('core.\"CareLogs_Id_seq\"', (SELECT MAX(\"Id\") FROM core.\"CareLogs\"));");
            migrationBuilder.Sql("SELECT setval('core.\"PlantSymptoms_Id_seq\"', (SELECT MAX(\"Id\") FROM core.\"PlantSymptoms\"));");
            migrationBuilder.Sql("SELECT setval('core.\"UserNotificationSettings_Id_seq\"', (SELECT MAX(\"Id\") FROM core.\"UserNotificationSettings\"));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 3L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 4L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 5L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 6L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 3L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "UserNotificationSettings",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "UserNotificationSettings",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "UserNotificationSettings",
                keyColumn: "Id",
                keyValue: 3L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "UserNotificationSettings",
                keyColumn: "Id",
                keyValue: 4L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "UserNotificationSettings",
                keyColumn: "Id",
                keyValue: 5L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "UserNotificationSettings",
                keyColumn: "Id",
                keyValue: 6L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 3L);

            migrationBuilder.DeleteData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 4L);
        }
    }
}
