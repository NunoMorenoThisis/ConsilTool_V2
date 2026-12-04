using System.Text.RegularExpressions;
using Dapper;

namespace ConsilTool.Infrastructure.Billing;

/// <summary>Monta INSERTs parametrizados a partir do mapeamento configurado. Nomes validados: nunca se concatena texto livre.</summary>
public static partial class BillingSql
{
    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex Identificador();

    public static string Id(string nome) =>
        Identificador().IsMatch(nome) ? $"[{nome}]" : throw new InvalidOperationException($"Nome inválido na configuração Billing: '{nome}'.");

    /// <param name="fontes">Valores das fontes "{Nome}" (já convertidos para o tipo certo).</param>
    public static (string Sql, DynamicParameters Parametros) MontarInsert(string schema, string tabela,
        IReadOnlyDictionary<string, string> mapeamento, IReadOnlyDictionary<string, object?> fontes)
    {
        if (mapeamento.Count == 0) throw new InvalidOperationException($"Falta o mapeamento de campos de '{tabela}' na configuração Billing.");
        var p = new DynamicParameters(); var cols = new List<string>(); var pars = new List<string>(); int i = 0;
        foreach (var (coluna, valor) in mapeamento)
        {
            object? v = valor;
            if (valor.Length > 2 && valor[0] == '{' && valor[^1] == '}')
            {
                var nome = valor[1..^1];
                if (!fontes.TryGetValue(nome, out v)) throw new InvalidOperationException($"Fonte desconhecida '{{{nome}}}' no mapeamento de '{tabela}'.");
            }
            cols.Add(Id(coluna)); pars.Add("@p" + i); p.Add("p" + i, v); i++;
        }
        return ($"INSERT INTO {Id(schema)}.{Id(tabela)} ({string.Join(", ", cols)}) VALUES ({string.Join(", ", pars)})", p);
    }
}
