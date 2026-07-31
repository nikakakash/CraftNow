using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftNow.API.Migrations
{
    /// <inheritdoc />
    public partial class RefreshTokenAbsoluteExpiry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The scaffolded default is DateTime.MinValue (0001-01-01). Left as-is that
            // would put every existing token past its absolute expiry the moment this
            // deploys and log out the entire user base, so the column lands nullable and
            // is backfilled before being made required.
            migrationBuilder.AddColumn<DateTime>(
                name: "AbsoluteExpiresAt",
                table: "RefreshTokens",
                type: "timestamp without time zone",
                nullable: true);

            // Backfill: 90 days from the row's own creation, matching the
            // Jwt:RefreshTokenAbsoluteDays default. Rotation writes a NEW row each time,
            // so CreatedAt on any live token is recent — in practice every currently
            // active session gets a fresh ~90-day window dated from its last refresh
            // rather than from the original login. That is a deliberate one-time grant,
            // not a bug: we have no record of when these chains actually started.
            migrationBuilder.Sql(@"
                UPDATE ""RefreshTokens""
                SET ""AbsoluteExpiresAt"" = ""CreatedAt"" + INTERVAL '90 days'
                WHERE ""AbsoluteExpiresAt"" IS NULL;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AbsoluteExpiresAt",
                table: "RefreshTokens",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AbsoluteExpiresAt",
                table: "RefreshTokens");
        }
    }
}
