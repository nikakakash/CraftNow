using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftNow.API.Migrations
{
    /// <summary>
    /// H1 — defense-in-depth for email uniqueness.
    ///
    /// Identity's <c>RequireUniqueEmail = true</c> (see AddCraftNowAuth.cs) covers
    /// the registration path via <c>UserManager.CreateAsync</c>, and AuthService
    /// explicitly checks on profile updates. This migration adds a database-level
    /// partial unique index as a third line of defense, so a direct SQL insert
    /// or a missed service check still can't create duplicate emails.
    ///
    /// The index is partial (<c>WHERE IsDeleted = false AND NormalizedEmail IS NOT NULL</c>)
    /// so that:
    ///   * soft-deleted accounts don't block email reuse by new registrations,
    ///   * Identity's allowance of null email on internal accounts keeps working.
    /// </summary>
    public partial class EnforceUniqueEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_AspNetUsers_NormalizedEmail_Unique""
                ON ""AspNetUsers"" (""NormalizedEmail"")
                WHERE ""IsDeleted"" = false AND ""NormalizedEmail"" IS NOT NULL;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_AspNetUsers_NormalizedEmail_Unique"";");
        }
    }
}
