using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsilTool.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Vistas de LEITURA para o chat de IA (só na base da ConsilTool; nunca na Emp_WEB).
    /// O utilizador SQL do chat só tem SELECT nestas vistas (ver deploy/sql/utilizador-chat.sql).
    /// Não expõem utilizadores, palavras-passe nem eventos de login.
    /// </summary>
    public partial class VistasChat : Migration
    {
        // CREATE VIEW tem de ser a única instrução do lote: em EXEC funciona também nos scripts idempotentes (dentro de IF…BEGIN…END)
        private static string Lote(string sql) => "EXEC(N'" + sql.Replace("'", "''") + "')";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Lote(@"
CREATE VIEW dbo.vw_Chat_Veiculos AS
SELECT Id, Vin, Matricula, MatriculaAnterior,
       COALESCE(DescMarca, MarcaTexto) AS Marca, COALESCE(DescModelo, ModeloTexto) AS Modelo, MarcaTexto, ModeloTexto,
       Km, TipoImport,
       CASE Estado WHEN 1 THEN 'PorValidar' WHEN 2 THEN 'Validado' WHEN 3 THEN 'ComErro' WHEN 4 THEN 'Rejeitado' WHEN 5 THEN 'Importado' END AS Estado,
       CASE Origem WHEN 1 THEN 'Manual' WHEN 2 THEN 'Excel' WHEN 3 THEN 'Pdf' WHEN 4 THEN 'Texto' END AS Origem,
       FicheiroOrigem, CriadoEm, CriadoPor, ImportadoEm, ImportadoPor, NumeroProcesso, Observacoes, MensagemErro
FROM dbo.Veiculos"));

            migrationBuilder.Sql(Lote(@"
CREATE VIEW dbo.vw_Chat_ErrosImportacao AS
SELECT Quando, Utilizador, Vin, Marca, Modelo, Mensagem FROM dbo.ImportacaoErros"));

            migrationBuilder.Sql(Lote(@"
CREATE VIEW dbo.vw_Chat_Auditoria AS
SELECT VeiculoId, Quando, Utilizador, Accao, Detalhe FROM dbo.Auditoria WHERE VeiculoId IS NOT NULL"));

            migrationBuilder.Sql(Lote(@"
CREATE VIEW dbo.vw_Chat_Equivalencias AS
SELECT CodMarca, TextoOrigem, CodModelo, DescModelo, CriadoPor, CriadoEm FROM dbo.Equivalencias"));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW dbo.vw_Chat_Equivalencias");
            migrationBuilder.Sql("DROP VIEW dbo.vw_Chat_Auditoria");
            migrationBuilder.Sql("DROP VIEW dbo.vw_Chat_ErrosImportacao");
            migrationBuilder.Sql("DROP VIEW dbo.vw_Chat_Veiculos");
        }
    }
}
