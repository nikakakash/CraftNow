using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftNow.API.Migrations
{
    /// <inheritdoc />
    public partial class GrandfatherExistingCraftsmen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // All existing craftsmen who haven't gone through verification
            // (VerificationStatus = None = 0) are grandfathered in as Approved
            // so they don't suddenly vanish from customer-facing queries.
            migrationBuilder.Sql("""
                UPDATE "AspNetUsers"
                SET "VerificationStatus" = 2, "IsVerified" = true
                WHERE "Role" = 2
                  AND "VerificationStatus" = 0
                  AND "IsDeleted" = false;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reverting would set grandfathered craftsmen back to unverified,
            // which is destructive. Intentionally left empty — the Up migration
            // is a one-way data fix.
        }
    }
}
