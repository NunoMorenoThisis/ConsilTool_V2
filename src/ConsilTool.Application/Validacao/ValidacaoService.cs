using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Veiculos;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;
using ConsilTool.Domain.Rules;

namespace ConsilTool.Application.Validacao;

public record ResumoValidacao(int Total, int Validos, int ComErro);

/// <summary>
/// Botão Validar: volta a verificar todos os veículos por importar (marca, modelo, VIN, matrícula, tipo)
/// contra a Emp_WEB (só leitura) e contra esta aplicação. Também trata da seleção e da rejeição.
/// </summary>
public class ValidacaoService(IVeiculoRepository repo, IEmpWebReader emp, IEquivalenciaRepository equivs,
    IAuditService audit, ICurrentUser user)
{
    public async Task<ResumoValidacao> ValidarTodosAsync(CancellationToken ct = default)
        => await ValidarAsync(await repo.ListarPorImportarAsync(ct), ct);

    public const string MsgViaturaExiste = "A viatura já existe na faturação";

    /// <summary>O utilizador confirma abrir um processo novo para uma viatura que já existe na faturação (não se insere a viatura).</summary>
    public async Task<Resultado> ConfirmarNovoProcessoAsync(int id, CancellationToken ct = default)
    {
        var r = new Resultado();
        var v = (await repo.ObterVariosAsync([id], ct)).FirstOrDefault();
        if (v is null || !v.PorImportar) { r.Erro("", "Veículo não encontrado ou já tratado."); return r; }
        if (string.IsNullOrEmpty(v.ChaveFaturacaoExistente)) { r.Erro("", "Volte a validar: a viatura não consta como existente na faturação."); return r; }
        v.NovoProcessoConfirmado = true;
        await audit.RegistarAsync("NovoProcessoConfirmado", v.Id, $"Viatura existente na faturação (chave {v.ChaveFaturacaoExistente}): abrir só um processo novo", ct: ct);
        await ValidarAsync([v], ct);                  // revalida: fica Validado se não houver mais erros
        return r;
    }

    // Valida só os veículos escolhidos no ecrã (ignora os já importados ou rejeitados)
    public async Task<ResumoValidacao> ValidarSelecionadosAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var estados = new[] { EstadoVeiculo.PorValidar, EstadoVeiculo.Validado, EstadoVeiculo.ComErro };
        var vs = (await repo.ObterVariosAsync(ids.Distinct(), ct)).Where(v => estados.Contains(v.Estado)).ToList();
        return await ValidarAsync(vs, ct);
    }

    public async Task<ResumoValidacao> ValidarAsync(List<Veiculo> vs, CancellationToken ct = default)
    {
        if (vs.Count == 0) return new(0, 0, 0);

        // Dados de referência lidos uma só vez para todo o lote
        var marcas = await emp.ListarMarcasAsync(ct);
        var tipos = (await emp.ListarTiposProcessoAsync(ct)).Select(t => t.Abreviatura.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var vinsEmp = await emp.ChavesPorVinAsync(vs.Select(v => v.Vin), ct);
        var chavesEmp = await emp.ChavesExistentesAsync(vs.Where(v => v.Matricula != "").Select(v => v.Matricula), ct);
        var equivalencias = (await equivs.ListarTodasAsync(ct)).ToLookup(e => (e.CodMarca, e.TextoOrigem));
        var porMatricula = (await repo.ListarPorMatriculasAsync(vs.Where(v => v.Matricula != "").Select(v => v.Matricula), ct))
            .ToLookup(v => v.Matricula.ToUpperInvariant());
        var modelosCache = new Dictionary<string, IReadOnlyList<ItemCodigo>>();
        async Task<IReadOnlyList<ItemCodigo>> Modelos(string marca) =>
            modelosCache.TryGetValue(marca, out var m) ? m : modelosCache[marca] = await emp.ListarModelosAsync(marca, ct);

        var agora = DateTime.Now; var historico = new List<AuditEntry>(); int ok = 0, erro = 0;
        foreach (var v in vs)
        {
            var erros = new List<string>();

            // VIN
            if (!Vin.EhValido(v.Vin)) erros.Add("VIN inválido.");
            // VIN já existente na faturação: não se insere a viatura; só se pode abrir um processo novo, depois de o utilizador confirmar
            string? chaveExistente = null;
            if (Vin.EhValido(v.Vin) && vinsEmp.TryGetValue(Vin.ChaveComparacao(v.Vin), out var chaves))
            {
                if (chaves.Count > 1) erros.Add($"O VIN existe em várias viaturas da faturação ({string.Join(", ", chaves)}): não é possível escolher a viatura.");
                else
                {
                    chaveExistente = chaves[0];
                    if (!v.NovoProcessoConfirmado) erros.Add($"{MsgViaturaExiste} (matrícula/chave {chaveExistente}). Pode abrir um processo novo.");
                }
            }
            v.ChaveFaturacaoExistente = chaveExistente;
            if (chaveExistente is null) v.NovoProcessoConfirmado = false;     // a confirmação só vale enquanto a viatura existir

            // Marca: tenta resolver pelo texto de origem (sem maiúsculas nem acentos)
            if (!string.IsNullOrEmpty(v.CodMarca) && marcas.All(m => m.Codigo != v.CodMarca)) { v.CodMarca = null; v.DescMarca = null; v.CodModelo = null; v.DescModelo = null; }
            if (string.IsNullOrEmpty(v.CodMarca) && !string.IsNullOrWhiteSpace(v.MarcaTexto))
            {
                var n = TextoNormalizado.Normalizar(v.MarcaTexto);
                var m = marcas.FirstOrDefault(x => TextoNormalizado.Normalizar(x.Descricao) == n || TextoNormalizado.Normalizar(x.Codigo) == n);
                if (m is not null) { v.CodMarca = m.Codigo; v.DescMarca = m.Descricao; }
            }
            if (string.IsNullOrEmpty(v.CodMarca)) erros.Add($"Marca inexistente ou por escolher{(string.IsNullOrWhiteSpace(v.MarcaTexto) ? "" : $": '{v.MarcaTexto}'")}.");
            else
            {
                // Modelo: código já escolhido → equivalência memorizada → igualdade exata; senão fica por escolher
                var modelos = await Modelos(v.CodMarca);
                if (!string.IsNullOrEmpty(v.CodModelo) && modelos.All(m => m.Codigo != v.CodModelo)) { v.CodModelo = null; v.DescModelo = null; v.ModeloPorEquivalencia = false; }
                if (string.IsNullOrEmpty(v.CodModelo) && !string.IsNullOrWhiteSpace(v.ModeloTexto))
                {
                    var nm = TextoNormalizado.Normalizar(v.ModeloTexto);
                    var eq = equivalencias[(v.CodMarca, nm)].FirstOrDefault();
                    var m = eq is null ? null : modelos.FirstOrDefault(x => x.Codigo == eq.CodModelo);    // a equivalência só vale se o modelo ainda existir
                    if (m is not null) { v.CodModelo = m.Codigo; v.DescModelo = m.Descricao; v.ModeloPorEquivalencia = true; }
                    else
                    {
                        m = modelos.FirstOrDefault(x => TextoNormalizado.Normalizar(x.Descricao) == nm);
                        if (m is not null) { v.CodModelo = m.Codigo; v.DescModelo = m.Descricao; v.ModeloPorEquivalencia = false; }
                    }
                }
                if (string.IsNullOrEmpty(v.CodModelo)) erros.Add($"Modelo por escolher{(string.IsNullOrWhiteSpace(v.ModeloTexto) ? "" : $": '{v.ModeloTexto}'")}.");
            }

            // Matrícula (chave na faturação)
            if (string.IsNullOrWhiteSpace(v.Matricula)) erros.Add("Matrícula em falta.");
            else
            {
                // Com novo processo confirmado a matrícula pertence à própria viatura existente; noutro caso é conflito
                if (chavesEmp.Contains(v.Matricula) && !(chaveExistente is not null && string.Equals(chaveExistente, v.Matricula, StringComparison.OrdinalIgnoreCase)))
                    erros.Add($"A matrícula '{v.Matricula}' já existe na faturação.");
                var outra = porMatricula[v.Matricula.ToUpperInvariant()].FirstOrDefault(o => o.Id != v.Id);
                if (outra is not null) erros.Add($"Conflito de matrícula '{v.Matricula}' com a viatura de VIN {outra.Vin}.");
            }

            // Tipo de importação
            if (string.IsNullOrWhiteSpace(v.TipoImport)) erros.Add("Tipo de importação por escolher.");
            else if (!tipos.Contains(v.TipoImport.Trim())) erros.Add($"O tipo '{v.TipoImport}' não existe nos tipos de processo.");

            var novoEstado = erros.Count == 0 ? EstadoVeiculo.Validado : EstadoVeiculo.ComErro;
            var msg = erros.Count == 0 ? null : string.Join(" ", erros);
            if (novoEstado != v.Estado || msg != v.MensagemErro)    // só regista no histórico quando algo muda
                historico.Add(new AuditEntry { Quando = agora, Utilizador = user.Nome, VeiculoId = v.Id,
                    Accao = novoEstado == EstadoVeiculo.Validado ? "Validado" : "ValidacaoComErro", Detalhe = msg });
            v.Estado = novoEstado; v.MensagemErro = msg;
            if (novoEstado == EstadoVeiculo.ComErro) v.Selecionado = false;   // só se marcam validados sem erros
            if (erros.Count == 0) ok++; else erro++;
        }
        await repo.GuardarAsync(ct);
        if (historico.Count > 0) await audit.RegistarVariosAsync(historico, ct);
        return new ResumoValidacao(vs.Count, ok, erro);
    }

    /// <summary>Marca ou desmarca "para importar". Só veículos validados sem erros podem ser marcados.</summary>
    public async Task<int> DefinirSelecaoAsync(IEnumerable<int> ids, bool selecionar, CancellationToken ct = default)
    {
        var vs = await repo.ObterVariosAsync(ids, ct); int n = 0; var h = new List<AuditEntry>();
        foreach (var v in vs)
        {
            if (selecionar && v.Estado != EstadoVeiculo.Validado) continue;
            if (!selecionar && v.Estado == EstadoVeiculo.Importado) continue;
            if (v.Selecionado == selecionar) continue;
            v.Selecionado = selecionar; n++;
            h.Add(new AuditEntry { Quando = DateTime.Now, Utilizador = user.Nome, VeiculoId = v.Id, Accao = selecionar ? "Selecionado" : "SelecaoRemovida" });
        }
        await repo.GuardarAsync(ct);
        if (h.Count > 0) await audit.RegistarVariosAsync(h, ct);
        return n;
    }

    /// <summary>Rejeita (não vai para importação). Fica registado quem e quando; pode ser revertido.</summary>
    public async Task<int> RejeitarAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var vs = await repo.ObterVariosAsync(ids, ct); int n = 0; var h = new List<AuditEntry>(); var agora = DateTime.Now;
        foreach (var v in vs.Where(x => x.PorImportar))
        {
            v.Estado = EstadoVeiculo.Rejeitado; v.Selecionado = false; v.RejeitadoEm = agora; v.RejeitadoPor = user.Nome; n++;
            h.Add(new AuditEntry { Quando = agora, Utilizador = user.Nome, VeiculoId = v.Id, Accao = "Rejeitado" });
        }
        await repo.GuardarAsync(ct);
        if (h.Count > 0) await audit.RegistarVariosAsync(h, ct);
        return n;
    }

    /// <summary>Repõe um rejeitado: volta a por validar.</summary>
    public async Task<int> ReporAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var vs = await repo.ObterVariosAsync(ids, ct); int n = 0; var h = new List<AuditEntry>(); var agora = DateTime.Now;
        foreach (var v in vs.Where(x => x.Estado == EstadoVeiculo.Rejeitado))
        {
            v.Estado = EstadoVeiculo.PorValidar; v.RejeitadoEm = null; v.RejeitadoPor = null; v.MensagemErro = null; n++;
            h.Add(new AuditEntry { Quando = agora, Utilizador = user.Nome, VeiculoId = v.Id, Accao = "Reposto" });
        }
        await repo.GuardarAsync(ct);
        if (h.Count > 0) await audit.RegistarVariosAsync(h, ct);
        return n;
    }
}
