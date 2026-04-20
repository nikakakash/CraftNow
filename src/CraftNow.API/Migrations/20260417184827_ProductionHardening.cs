using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftNow.API.Migrations
{
    /// <inheritdoc />
    public partial class ProductionHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop indexes we're replacing with broader composite ones.
            migrationBuilder.DropIndex(
                name: "IX_Bookings_CraftsmanId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_CustomerId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bids_JobRequestId",
                table: "Bids");

            // --- Soft-delete columns ---------------------------------------
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt", table: "Reviews",
                type: "timestamp without time zone", nullable: true);
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted", table: "Reviews",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt", table: "JobRequests",
                type: "timestamp without time zone", nullable: true);
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted", table: "JobRequests",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt", table: "Bookings",
                type: "timestamp without time zone", nullable: true);
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted", table: "Bookings",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt", table: "AspNetUsers",
                type: "timestamp without time zone", nullable: true);
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted", table: "AspNetUsers",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword", table: "AspNetUsers",
                type: "boolean", nullable: false, defaultValue: false);

            // --- Trades: CSV string -> Postgres integer[] ------------------
            // 1. Add the new column as nullable so existing rows pass the NOT NULL check.
            migrationBuilder.AddColumn<List<int>>(
                name: "TradeIds", table: "AspNetUsers",
                type: "integer[]", nullable: true);

            // 2. Backfill from the old CSV column.
            migrationBuilder.Sql(@"
                UPDATE ""AspNetUsers""
                SET ""TradeIds"" = CASE
                    WHEN ""Trades"" IS NULL OR ""Trades"" = '' THEN ARRAY[]::integer[]
                    ELSE string_to_array(""Trades"", ',')::integer[]
                END;
            ");

            // 3. Now enforce NOT NULL with an empty-array default.
            migrationBuilder.Sql(@"
                ALTER TABLE ""AspNetUsers""
                ALTER COLUMN ""TradeIds"" SET NOT NULL,
                ALTER COLUMN ""TradeIds"" SET DEFAULT ARRAY[]::integer[];
            ");

            // 4. Drop the legacy CSV column.
            migrationBuilder.DropColumn(
                name: "Trades",
                table: "AspNetUsers");

            // --- xmin concurrency token ------------------------------------
            // xmin is a Postgres system column present on every row. We don't ADD it;
            // it's already there. The OnModelCreating config maps RowVersion -> xmin
            // and tells EF it's a concurrency token. Nothing to do in SQL.

            // --- New indexes ----------------------------------------------
            migrationBuilder.CreateIndex(
                name: "IX_JobRequests_Status_CreatedAt",
                table: "JobRequests",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CraftsmanId_Status",
                table: "Bookings",
                columns: new[] { "CraftsmanId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CustomerId_Status",
                table: "Bookings",
                columns: new[] { "CustomerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Bids_JobRequestId_Status",
                table: "Bids",
                columns: new[] { "JobRequestId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_Role_IsDeleted",
                table: "AspNetUsers",
                columns: new[] { "Role", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_TradeIds_Gin",
                table: "AspNetUsers",
                column: "TradeIds")
                .Annotation("Npgsql:IndexMethod", "gin");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_JobRequests_Status_CreatedAt", table: "JobRequests");
            migrationBuilder.DropIndex(name: "IX_Bookings_CraftsmanId_Status", table: "Bookings");
            migrationBuilder.DropIndex(name: "IX_Bookings_CustomerId_Status", table: "Bookings");
            migrationBuilder.DropIndex(name: "IX_Bids_JobRequestId_Status", table: "Bids");
            migrationBuilder.DropIndex(name: "IX_AspNetUsers_Role_IsDeleted", table: "AspNetUsers");
            migrationBuilder.DropIndex(name: "IX_AspNetUsers_TradeIds_Gin", table: "AspNetUsers");

            // Restore the CSV Trades column from int[] (best-effort; no xmin restore needed).
            migrationBuilder.AddColumn<string>(
                name: "Trades", table: "AspNetUsers",
                type: "text", nullable: false, defaultValue: "");
            migrationBuilder.Sql(@"
                UPDATE ""AspNetUsers""
                SET ""Trades"" = COALESCE(array_to_string(""TradeIds"", ','), '');
            ");

            migrationBuilder.DropColumn(name: "TradeIds", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "MustChangePassword", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "DeletedAt", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "Bookings");
            migrationBuilder.DropColumn(name: "DeletedAt", table: "Bookings");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "JobRequests");
            migrationBuilder.DropColumn(name: "DeletedAt", table: "JobRequests");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "Reviews");
            migrationBuilder.DropColumn(name: "DeletedAt", table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CraftsmanId", table: "Bookings", column: "CraftsmanId");
            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CustomerId", table: "Bookings", column: "CustomerId");
            migrationBuilder.CreateIndex(
                name: "IX_Bids_JobRequestId", table: "Bids", column: "JobRequestId");
        }
    }
}
