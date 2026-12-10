using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelApp.Core.Donnees.Migrations
{
    /// <inheritdoc />
    public partial class PieceIdentite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "PieceRecto",
                table: "Clients",
                type: "mediumblob",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PieceVerifieeLe",
                table: "Clients",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PieceVerifieeParId",
                table: "Clients",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "PieceVerso",
                table: "Clients",
                type: "mediumblob",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clients_PieceVerifieeParId",
                table: "Clients",
                column: "PieceVerifieeParId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_Utilisateurs_PieceVerifieeParId",
                table: "Clients",
                column: "PieceVerifieeParId",
                principalTable: "Utilisateurs",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clients_Utilisateurs_PieceVerifieeParId",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_PieceVerifieeParId",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "PieceRecto",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "PieceVerifieeLe",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "PieceVerifieeParId",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "PieceVerso",
                table: "Clients");
        }
    }
}
