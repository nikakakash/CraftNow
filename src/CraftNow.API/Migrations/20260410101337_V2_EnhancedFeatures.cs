using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftNow.API.Migrations
{
    /// <inheritdoc />
    public partial class V2_EnhancedFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "JobRequests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "JobRequests",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrls",
                table: "JobRequests",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Urgency",
                table: "JobRequests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "AvailabilityNote",
                table: "AspNetUsers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Favorites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CraftsmanId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Favorites", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Favorites_AspNetUsers_CraftsmanId",
                        column: x => x.CraftsmanId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Favorites_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Favorites_CraftsmanId",
                table: "Favorites",
                column: "CraftsmanId");

            migrationBuilder.CreateIndex(
                name: "IX_Favorites_UserId_CraftsmanId",
                table: "Favorites",
                columns: new[] { "UserId", "CraftsmanId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Favorites");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "JobRequests");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "JobRequests");

            migrationBuilder.DropColumn(
                name: "ImageUrls",
                table: "JobRequests");

            migrationBuilder.DropColumn(
                name: "Urgency",
                table: "JobRequests");

            migrationBuilder.DropColumn(
                name: "AvailabilityNote",
                table: "AspNetUsers");
        }
    }
}
