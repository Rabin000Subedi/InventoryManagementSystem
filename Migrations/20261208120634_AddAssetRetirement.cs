using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetRetirement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssetRetirements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    RetirementReason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    DisposalMethod = table.Column<string>(type: "TEXT", nullable: false),
                    RetirementDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AuthorizedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    AdditionalNotes = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetRetirements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetRetirements_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetRetirements_AssetId",
                table: "AssetRetirements",
                column: "AssetId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetRetirements");
        }
    }
}
