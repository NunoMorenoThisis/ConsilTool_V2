using Microsoft.Data.SqlClient;

namespace ConsilTool.Infrastructure.Billing;

/// <summary>Traduz os erros dos triggers e da base de dados da faturação em mensagens claras.</summary>
public static class ErrosFaturacao
{
    private static readonly (string Codigo, string Mensagem)[] Conhecidos =
    {
        ("EtiErrorBD_Viaturas00001", "Já existe outra viatura na faturação com a mesma matrícula."),
        ("EtiErrorBD_Viaturas00002", "Já existe outra viatura na faturação com o mesmo chassis (VIN)."),
        ("EtiErrorBD_Viaturas00003", "Já existe outra viatura na faturação com o mesmo número de série."),
        ("EtiErrorBD_ProcessoSTD00001", "A data do processo é anterior à de um número menor da mesma secção, tipo e exercício na faturação."),
        ("EtiErrorBD_ProcessoSTD00002", "A data do processo é posterior à de um número maior da mesma secção, tipo e exercício na faturação."),
    };

    public static string Traduzir(SqlException ex)
    {
        var textos = ex.Errors.Cast<SqlError>().Select(e => e.Message).Append(ex.Message);
        foreach (var t in textos)
            foreach (var (cod, msg) in Conhecidos)
                if (t.Contains(cod, StringComparison.OrdinalIgnoreCase)) return msg;
        if (ex.Number is 2627 or 2601) return "Já existe um registo com a mesma chave na faturação (duplicado).";
        if (ex.Number == 1205) return "Conflito de acesso na base de dados de faturação (deadlock). Tente de novo.";
        return "Falha na inserção na base de dados de faturação.";
    }
}
