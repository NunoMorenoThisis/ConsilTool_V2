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
}
