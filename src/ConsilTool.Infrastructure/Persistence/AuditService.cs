using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConsilTool.Infrastructure.Persistence;

/// <summary>Auditoria só de inserção: não há métodos para alterar ou apagar entradas.</summary>
public class AuditService(ConsilDbContext db, ICurrentUser user) : IAuditService
{
    public async Task RegistarAsync(string accao, int? veiculoId = null, string? detalhe = null, string? utilizador = null, CancellationToken ct = default)
    {
        db.Auditoria.Add(new AuditEntry { Quando = DateTime.Now, Utilizador = utilizador ?? user.Nome, Accao = accao, VeiculoId = veiculoId, Detalhe = detalhe });
        await db.SaveChangesAsync(ct);
    }

    public async Task RegistarVariosAsync(IEnumerable<AuditEntry> entradas, CancellationToken ct = default)
    {
        db.Auditoria.AddRange(entradas);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AuditEntry>> HistoricoAsync(int veiculoId, CancellationToken ct = default) =>
        await db.Auditoria.AsNoTracking().Where(a => a.VeiculoId == veiculoId).OrderBy(a => a.Quando).ThenBy(a => a.Id).ToListAsync(ct);
}
