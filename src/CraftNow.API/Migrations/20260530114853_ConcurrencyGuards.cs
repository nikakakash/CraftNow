using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftNow.API.Migrations
{
    /// <inheritdoc />
    public partial class ConcurrencyGuards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_ReviewerId",
                table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ReviewerId_CraftsmanId_BookingId",
                table: "Reviews",
                columns: new[] { "ReviewerId", "CraftsmanId", "BookingId" },
                unique: true,
                filter: "\"BookingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ReviewerId_CraftsmanId_JobRequestId",
                table: "Reviews",
                columns: new[] { "ReviewerId", "CraftsmanId", "JobRequestId" },
                unique: true,
                filter: "\"JobRequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Bids_JobRequestId_CraftsmanId",
                table: "Bids",
                columns: new[] { "JobRequestId", "CraftsmanId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_ReviewerId_CraftsmanId_BookingId",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_ReviewerId_CraftsmanId_JobRequestId",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Bids_JobRequestId_CraftsmanId",
                table: "Bids");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ReviewerId",
                table: "Reviews",
                column: "ReviewerId");
        }
    }
}
