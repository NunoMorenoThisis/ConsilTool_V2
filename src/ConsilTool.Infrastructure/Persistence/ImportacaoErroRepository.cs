using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConsilTool.Infrastructure.Persistence;

public class ImportacaoErroRepository(ConsilDbContext db) : IImportacaoErroRepository
{
    public async Task AdicionarVariosAsync(IEnumerable<ImportacaoErro> erros, CancellationToken ct = default) { db.ImportacaoErros.AddRange(erros); await db.SaveChangesAsync(ct); }
    public Task<List<ImportacaoErro>> UltimosAsync(int n, CancellationToken ct = default) => db.ImportacaoErros.AsNoTracking().OrderByDescending(e => e.Id).Take(n).ToListAsync(ct);
    public Task<List<ImportacaoErro>> DaExecucaoAsync(Guid id, CancellationToken ct = default) => db.ImportacaoErros.AsNoTracking().Where(e => e.ExecucaoId == id).OrderBy(e => e.Id).ToListAsync(ct);

    public async Task<PaginaResultado<ImportacaoErro>> ListarAsync(int pagina, int tamanho, CancellationToken ct = default)
    {
        var q = db.ImportacaoErros.AsNoTracking();
        var total = await q.CountAsync(ct);
        return new PaginaResultado<ImportacaoErro>(await q.OrderByDescending(e => e.Id).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct), total, pagina, tamanho);
    }
}
