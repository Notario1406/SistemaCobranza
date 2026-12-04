using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cobranza.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class PagosRepartidosEnCuotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pagos_Cuotas_CuotaId",
                table: "Pagos");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_CuotaId",
                table: "Pagos");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_NumeroRecibo",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "CuotaId",
                table: "Pagos");

            migrationBuilder.AlterColumn<string>(
                name: "NumeroRecibo",
                table: "Pagos",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "Cuotas",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PagoCuotas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PagoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuotaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Monto = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagoCuotas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagoCuotas_Cuotas_CuotaId",
                        column: x => x.CuotaId,
                        principalTable: "Cuotas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagoCuotas_Pagos_PagoId",
                        column: x => x.PagoId,
                        principalTable: "Pagos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_NumeroRecibo",
                table: "Pagos",
                column: "NumeroRecibo",
                unique: true,
                filter: "[AnuladoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PagoCuotas_CuotaId",
                table: "PagoCuotas",
                column: "CuotaId");

            migrationBuilder.CreateIndex(
                name: "IX_PagoCuotas_PagoId",
                table: "PagoCuotas",
                column: "PagoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PagoCuotas");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_NumeroRecibo",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Cuotas");

            migrationBuilder.AlterColumn<string>(
                name: "NumeroRecibo",
                table: "Pagos",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AddColumn<Guid>(
                name: "CuotaId",
                table: "Pagos",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_CuotaId",
                table: "Pagos",
                column: "CuotaId");

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_NumeroRecibo",
                table: "Pagos",
                column: "NumeroRecibo",
                unique: true,
                filter: "[NumeroRecibo] IS NOT NULL AND [AnuladoEn] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Pagos_Cuotas_CuotaId",
                table: "Pagos",
                column: "CuotaId",
                principalTable: "Cuotas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
