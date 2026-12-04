using ConsilTool.Application.Abstractions;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace ConsilTool.Infrastructure.EmpWeb;

/// <summary>Leitura da Emp_WEB com SQL explícito. Só SELECT; esta classe nunca escreve.</summary>
public class EmpWebReader(IConfiguration cfg) : IEmpWebReader
{
    private SqlConnection Abrir() => new(cfg.GetConnectionString("EmpWebRead")
        ?? throw new InvalidOperationException("Falta a connection string 'EmpWebRead' (user-secrets)."));

    public async Task<IReadOnlyList<ItemCodigo>> ListarMarcasAsync(CancellationToken ct = default)
    {
        await using var c = Abrir();
        var r = await c.QueryAsync<ItemCodigo>(new CommandDefinition(
            "SELECT strCodigo AS Codigo, strDescricao AS Descricao FROM dbo.Tbl_Aut_Marcas ORDER BY strDescricao", cancellationToken: ct));
        return r.ToList();
    }

    public async Task<IReadOnlyList<ItemCodigo>> ListarModelosAsync(string codMarca, CancellationToken ct = default)
    {
        await using var c = Abrir();
        var r = await c.QueryAsync<ItemCodigo>(new CommandDefinition(
            "SELECT strCodigo AS Codigo, strDescricao AS Descricao FROM dbo.Tbl_Aut_Modelos WHERE strCodMarca = @codMarca ORDER BY strDescricao",
            new { codMarca }, cancellationToken: ct));
        return r.ToList();
    }

    public async Task<IReadOnlyList<TipoProcesso>> ListarTiposProcessoAsync(CancellationToken ct = default)
    {
        await using var c = Abrir();
        var r = await c.QueryAsync<TipoProcesso>(new CommandDefinition(
            "SELECT strAbreviatura AS Abreviatura, intCodEstadoInicial AS CodEstadoInicial, bitIva2Mao AS Iva2Mao FROM dbo.Tbl_Aut_TiposProcessos", cancellationToken: ct));
        return r.ToList();
    }

    // Os chassis da faturação têm formatos variados (com espaços…): compara-se sem espaços e em maiúsculas
    public async Task<Dictionary<string, List<string>>> ChavesPorVinAsync(IEnumerable<string> vins, CancellationToken ct = default)
    {
        var chaves = vins.Select(ConsilTool.Domain.Rules.Vin.ChaveComparacao).Where(v => v != "").Distinct().ToList();
        var r = new Dictionary<string, List<string>>();
        await using var c = Abrir();
        foreach (var chunk in chaves.Chunk(500))     // em blocos, para não exceder o limite de parâmetros
            foreach (var x in await c.QueryAsync<(string Vin, string Chave)>(new CommandDefinition(
                @"SELECT UPPER(REPLACE(strNumChassis, ' ', '')) AS Vin, strChave AS Chave FROM dbo.Tbl_Aut_Viaturas
                  WHERE UPPER(REPLACE(strNumChassis, ' ', '')) IN @v", new { v = chunk }, cancellationToken: ct)))
            {
                if (!r.TryGetValue(x.Vin, out var l)) r[x.Vin] = l = [];
                if (!l.Contains(x.Chave)) l.Add(x.Chave);
            }
        return r;
    }

    public async Task<HashSet<string>> ChavesExistentesAsync(IEnumerable<string> chaves, CancellationToken ct = default)
    {
        var r = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var c = Abrir();
        foreach (var chunk in chaves.Distinct().Chunk(500))
            r.UnionWith(await c.QueryAsync<string>(new CommandDefinition(
                "SELECT strChave FROM dbo.Tbl_Aut_Viaturas WHERE strChave IN @v", new { v = chunk }, cancellationToken: ct)));
        return r;
    }
}
