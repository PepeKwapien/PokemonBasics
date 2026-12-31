using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PokemonBasics.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AlternateFormKinds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ChangesFromId",
                table: "AlternateForms",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "AlternateForms",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "AlternateForms",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlternateForms_ChangesFromId",
                table: "AlternateForms",
                column: "ChangesFromId");

            migrationBuilder.AddForeignKey(
                name: "FK_AlternateForms_Pokemons_ChangesFromId",
                table: "AlternateForms",
                column: "ChangesFromId",
                principalTable: "Pokemons",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AlternateForms_Pokemons_ChangesFromId",
                table: "AlternateForms");

            migrationBuilder.DropIndex(
                name: "IX_AlternateForms_ChangesFromId",
                table: "AlternateForms");

            migrationBuilder.DropColumn(
                name: "ChangesFromId",
                table: "AlternateForms");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "AlternateForms");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "AlternateForms");
        }
    }
}
