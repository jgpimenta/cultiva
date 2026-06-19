using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlterarDtCriada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Users",
                newName: "DtCriada");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Tasks",
                newName: "DtCriada");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "StatusHistory",
                newName: "DtCriada");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Projects",
                newName: "DtCriada");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ProjectMembers",
                newName: "DtCriada");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ProjectEvent",
                newName: "DtCriada");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Organizations",
                newName: "DtCriada");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Documents",
                newName: "DtCriada");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "Users",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "Tasks",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "StatusHistory",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "Projects",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "ProjectMembers",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "ProjectEvent",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "Organizations",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "DtCriada",
                table: "Documents",
                newName: "CreatedAt");
        }
    }
}
