using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsilTool.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Fase2e3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Veiculos_Matricula",
                table: "Veiculos");

            migrationBuilder.AlterColumn<string>(
                name: "MensagemErro",
                table: "Veiculos",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CamposIncertos",
                table: "Veiculos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Lote",
                table: "Veiculos",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MarcaTexto",
                table: "Veiculos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ModeloPorEquivalencia",
                table: "Veiculos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModeloTexto",
                table: "Veiculos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroProcesso",
                table: "Veiculos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Detalhe",
                table: "Auditoria",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "Equivalencias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodMarca = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TextoOrigem = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CodModelo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DescModelo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CriadoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AlteradoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AlteradoEm = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equivalencias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportacaoErros",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExecucaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quando = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Utilizador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    VeiculoId = table.Column<int>(type: "int", nullable: true),
                    Vin = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Marca = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Modelo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Mensagem = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportacaoErros", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Veiculos_Lote",
                table: "Veiculos",
                column: "Lote");

            migrationBuilder.CreateIndex(
                name: "IX_Veiculos_Matricula",
                table: "Veiculos",
                column: "Matricula");

            migrationBuilder.CreateIndex(
                name: "IX_Equivalencias_CodMarca_TextoOrigem",
                table: "Equivalencias",
                columns: new[] { "CodMarca", "TextoOrigem" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportacaoErros_ExecucaoId",
                table: "ImportacaoErros",
                column: "ExecucaoId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportacaoErros_Quando",
                table: "ImportacaoErros",
                column: "Quando");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Equivalencias");

            migrationBuilder.DropTable(
                name: "ImportacaoErros");

            migrationBuilder.DropIndex(
                name: "IX_Veiculos_Lote",
                table: "Veiculos");

            migrationBuilder.DropIndex(
                name: "IX_Veiculos_Matricula",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "CamposIncertos",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "Lote",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "MarcaTexto",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "ModeloPorEquivalencia",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "ModeloTexto",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "NumeroProcesso",
                table: "Veiculos");

            migrationBuilder.AlterColumn<string>(
                name: "MensagemErro",
                table: "Veiculos",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Detalhe",
                table: "Auditoria",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Veiculos_Matricula",
                table: "Veiculos",
                column: "Matricula",
                unique: true);
        }
    }
}
