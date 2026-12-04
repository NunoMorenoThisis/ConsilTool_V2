using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsilTool.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NovoProcessoViaturaExistente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChaveFaturacaoExistente",
                table: "Veiculos",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NovoProcessoConfirmado",
                table: "Veiculos",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChaveFaturacaoExistente",
                table: "Veiculos");

            migrationBuilder.DropColumn(
                name: "NovoProcessoConfirmado",
                table: "Veiculos");
        }
    }
}
