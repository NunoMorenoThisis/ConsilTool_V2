using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;
using ConsilTool.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace ConsilTool.Infrastructure.Persistence;

public class VeiculoRepository(ConsilDbContext db) : IVeiculoRepository
{
    public async Task<PaginaResultado<Veiculo>> ListarAsync(VeiculoFiltro f, int pagina, int tamanho, CancellationToken ct = default)
    {
        var q = Filtrar(db.Veiculos.AsNoTracking(), f);
        var total = await q.CountAsync(ct);
        var itens = await Ordenar(q, f).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return new PaginaResultado<Veiculo>(itens, total, pagina, tamanho);
    }

    // Ordenação por coluna (lista fechada: nunca se usa o texto recebido diretamente); Id como desempate
    private static IQueryable<Veiculo> Ordenar(IQueryable<Veiculo> q, VeiculoFiltro f)
    {
        var o = f.Desc
            ? (f.Ordem switch
            {
                "vin" => q.OrderByDescending(v => v.Vin), "matricula" => q.OrderByDescending(v => v.Matricula),
                "marca" => q.OrderByDescending(v => v.DescMarca ?? v.MarcaTexto), "modelo" => q.OrderByDescending(v => v.DescModelo ?? v.ModeloTexto),
                "km" => q.OrderByDescending(v => v.Km), "tipo" => q.OrderByDescending(v => v.TipoImport), "estado" => q.OrderByDescending(v => v.Estado),
                "origem" => q.OrderByDescending(v => v.Origem), "inserido" => q.OrderByDescending(v => v.CriadoEm), "faturacao" => q.OrderByDescending(v => v.ImportadoEm),
                _ => q.OrderByDescending(v => v.Id),
            })
            : (f.Ordem switch
            {
                "vin" => q.OrderBy(v => v.Vin), "matricula" => q.OrderBy(v => v.Matricula),
                "marca" => q.OrderBy(v => v.DescMarca ?? v.MarcaTexto), "modelo" => q.OrderBy(v => v.DescModelo ?? v.ModeloTexto),
                "km" => q.OrderBy(v => v.Km), "tipo" => q.OrderBy(v => v.TipoImport), "estado" => q.OrderBy(v => v.Estado),
                "origem" => q.OrderBy(v => v.Origem), "inserido" => q.OrderBy(v => v.CriadoEm), "faturacao" => q.OrderBy(v => v.ImportadoEm),
                _ => q.OrderBy(v => v.Id),
            });
        return o.ThenByDescending(v => v.Id);
    }

    public async Task<(List<string> Marcas, List<string> Modelos)> OpcoesFiltroAsync(string? marca, CancellationToken ct = default)
    {
        var marcas = await db.Veiculos.AsNoTracking().Where(v => v.DescMarca != null).Select(v => v.DescMarca!).Distinct().OrderBy(x => x).ToListAsync(ct);
        var qm = db.Veiculos.AsNoTracking().Where(v => v.DescModelo != null);
        if (!string.IsNullOrEmpty(marca)) qm = qm.Where(v => v.DescMarca == marca);
        var modelos = await qm.Select(v => v.DescModelo!).Distinct().OrderBy(x => x).ToListAsync(ct);
        return (marcas, modelos);
    }

    // Filtro comum à listagem e à exportação (a exportação leva exatamente o que está filtrado)
    private static IQueryable<Veiculo> Filtrar(IQueryable<Veiculo> q, VeiculoFiltro f)
    {
        if (!string.IsNullOrWhiteSpace(f.Texto)) q = FiltrarTexto(q, f.Texto);
        if (f.Estado is { } e) q = q.Where(v => v.Estado == e);
        if (f.Origem is { } o) q = q.Where(v => v.Origem == o);
        if (!string.IsNullOrEmpty(f.Marca)) q = q.Where(v => v.DescMarca == f.Marca);
        if (!string.IsNullOrEmpty(f.Modelo)) q = q.Where(v => v.DescModelo == f.Modelo);
        if (f.Importado is { } imp) q = q.Where(v => (v.Estado == EstadoVeiculo.Importado) == imp);
        return q;
    }

    private static IQueryable<Veiculo> FiltrarTexto(IQueryable<Veiculo> q, string texto)
    {
        var t = texto.Trim(); var tu = t.ToUpper(); var tm = Matricula.Normalizar(t);
        return q.Where(v => v.Vin.Contains(tu) || v.Matricula.Replace("-", "").Replace(" ", "").Contains(tm)
            || (v.DescMarca != null && v.DescMarca.Contains(t)) || (v.DescModelo != null && v.DescModelo.Contains(t))
            || (v.MarcaTexto != null && v.MarcaTexto.Contains(t)) || (v.ModeloTexto != null && v.ModeloTexto.Contains(t)));
    }

    public IAsyncEnumerable<Veiculo> StreamAsync(VeiculoFiltro f) => Filtrar(db.Veiculos.AsNoTracking(), f).OrderBy(v => v.Id).AsAsyncEnumerable();

    public async Task AdicionarVariosAsync(IEnumerable<Veiculo> vs, CancellationToken ct = default) { db.Veiculos.AddRange(vs); await db.SaveChangesAsync(ct); }

    public Task<List<Veiculo>> ObterVariosAsync(IEnumerable<int> ids, CancellationToken ct = default)
    { var l = ids.Distinct().ToList(); return db.Veiculos.Where(v => l.Contains(v.Id)).ToListAsync(ct); }

    private static readonly EstadoVeiculo[] PorImp = { EstadoVeiculo.PorValidar, EstadoVeiculo.Validado, EstadoVeiculo.ComErro };

    public Task<List<Veiculo>> ListarPorImportarAsync(CancellationToken ct = default)
        => db.Veiculos.Where(v => PorImp.Contains(v.Estado)).OrderBy(v => v.Id).ToListAsync(ct);

    public Task<List<Veiculo>> ListarSelecionadosValidosAsync(CancellationToken ct = default)
        => db.Veiculos.Where(v => v.Estado == EstadoVeiculo.Validado && v.Selecionado).OrderBy(v => v.Id).ToListAsync(ct);

    public Task<List<Veiculo>> ListarPorLoteAsync(string? lote, CancellationToken ct = default)
        => db.Veiculos.Where(v => PorImp.Contains(v.Estado) && v.Lote == lote).ToListAsync(ct);

    public async Task<List<Veiculo>> ListarPorMatriculasAsync(IEnumerable<string> matriculas, CancellationToken ct = default)
    {
        var l = matriculas.Distinct().ToList(); var r = new List<Veiculo>();
        foreach (var chunk in l.Chunk(500)) r.AddRange(await db.Veiculos.AsNoTracking().Where(v => chunk.Contains(v.Matricula)).ToListAsync(ct));
        return r;
    }

    private IQueryable<Veiculo> FiltrarValidacao(ValidacaoFiltro f)
    {
        IQueryable<Veiculo> q = db.Veiculos.AsNoTracking();
        q = f.Escopo switch
        {
            EscopoValidacao.PorImportar => q.Where(v => PorImp.Contains(v.Estado)),
            EscopoValidacao.Importados => q.Where(v => v.Estado == EstadoVeiculo.Importado),
            EscopoValidacao.Rejeitados => q.Where(v => v.Estado == EstadoVeiculo.Rejeitado),
            _ => q,
        };
        if (!string.IsNullOrWhiteSpace(f.Texto)) q = FiltrarTexto(q, f.Texto);
        if (!string.IsNullOrEmpty(f.Lote)) q = q.Where(v => v.Lote == f.Lote);
        if (f.ComErro is { } ce) q = q.Where(v => (v.Estado == EstadoVeiculo.ComErro) == ce);
        return q;
    }

    public IAsyncEnumerable<Veiculo> StreamValidacaoAsync(ValidacaoFiltro f) => FiltrarValidacao(f).OrderBy(v => v.Id).AsAsyncEnumerable();

    public async Task<PaginaResultado<Veiculo>> ListarValidacaoAsync(ValidacaoFiltro f, int pagina, int tamanho, CancellationToken ct = default)
    {
        var q = FiltrarValidacao(f);
        var total = await q.CountAsync(ct);
        var itens = await q.OrderBy(v => v.Id).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return new PaginaResultado<Veiculo>(itens, total, pagina, tamanho);
    }

    public Task<Veiculo?> ObterAsync(int id, CancellationToken ct = default) => db.Veiculos.FirstOrDefaultAsync(v => v.Id == id, ct);
    public Task<Veiculo?> ObterPorVinAsync(string vin, CancellationToken ct = default) => db.Veiculos.AsNoTracking().FirstOrDefaultAsync(v => v.Vin == vin, ct);
    public Task<Veiculo?> ObterPorMatriculaAsync(string m, CancellationToken ct = default) => db.Veiculos.AsNoTracking().FirstOrDefaultAsync(v => v.Matricula == m, ct);

    public async Task<IReadOnlyList<Veiculo>> PesquisarMatriculaAsync(string texto, int max, CancellationToken ct = default)
    {
        var tm = Matricula.Normalizar(texto);       // ignora hífenes, espaços e maiúsculas; aceita parciais
        if (tm.Length == 0) return [];
        return await db.Veiculos.AsNoTracking()
            .Where(v => v.Matricula.Replace("-", "").Replace(" ", "").Contains(tm))
            .OrderBy(v => v.Matricula).Take(max).ToListAsync(ct);
    }

    public async Task AdicionarAsync(Veiculo v, CancellationToken ct = default) { db.Veiculos.Add(v); await db.SaveChangesAsync(ct); }
    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    public async Task ApagarAsync(Veiculo v, CancellationToken ct = default) { db.Veiculos.Remove(v); await db.SaveChangesAsync(ct); }

    public async Task<Dictionary<EstadoVeiculo, int>> ContarPorEstadoAsync(CancellationToken ct = default) =>
        await db.Veiculos.AsNoTracking().GroupBy(v => v.Estado).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
}
