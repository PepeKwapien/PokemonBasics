using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PokemonBasics.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class CurrentEvolutionsAndAbilitySlug : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "Region",
                table: "Generations",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "AllowedNatures",
                table: "Evolutions",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Chance",
                table: "Evolutions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConditionExpression",
                table: "Evolutions",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DefaultMethod",
                table: "Evolutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "GameId",
                table: "Evolutions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinDamageTaken",
                table: "Evolutions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinMoveCount",
                table: "Evolutions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinSteps",
                table: "Evolutions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NearSpecialRock",
                table: "Evolutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsMultiplayer",
                table: "Evolutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "Evolutions",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UsedMoveId",
                table: "Evolutions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Slug",
                table: "Abilities",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Evolutions_GameId",
                table: "Evolutions",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_Evolutions_UsedMoveId",
                table: "Evolutions",
                column: "UsedMoveId");

            migrationBuilder.AddForeignKey(
                name: "FK_Evolutions_Games_GameId",
                table: "Evolutions",
                column: "GameId",
                principalTable: "Games",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Evolutions_Moves_UsedMoveId",
                table: "Evolutions",
                column: "UsedMoveId",
                principalTable: "Moves",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Evolutions_Games_GameId",
                table: "Evolutions");

            migrationBuilder.DropForeignKey(
                name: "FK_Evolutions_Moves_UsedMoveId",
                table: "Evolutions");

            migrationBuilder.DropIndex(
                name: "IX_Evolutions_GameId",
                table: "Evolutions");

            migrationBuilder.DropIndex(
                name: "IX_Evolutions_UsedMoveId",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "AllowedNatures",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "Chance",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "ConditionExpression",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "DefaultMethod",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "GameId",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "MinDamageTaken",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "MinMoveCount",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "MinSteps",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "NearSpecialRock",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "NeedsMultiplayer",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "UsedMoveId",
                table: "Evolutions");

            migrationBuilder.DropColumn(
                name: "Slug",
                table: "Abilities");

            migrationBuilder.AlterColumn<int>(
                name: "Region",
                table: "Generations",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
