using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantCare.IAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSeededAccountsAndHashTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Earlier migrations created an administrator, an expert, and a user whose passwords are public.
            // Accounts whose password was changed since then no longer match and are kept.
            migrationBuilder.Sql(
                """
                DELETE FROM iam."Users"
                WHERE "Id" IN (1, 2, 3) AND "PasswordHash" IN (
                    '$2a$11$R8UEaYHhw8B7VWgP77vAN.jY6ZfZBeKprnPfazdU9WaFpBMBWgBoq',
                    '$2a$11$mviH.1L5PHOhaj2TADNx6urFu.vk7Y9iVMd/TtpIwGrH04cdWVE3u',
                    '$2a$11$BNZ3qEZQJePuZ1YTNMJs4OiHuKnTQLKwv3Pb6dNPfYXi5Xm.min.e');
                """);

            // Existing tokens are stored in plain text. Users sign in again.
            migrationBuilder.Sql("""DELETE FROM iam."RefreshTokens";""");

            migrationBuilder.DropColumn(
                name: "LockedUntil",
                schema: "iam",
                table: "VerificationCodes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<System.DateTime>(
                name: "LockedUntil",
                schema: "iam",
                table: "VerificationCodes",
                type: "timestamp with time zone",
                nullable: true);
        }
    }
}
