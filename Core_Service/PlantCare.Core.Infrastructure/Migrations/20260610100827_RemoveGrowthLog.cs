using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PlantCare.Core.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveGrowthLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "core");

            migrationBuilder.CreateTable(
                name: "ConsultationRequests",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    ExpertId = table.Column<long>(type: "bigint", nullable: true),
                    PlantId = table.Column<long>(type: "bigint", nullable: false),
                    Subject = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ExpertNotes = table.Column<string>(type: "text", nullable: true),
                    Recommendations = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Severity = table.Column<int>(type: "integer", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultationRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    NotificationType = table.Column<int>(type: "integer", nullable: true),
                    IsRead = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlantSpecies",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SpeciesName = table.Column<string>(type: "text", nullable: false),
                    ScientificName = table.Column<string>(type: "text", nullable: true),
                    RecommendedWaterIntervalDays = table.Column<int>(type: "integer", nullable: true),
                    RecommendedLightLevel = table.Column<int>(type: "integer", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    CareInstructions = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlantSpecies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Symptoms",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SymptomName = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Symptoms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserNotificationSettings",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    NotificationType = table.Column<int>(type: "integer", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserNotificationSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Plants",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    SpeciesId = table.Column<long>(type: "bigint", nullable: true),
                    PlantName = table.Column<string>(type: "text", nullable: false),
                    Location = table.Column<string>(type: "text", nullable: true),
                    AcquiredDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CurrentHealthScore = table.Column<byte>(type: "smallint", nullable: true),
                    LastWateredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastFertilizedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextWateringAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Plants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Plants_PlantSpecies_SpeciesId",
                        column: x => x.SpeciesId,
                        principalSchema: "core",
                        principalTable: "PlantSpecies",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CareLogs",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlantId = table.Column<long>(type: "bigint", nullable: false),
                    ActionType = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    ActionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CareLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CareLogs_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "core",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlantSymptoms",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlantId = table.Column<long>(type: "bigint", nullable: false),
                    SymptomId = table.Column<int>(type: "integer", nullable: false),
                    SeverityLevel = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlantSymptoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlantSymptoms_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "core",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlantSymptoms_Symptoms_SymptomId",
                        column: x => x.SymptomId,
                        principalSchema: "core",
                        principalTable: "Symptoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "core",
                table: "PlantSpecies",
                columns: new[] { "Id", "CareInstructions", "CreatedAt", "Description", "IsDeleted", "RecommendedLightLevel", "RecommendedWaterIntervalDays", "ScientificName", "SpeciesName", "UpdatedAt" },
                values: new object[,]
                {
                    { 1L, "Water when top inch is dry", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Popular tropical plant", false, 1, 7, "Monstera deliciosa", "Monstera Deliciosa", null },
                    { 2L, "Water every 2-3 weeks", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Hardy plant", false, 0, 14, "Sansevieria trifasciata", "Snake Plant", null },
                    { 3L, "Water when soil feels dry", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Easy-care vine", false, 0, 7, "Epipremnum aureum", "Pothos", null }
                });

            migrationBuilder.InsertData(
                schema: "core",
                table: "Symptoms",
                columns: new[] { "Id", "Description", "SymptomName" },
                values: new object[,]
                {
                    { 1, "Leaves turning yellow", "Yellow Leaves" },
                    { 2, "Brown spots on leaves", "Brown Spots" },
                    { 3, "Plant appears wilted", "Wilted" },
                    { 4, "Soil is dry", "Dry Soil" },
                    { 5, "Roots appear brown/black", "Root Rot" },
                    { 6, "Signs of pests", "Pest Infestation" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CareLogs_PlantId",
                schema: "core",
                table: "CareLogs",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_Plants_SpeciesId",
                schema: "core",
                table: "Plants",
                column: "SpeciesId");

            migrationBuilder.CreateIndex(
                name: "IX_PlantSymptoms_PlantId",
                schema: "core",
                table: "PlantSymptoms",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_PlantSymptoms_SymptomId",
                schema: "core",
                table: "PlantSymptoms",
                column: "SymptomId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CareLogs",
                schema: "core");

            migrationBuilder.DropTable(
                name: "ConsultationRequests",
                schema: "core");

            migrationBuilder.DropTable(
                name: "Notifications",
                schema: "core");

            migrationBuilder.DropTable(
                name: "PlantSymptoms",
                schema: "core");

            migrationBuilder.DropTable(
                name: "UserNotificationSettings",
                schema: "core");

            migrationBuilder.DropTable(
                name: "Plants",
                schema: "core");

            migrationBuilder.DropTable(
                name: "Symptoms",
                schema: "core");

            migrationBuilder.DropTable(
                name: "PlantSpecies",
                schema: "core");
        }
    }
}
