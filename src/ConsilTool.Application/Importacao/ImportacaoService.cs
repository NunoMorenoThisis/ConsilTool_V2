using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Options;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;
using ConsilTool.Domain.Rules;
using Microsoft.Extensions.Options;

namespace ConsilTool.Application.Importacao;

public record ErroLinha(int? Linha, string? Vin, string Mensagem);
public record ResumoImportacao(string Origem, int Inseridas, IReadOnlyList<ErroLinha> Erros, IReadOnlyList<string> Avisos);

/// <summary>
/// Grava as linhas lidas (Excel, texto, PDF) em staging, a tabela Veiculos da ConsilTool. NUNCA toca na Emp_WEB.
/// Linhas inválidas (VIN mal formado, duplicado…) não entram e são listadas com o motivo; as válidas entram.
/// </summary>
public class ImportacaoService(IVeiculoRepository repo, IEmpWebReader emp, IEquivalenciaRepository equivs, IAuditService audit, ICurrentUser user, IOptions<VeiculoOptions> opts)
{
    public async Task<ResumoImportacao> ImportarAsync(ResultadoLeitura leitura, OrigemImportacao origem, string? ficheiro,
        string? tipoLote, string lote, CancellationToken ct = default)
    {
        var erros = new List<ErroLinha>();
        var novos = new List<Veiculo>();
        var vinsDoLote = new HashSet<string>();
        var agora = DateTime.Now;
        var tiposOk = opts.Value.TiposImport;
        // Marcas da faturação (só leitura) para resolver a marca já na importação; se a Emp_WEB falhar, a importação segue e a marca resolve-se ao validar
        IReadOnlyList<ItemCodigo> marcas = [];
        ILookup<(string, string), EquivalenciaModelo> equivalencias = Enumerable.Empty<EquivalenciaModelo>().ToLookup(e => (e.CodMarca, e.TextoOrigem));
        try
        {
            marcas = await emp.ListarMarcasAsync(ct);
            equivalencias = (await equivs.ListarTodasAsync(ct)).ToLookup(e => (e.CodMarca, e.TextoOrigem));
        }
        catch (Exception) { /* sem marcas: fica por resolver */ }
        var modelosCache = new Dictionary<string, IReadOnlyList<ItemCodigo>>();
        async Task<IReadOnlyList<ItemCodigo>> Modelos(string cod)
        {
            if (modelosCache.TryGetValue(cod, out var m)) return m;
            try { return modelosCache[cod] = await emp.ListarModelosAsync(cod, ct); } catch (Exception) { return modelosCache[cod] = []; }
        }

        foreach (var l in leitura.Linhas)
        {
            var vin = Vin.Normalizar(l.Vin);
            if (!Vin.EhValido(vin)) { erros.Add(new ErroLinha(l.LinhaOrigem, l.Vin, "VIN inválido ou em falta (tem de ter 17 caracteres alfanuméricos).")); continue; }
            if (!vinsDoLote.Add(vin) || await repo.ObterPorVinAsync(vin, ct) is not null)
            { erros.Add(new ErroLinha(l.LinhaOrigem, vin, "VIN duplicado: já existe nesta aplicação (ou repetido no ficheiro).")); continue; }
            if ((l.Observacoes?.Length ?? 0) > opts.Value.ObservacoesMaxLength)
            { erros.Add(new ErroLinha(l.LinhaOrigem, vin, $"Observações com mais de {opts.Value.ObservacoesMaxLength} caracteres.")); continue; }

            var (mat, anterior) = Matricula.Resolver(l.Matricula, vin);   // >6 caracteres → últimos 6 do VIN
            var tipo = !string.IsNullOrWhiteSpace(l.TipoImport) ? l.TipoImport!.Trim() : tipoLote;
            // coincide com os tipos conhecidos sem distinguir maiúsculas (Impus/IMPUS)
            tipo = tiposOk.FirstOrDefault(t => string.Equals(t, tipo, StringComparison.OrdinalIgnoreCase)) ?? tipo;

            var incertos = l.Incertos?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim().ToLowerInvariant()).Distinct().ToList() ?? [];
            if (string.IsNullOrWhiteSpace(mat) && !incertos.Contains("matricula")) incertos.Add("matricula");

            // Marca: igualdade pela descrição ou código, sem maiúsculas nem acentos (mesma regra da validação)
            var nMarca = TextoNormalizado.Normalizar(l.Marca);
            var marca = nMarca == "" ? null : marcas.FirstOrDefault(x => TextoNormalizado.Normalizar(x.Descricao) == nMarca || TextoNormalizado.Normalizar(x.Codigo) == nMarca);

            // Modelo (só se a marca foi resolvida): equivalência memorizada e, se não houver, igualdade normalizada (como na validação)
            ItemCodigo? modelo = null; var porEquivalencia = false;
            var nModelo = TextoNormalizado.Normalizar(l.Modelo);
            if (marca is not null && nModelo != "")
            {
                var modelos = await Modelos(marca.Codigo);
                var eq = equivalencias[(marca.Codigo, nModelo)].FirstOrDefault();
                modelo = eq is null ? null : modelos.FirstOrDefault(x => x.Codigo == eq.CodModelo);
                if (modelo is not null) porEquivalencia = true;
                else modelo = modelos.FirstOrDefault(x => TextoNormalizado.Normalizar(x.Descricao) == nModelo);
            }

            novos.Add(new Veiculo
            {
                CodMarca = marca?.Codigo, DescMarca = marca?.Descricao,
                CodModelo = modelo?.Codigo, DescModelo = modelo?.Descricao, ModeloPorEquivalencia = porEquivalencia,
                Vin = vin, Matricula = mat, MatriculaAnterior = anterior, Km = l.Km is > 0 ? l.Km.Value : 0, TipoImport = string.IsNullOrWhiteSpace(tipo) ? null : tipo,
                MarcaTexto = Limitar(l.Marca, 100), ModeloTexto = Limitar(l.Modelo, 200),
                Observacoes = string.IsNullOrWhiteSpace(l.Observacoes) ? null : l.Observacoes.Trim(),
                CamposIncertos = incertos.Count > 0 ? string.Join(',', incertos) : null,
                Origem = origem, FicheiroOrigem = Limitar(ficheiro, 260), LinhaOrigem = l.LinhaOrigem, Lote = lote,
                Estado = EstadoVeiculo.PorValidar, CriadoEm = agora, CriadoPor = user.Nome,
            });
        }

        if (novos.Count > 0)
        {
            await repo.AdicionarVariosAsync(novos, ct);
            await audit.RegistarVariosAsync(novos.Select(v => new AuditEntry
            {
                Quando = agora, Utilizador = user.Nome, Accao = "VeiculoInseridoStaging", VeiculoId = v.Id,
                Detalhe = $"Origem: {origem}" + (ficheiro is null ? "" : $"; ficheiro: {ficheiro}") + (v.LinhaOrigem is null ? "" : $"; linha {v.LinhaOrigem}"),
            }), ct);
        }
        await audit.RegistarAsync("Importacao", detalhe: $"{origem} {ficheiro}: {novos.Count} inseridas, {erros.Count} com erro", ct: ct);
        return new ResumoImportacao(ficheiro ?? origem.ToString(), novos.Count, erros, leitura.Avisos);
    }

    private static string? Limitar(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : (s.Trim().Length <= max ? s.Trim() : s.Trim()[..max]);
}
