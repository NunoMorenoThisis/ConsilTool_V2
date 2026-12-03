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
        var q = db.Veiculos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.Texto))
        {
            var t = f.Texto.Trim();
            var tm = Matricula.Normalizar(t);
            q = q.Where(v => v.Vin.Contains(t.ToUpper()) || v.Matricula.Replace("-", "").Replace(" ", "").Contains(tm)
                          || (v.DescMarca != null && v.DescMarca.Contains(t)) || (v.DescModelo != null && v.DescModelo.Contains(t)));
        }
        if (f.Estado is { } e) q = q.Where(v => v.Estado == e);
        if (f.Origem is { } o) q = q.Where(v => v.Origem == o);
        if (f.Importado is { } imp) q = q.Where(v => (v.Estado == EstadoVeiculo.Importado) == imp);

        var total = await q.CountAsync(ct);
        var itens = await q.OrderByDescending(v => v.Id).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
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
