using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace ConsilTool.Infrastructure.Persistence;

public class EquivalenciaRepository(ConsilDbContext db) : IEquivalenciaRepository
{
    public Task<List<EquivalenciaModelo>> ListarTodasAsync(CancellationToken ct = default) => db.Equivalencias.AsNoTracking().ToListAsync(ct);

    public async Task<PaginaResultado<EquivalenciaModelo>> ListarAsync(string? texto, int pagina, int tamanho, CancellationToken ct = default)
    {
        var q = db.Equivalencias.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = TextoNormalizado.Normalizar(texto);
            q = q.Where(e => e.TextoOrigem.Contains(t) || e.CodMarca.Contains(texto.Trim()) || (e.DescModelo != null && e.DescModelo.Contains(texto.Trim())));
        }
        var total = await q.CountAsync(ct);
        var itens = await q.OrderBy(e => e.CodMarca).ThenBy(e => e.TextoOrigem).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return new PaginaResultado<EquivalenciaModelo>(itens, total, pagina, tamanho);
    }

    public Task<EquivalenciaModelo?> ObterAsync(int id, CancellationToken ct = default) => db.Equivalencias.FirstOrDefaultAsync(e => e.Id == id, ct);
    public Task<EquivalenciaModelo?> ProcurarAsync(string m, string t, CancellationToken ct = default) => db.Equivalencias.FirstOrDefaultAsync(e => e.CodMarca == m && e.TextoOrigem == t, ct);
    public async Task AdicionarAsync(EquivalenciaModelo e, CancellationToken ct = default) { db.Equivalencias.Add(e); await db.SaveChangesAsync(ct); }
    public async Task ApagarAsync(EquivalenciaModelo e, CancellationToken ct = default) { db.Equivalencias.Remove(e); await db.SaveChangesAsync(ct); }
    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
