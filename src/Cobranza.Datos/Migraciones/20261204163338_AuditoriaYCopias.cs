using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cobranza.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class AuditoriaYCopias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CarpetaCopiaExtra",
                table: "Empresa",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CopiasAutomaticas",
                table: "Empresa",
                type: "bit",
                nullable: false,
                defaultValue: true); // las bases que ya existen quedan con copias automáticas activadas

            migrationBuilder.AddColumn<int>(
                name: "DiasCopias",
                table: "Empresa",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<string>(
                name: "UltimaCopiaArchivo",
                table: "Empresa",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UltimaCopiaEn",
                table: "Empresa",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UltimoErrorCopia",
                table: "Empresa",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Auditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Equipo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ClienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Auditoria", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_ClienteId",
                table: "Auditoria",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_Fecha",
                table: "Auditoria",
                column: "Fecha");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Auditoria");

            migrationBuilder.DropColumn(
                name: "CarpetaCopiaExtra",
                table: "Empresa");

            migrationBuilder.DropColumn(
                name: "CopiasAutomaticas",
                table: "Empresa");

            migrationBuilder.DropColumn(
                name: "DiasCopias",
                table: "Empresa");

            migrationBuilder.DropColumn(
                name: "UltimaCopiaArchivo",
                table: "Empresa");

            migrationBuilder.DropColumn(
                name: "UltimaCopiaEn",
                table: "Empresa");

            migrationBuilder.DropColumn(
                name: "UltimoErrorCopia",
                table: "Empresa");
        }
    }
}
