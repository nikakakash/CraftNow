using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftNow.API.Migrations
{
    /// <inheritdoc />
    public partial class CraftsmanAndJobCoordinates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "JobRequests",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "JobRequests",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ServiceLatitude",
                table: "AspNetUsers",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ServiceLongitude",
                table: "AspNetUsers",
                type: "double precision",
                nullable: true);

            // Seed ServiceLatitude/Longitude for existing craftsmen from their City text.
            // A city-center coord is a coarse approximation — the craftsman can refine it
            // in /settings later. The point is that distance badges work immediately after
            // this deploys; we don't want every badge to read "unknown" until every craftsman
            // re-visits their profile. Six Georgian cities cover >99% of current users; any
            // other city stays null and the UI silently skips the distance badge.
            migrationBuilder.Sql(@"
UPDATE ""AspNetUsers"" SET ""ServiceLatitude"" = 41.7151, ""ServiceLongitude"" = 44.8271
    WHERE ""Role"" = 2 AND ""ServiceLatitude"" IS NULL AND (""City"" = 'თბილისი' OR ""City"" ILIKE 'tbilisi');
UPDATE ""AspNetUsers"" SET ""ServiceLatitude"" = 41.6168, ""ServiceLongitude"" = 41.6367
    WHERE ""Role"" = 2 AND ""ServiceLatitude"" IS NULL AND (""City"" = 'ბათუმი' OR ""City"" ILIKE 'batumi');
UPDATE ""AspNetUsers"" SET ""ServiceLatitude"" = 42.2679, ""ServiceLongitude"" = 42.7038
    WHERE ""Role"" = 2 AND ""ServiceLatitude"" IS NULL AND (""City"" = 'ქუთაისი' OR ""City"" ILIKE 'kutaisi');
UPDATE ""AspNetUsers"" SET ""ServiceLatitude"" = 41.5492, ""ServiceLongitude"" = 44.9939
    WHERE ""Role"" = 2 AND ""ServiceLatitude"" IS NULL AND (""City"" = 'რუსთავი' OR ""City"" ILIKE 'rustavi');
UPDATE ""AspNetUsers"" SET ""ServiceLatitude"" = 42.5088, ""ServiceLongitude"" = 41.8709
    WHERE ""Role"" = 2 AND ""ServiceLatitude"" IS NULL AND (""City"" = 'ზუგდიდი' OR ""City"" ILIKE 'zugdidi');
UPDATE ""AspNetUsers"" SET ""ServiceLatitude"" = 41.9847, ""ServiceLongitude"" = 44.1086
    WHERE ""Role"" = 2 AND ""ServiceLatitude"" IS NULL AND (""City"" = 'გორი' OR ""City"" ILIKE 'gori');
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "JobRequests");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "JobRequests");

            migrationBuilder.DropColumn(
                name: "ServiceLatitude",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ServiceLongitude",
                table: "AspNetUsers");
        }
    }
}
