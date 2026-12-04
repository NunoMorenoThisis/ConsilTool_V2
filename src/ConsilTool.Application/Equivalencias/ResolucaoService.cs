using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Veiculos;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;
using ConsilTool.Domain.Rules;

namespace ConsilTool.Application.Equivalencias;

public record Proposta(string Codigo, string Descricao, double Pontos);

/// <summary>
/// Resolução no ecrã de validação: o operador ESCOLHE a marca e o modelo existentes na Emp_WEB
/// (não se criam marcas/modelos, por decisão de projeto) e pode memorizar a equivalência.
/// </summary>
public class ResolucaoService(IVeiculoRepository repo, IEmpWebReader emp, IEquivalenciaRepository equivs,
    IAuditService audit, ICurrentUser user)
{
    public async Task<Resultado> EscolherMarcaAsync(int id, string codMarca, CancellationToken ct = default)
    {
        var r = new Resultado();
        var v = (await repo.ObterVariosAsync([id], ct)).FirstOrDefault();
        if (v is null || !v.PorImportar) { r.Erro("", "Veículo não encontrado ou já importado."); return r; }
        var marca = (await emp.ListarMarcasAsync(ct)).FirstOrDefault(m => m.Codigo == codMarca);
        if (marca is null) { r.Erro("", "A marca não existe na base de dados de faturação."); return r; }
        var antes = v.DescMarca ?? v.MarcaTexto;
        if (v.CodMarca != marca.Codigo) { v.CodModelo = null; v.DescModelo = null; v.ModeloPorEquivalencia = false; }   // a marca limita os modelos
        v.CodMarca = marca.Codigo; v.DescMarca = marca.Descricao;
        Repor(v);
        await repo.GuardarAsync(ct);
        await audit.RegistarAsync("MarcaEscolhida", v.Id, $"'{antes}' → {marca.Descricao} ({marca.Codigo})", ct: ct);
        return r;
    }

    /// <summary>Escolhe o modelo; aplica-se às outras linhas do lote com a mesma marca e o mesmo texto; memoriza se pedido.</summary>
    public async Task<(Resultado Resultado, int Aplicadas)> EscolherModeloAsync(int id, string codModelo, bool memorizar, CancellationToken ct = default)
    {
        var r = new Resultado();
        var v = (await repo.ObterVariosAsync([id], ct)).FirstOrDefault();
        if (v is null || !v.PorImportar) { r.Erro("", "Veículo não encontrado ou já importado."); return (r, 0); }
        if (string.IsNullOrEmpty(v.CodMarca)) { r.Erro("", "Escolha primeiro a marca."); return (r, 0); }
        var modelo = (await emp.ListarModelosAsync(v.CodMarca, ct)).FirstOrDefault(m => m.Codigo == codModelo);
        if (modelo is null) { r.Erro("", "O modelo não existe para a marca escolhida."); return (r, 0); }

        var texto = TextoNormalizado.Normalizar(v.ModeloTexto);
        var antes = v.DescModelo ?? v.ModeloTexto;
        v.CodModelo = modelo.Codigo; v.DescModelo = modelo.Descricao; v.ModeloPorEquivalencia = false; Repor(v);
        await audit.RegistarAsync("ModeloEscolhido", v.Id, $"'{antes}' → {modelo.Descricao} ({modelo.Codigo})", ct: ct);

        if (memorizar && texto != "") await MemorizarAsync(v.CodMarca, texto, modelo, ct);

        // outras linhas do lote com a mesma marca e o mesmo texto de modelo
        int aplicadas = 0; var h = new List<AuditEntry>(); var marcaTxt = TextoNormalizado.Normalizar(v.MarcaTexto);
        if (texto != "")
            foreach (var o in (await repo.ListarPorLoteAsync(v.Lote, ct)).Where(x => x.Id != v.Id && TextoNormalizado.Normalizar(x.ModeloTexto) == texto))
            {
                var mesmaMarca = o.CodMarca == v.CodMarca || (string.IsNullOrEmpty(o.CodMarca) && marcaTxt != "" && TextoNormalizado.Normalizar(o.MarcaTexto) == marcaTxt);
                if (!mesmaMarca) continue;
                o.CodMarca = v.CodMarca; o.DescMarca = v.DescMarca;
                o.CodModelo = modelo.Codigo; o.DescModelo = modelo.Descricao; o.ModeloPorEquivalencia = memorizar; Repor(o);
                h.Add(new AuditEntry { Quando = DateTime.Now, Utilizador = user.Nome, VeiculoId = o.Id, Accao = "ModeloEscolhido", Detalhe = $"Aplicado do mesmo lote: {modelo.Descricao} ({modelo.Codigo})" });
                aplicadas++;
            }
        await repo.GuardarAsync(ct);
        if (h.Count > 0) await audit.RegistarVariosAsync(h, ct);
        return (r, aplicadas);
    }

    /// <summary>Modelos mais parecidos da marca, para o operador confirmar.</summary>
    public async Task<IReadOnlyList<Proposta>> PropostasAsync(int id, CancellationToken ct = default)
    {
        var v = (await repo.ObterVariosAsync([id], ct)).FirstOrDefault();
        if (v is null || string.IsNullOrEmpty(v.CodMarca) || string.IsNullOrWhiteSpace(v.ModeloTexto)) return [];
        var modelos = await emp.ListarModelosAsync(v.CodMarca, ct);
        return TextoNormalizado.Propostas(v.ModeloTexto, modelos.Select(m => (m.Codigo, m.Descricao)))
            .Select(p => new Proposta(p.Codigo, p.Descricao, p.Pontos)).ToList();
    }

    private async Task MemorizarAsync(string codMarca, string texto, ItemCodigo modelo, CancellationToken ct)
    {
        var e = await equivs.ProcurarAsync(codMarca, texto, ct);
        if (e is null)
        {
            await equivs.AdicionarAsync(new EquivalenciaModelo { CodMarca = codMarca, TextoOrigem = texto, CodModelo = modelo.Codigo, DescModelo = modelo.Descricao, CriadoPor = user.Nome, CriadoEm = DateTime.Now }, ct);
            await audit.RegistarAsync("EquivalenciaCriada", detalhe: $"{codMarca} / '{texto}' → {modelo.Codigo}", ct: ct);
        }
        else
        {
            e.CodModelo = modelo.Codigo; e.DescModelo = modelo.Descricao; e.AlteradoPor = user.Nome; e.AlteradoEm = DateTime.Now;
            await equivs.GuardarAsync(ct);
            await audit.RegistarAsync("EquivalenciaAlterada", detalhe: $"{codMarca} / '{texto}' → {modelo.Codigo}", ct: ct);
        }
    }

    // Depois de uma alteração o veículo volta a por validar
    private static void Repor(Veiculo v) { v.Estado = EstadoVeiculo.PorValidar; v.Selecionado = false; v.MensagemErro = null; v.AlteradoEm = DateTime.Now; }
}
