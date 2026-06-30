using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantCare.Core.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DropCurrentHealthScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentHealthScore",
                schema: "core",
                table: "Plants");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 1L,
                column: "Notes",
                value: "Tuoi 200ml nuoc, dat da kho.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 2L,
                column: "Notes",
                value: "Bon phan NPK 20-20-15.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 3L,
                column: "Notes",
                value: "Tuoi nhe, dat van con am.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 4L,
                column: "Notes",
                value: "Tuoi 150ml nuoc.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 5L,
                column: "Notes",
                value: "Phun thuoc tru rep, la co dau hieu bi con trung.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 6L,
                column: "Notes",
                value: "Cat tia la vang, day leo da dai.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 1L,
                column: "Notes",
                value: "Mot vai la phia duoi chuyen vang.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 2L,
                column: "Notes",
                value: "Nhieu la vang, kiem tra do am dat.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 3L,
                column: "Notes",
                value: "Phat hien rep o mat duoi la.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Phong khach", "Cay trong dau tien, tuoi nuoc deu dan moi tuan.", "Monstera cua me" });

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 2L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Phong lam viec", "Rat de cham, it can tuoi.", "Snake Plant ban lam viec" });

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 3L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Ban cong", "La hoi vang gan day, can theo doi.", "Pothos ban cong" });

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 4L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Van phong admin", "Cay trang tri van phong.", "Monstera van phong" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "CurrentHealthScore",
                schema: "core",
                table: "Plants",
                type: "smallint",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 1L,
                column: "Notes",
                value: "Tưới 200ml nước, đất đã khô.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 2L,
                column: "Notes",
                value: "Bón phân NPK 20-20-15.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 3L,
                column: "Notes",
                value: "Tưới nhẹ, đất vẫn còn ẩm.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 4L,
                column: "Notes",
                value: "Tưới 150ml nước.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 5L,
                column: "Notes",
                value: "Phun thuốc trừ rệp, lá có dấu hiệu bị côn trùng.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "CareLogs",
                keyColumn: "Id",
                keyValue: 6L,
                column: "Notes",
                value: "Cắt tỉa lá vàng, dây leo đã dài.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 1L,
                column: "Notes",
                value: "Một vài lá phía dưới chuyển vàng.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 2L,
                column: "Notes",
                value: "Nhiều lá vàng, kiểm tra độ ẩm đất.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "PlantSymptoms",
                keyColumn: "Id",
                keyValue: 3L,
                column: "Notes",
                value: "Phát hiện rệp ở mặt dưới lá.");

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Phòng khách", "Cây trồng đầu tiên, tưới nước đều đặn mỗi tuần.", "Monstera của mẹ" });

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 2L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Phòng làm việc", "Rất dễ chăm, ít cần tưới.", "Snake Plant bàn làm việc" });

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 3L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Ban công", "Lá hơi vàng gần đây, cần theo dõi.", "Pothos ban công" });

            migrationBuilder.UpdateData(
                schema: "core",
                table: "Plants",
                keyColumn: "Id",
                keyValue: 4L,
                columns: new[] { "Location", "Notes", "PlantName" },
                values: new object[] { "Văn phòng admin", "Cây trang trí văn phòng.", "Monstera văn phòng" });
        }
    }
}
