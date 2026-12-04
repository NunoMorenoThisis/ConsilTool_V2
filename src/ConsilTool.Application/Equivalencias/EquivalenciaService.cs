using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Veiculos;
using ConsilTool.Domain.Entities;

namespace ConsilTool.Application.Equivalencias;

/// <summary>Gestão do ecrã Equivalências de modelos (ver, pesquisar, alterar, apagar). Criação/alteração/remoção ficam em auditoria.</summary>
public class EquivalenciaService(IEquivalenciaRepository repo, IEmpWebReader emp, IAuditService audit, ICurrentUser user)
{
    public Task<PaginaResultado<EquivalenciaModelo>> ListarAsync(string? texto, int pagina, int tamanho, CancellationToken ct = default)
        => repo.ListarAsync(texto, pagina, tamanho, ct);

    public Task<EquivalenciaModelo?> ObterAsync(int id, CancellationToken ct = default) => repo.ObterAsync(id, ct);

    public async Task<Resultado> AlterarModeloAsync(int id, string codModelo, CancellationToken ct = default)
    {
        var r = new Resultado();
        var e = await repo.ObterAsync(id, ct);
        if (e is null) { r.Erro("", "Equivalência não encontrada."); return r; }
        var m = (await emp.ListarModelosAsync(e.CodMarca, ct)).FirstOrDefault(x => x.Codigo == codModelo);
        if (m is null) { r.Erro("", "O modelo não existe para a marca da equivalência."); return r; }
        var antes = e.CodModelo;
        e.CodModelo = m.Codigo; e.DescModelo = m.Descricao; e.AlteradoPor = user.Nome; e.AlteradoEm = DateTime.Now;
        await repo.GuardarAsync(ct);
        await audit.RegistarAsync("EquivalenciaAlterada", detalhe: $"{e.CodMarca} / '{e.TextoOrigem}': {antes} → {m.Codigo}", ct: ct);
        return r;
    }

    /// <summary>Apagar: deixa de ser usada nas importações seguintes e não afeta o que já foi gravado.</summary>
    public async Task<Resultado> ApagarAsync(int id, CancellationToken ct = default)
    {
        var r = new Resultado();
        var e = await repo.ObterAsync(id, ct);
        if (e is null) { r.Erro("", "Equivalência não encontrada."); return r; }
        await repo.ApagarAsync(e, ct);
        await audit.RegistarAsync("EquivalenciaApagada", detalhe: $"{e.CodMarca} / '{e.TextoOrigem}' → {e.CodModelo}", ct: ct);
        return r;
    }
}
