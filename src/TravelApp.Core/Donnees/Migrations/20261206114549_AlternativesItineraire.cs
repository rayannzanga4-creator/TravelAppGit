using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelApp.Core.Donnees.Migrations
{
    /// <inheritdoc />
    public partial class AlternativesItineraire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AlternativesJson",
                table: "Voyages",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AlternativesJson",
                table: "Voyages");
        }
    }
}
