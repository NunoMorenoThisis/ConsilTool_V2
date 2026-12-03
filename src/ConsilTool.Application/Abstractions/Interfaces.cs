using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;

namespace ConsilTool.Application.Abstractions;

public record ItemCodigo(string Codigo, string Descricao);

/// <summary>Leitura (só leitura!) da Emp_WEB.</summary>
public interface IEmpWebReader
{
    Task<IReadOnlyList<ItemCodigo>> ListarMarcasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemCodigo>> ListarModelosAsync(string codMarca, CancellationToken ct = default);
}

/// <summary>Utilizador autenticado no pedido atual.</summary>
public interface ICurrentUser { string Nome { get; } }

public interface IAuditService
{
    Task RegistarAsync(string accao, int? veiculoId = null, string? detalhe = null, string? utilizador = null, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEntry>> HistoricoAsync(int veiculoId, CancellationToken ct = default);
}

public record VeiculoFiltro(string? Texto, EstadoVeiculo? Estado, OrigemImportacao? Origem, bool? Importado);
public record PaginaResultado<T>(IReadOnlyList<T> Itens, int Total, int Pagina, int TamanhoPagina)
{
    public int TotalPaginas => (int)Math.Ceiling(Total / (double)TamanhoPagina);
}

public interface IVeiculoRepository
{
    Task<PaginaResultado<Veiculo>> ListarAsync(VeiculoFiltro f, int pagina, int tamanho, CancellationToken ct = default);
    Task<Veiculo?> ObterAsync(int id, CancellationToken ct = default);
    Task<Veiculo?> ObterPorVinAsync(string vin, CancellationToken ct = default);
    Task<Veiculo?> ObterPorMatriculaAsync(string matricula, CancellationToken ct = default);
    Task<IReadOnlyList<Veiculo>> PesquisarMatriculaAsync(string texto, int max, CancellationToken ct = default);
    Task AdicionarAsync(Veiculo v, CancellationToken ct = default);
    Task GuardarAsync(CancellationToken ct = default);
    Task ApagarAsync(Veiculo v, CancellationToken ct = default);
    Task<Dictionary<EstadoVeiculo, int>> ContarPorEstadoAsync(CancellationToken ct = default);
}
