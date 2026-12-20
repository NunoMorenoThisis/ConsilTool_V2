using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Options;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;
using ConsilTool.Domain.Rules;
using Microsoft.Extensions.Options;

namespace ConsilTool.Application.Veiculos;

/// <summary>Dados editáveis de um veículo (formulário manual e edição).</summary>
public class VeiculoInput
{
    public string? Vin { get; set; }
    public string? CodMarca { get; set; }
    public string? CodModelo { get; set; }
    public int Km { get; set; }
    public string? TipoImport { get; set; }
    public string? Matricula { get; set; }
    public string? Observacoes { get; set; }
}

/// <summary>Resultado de uma operação: erros por campo (chave vazia = erro geral).</summary>
public class Resultado
{
    public Dictionary<string, string> Erros { get; } = new();
    public bool Ok => Erros.Count == 0;
    public int? Id { get; set; }
    public void Erro(string campo, string msg) => Erros[campo] = msg;
}

/// <summary>Regras de negócio do CRUD de veículos.</summary>
public class VeiculoService(IVeiculoRepository repo, IEmpWebReader emp, IAuditService audit,
    ICurrentUser user, IOptions<VeiculoOptions> opts)
{
    private readonly VeiculoOptions _o = opts.Value;

    public Task<PaginaResultado<Veiculo>> ListarAsync(VeiculoFiltro f, int pagina, int tamanho, CancellationToken ct = default)
        => repo.ListarAsync(f, pagina, tamanho, ct);

    public Task<(List<string> Marcas, List<string> Modelos)> OpcoesFiltroAsync(string? marca, CancellationToken ct = default) => repo.OpcoesFiltroAsync(marca, ct);

    public Task<Veiculo?> ObterAsync(int id, CancellationToken ct = default) => repo.ObterAsync(id, ct);
    public Task<PaginaResultado<Veiculo>> ListarValidacaoAsync(ValidacaoFiltro f, int pagina, int tamanho, CancellationToken ct = default) => repo.ListarValidacaoAsync(f, pagina, tamanho, ct);
    public IAsyncEnumerable<Veiculo> StreamAsync(VeiculoFiltro f) => repo.StreamAsync(f);
    public IAsyncEnumerable<Veiculo> StreamValidacaoAsync(ValidacaoFiltro f) => repo.StreamValidacaoAsync(f);

    public Task<Dictionary<EstadoVeiculo, int>> ContagensAsync(CancellationToken ct = default) => repo.ContarPorEstadoAsync(ct);

    public Task<IReadOnlyList<Veiculo>> PesquisarMatriculaAsync(string texto, CancellationToken ct = default)
        => repo.PesquisarMatriculaAsync(texto, 50, ct);

    public async Task<Resultado> CriarAsync(VeiculoInput i, OrigemImportacao origem, CancellationToken ct = default)
    {
        var v = new Veiculo { Origem = origem, CriadoEm = DateTime.Now, CriadoPor = user.Nome };
        var r = await AplicarAsync(v, i, ct);
        if (!r.Ok) return r;
        await repo.AdicionarAsync(v, ct);
        await audit.RegistarAsync("VeiculoCriado", v.Id, $"Origem: {origem}; VIN {v.Vin}; matrícula {v.Matricula}", ct: ct);
        r.Id = v.Id;
        return r;
    }

    public async Task<Resultado> AtualizarAsync(int id, VeiculoInput i, CancellationToken ct = default)
    {
        var r = new Resultado();
        var v = await repo.ObterAsync(id, ct);
        if (v is null) { r.Erro("", "Veículo não encontrado."); return r; }
        if (v.Estado == EstadoVeiculo.Importado) { r.Erro("", "Um veículo já importado para a faturação não pode ser editado."); return r; }

        var antes = Snapshot(v);
        r = await AplicarAsync(v, i, ct);
        if (!r.Ok) return r;

        v.AlteradoEm = DateTime.Now; v.AlteradoPor = user.Nome;
        v.Estado = EstadoVeiculo.PorValidar;          // editado depois de validado → volta a por validar
        v.Selecionado = false; v.MensagemErro = null;
        await repo.GuardarAsync(ct);

        // histórico: valor anterior → novo, campo a campo
        var depois = Snapshot(v);
        var difs = depois.Where(p => antes[p.Key] != p.Value).Select(p => $"{p.Key}: '{antes[p.Key]}' → '{p.Value}'");
        await audit.RegistarAsync("VeiculoEditado", v.Id, string.Join("; ", difs), ct: ct);
        r.Id = v.Id;
        return r;
    }

    public async Task<Resultado> ApagarAsync(int id, CancellationToken ct = default)
    {
        var r = new Resultado();
        var v = await repo.ObterAsync(id, ct);
        if (v is null) { r.Erro("", "Veículo não encontrado."); return r; }
        if (v.Estado == EstadoVeiculo.Importado) { r.Erro("", "Um veículo já importado para a faturação não pode ser apagado."); return r; }
        await repo.ApagarAsync(v, ct);
        await audit.RegistarAsync("VeiculoApagado", null, $"ID {id}; VIN {v.Vin}; matrícula {v.Matricula}", ct: ct);
        return r;
    }

    /// <summary>
    /// Edição em linha de um campo de um veículo em staging (vin, matricula, km, tipo, obs).
    /// Depois da edição o estado volta a por validar e a seleção é retirada; o valor anterior fica no histórico.
    /// </summary>
    public async Task<Resultado> EditarCampoAsync(int id, string campo, string? valor, CancellationToken ct = default)
    {
        var r = new Resultado();
        var v = (await repo.ObterVariosAsync([id], ct)).FirstOrDefault();
        if (v is null) { r.Erro("", "Veículo não encontrado."); return r; }
        if (v.Estado == EstadoVeiculo.Importado) { r.Erro("", "Um veículo já importado não pode ser editado."); return r; }
        valor = valor?.Trim();
        string antes, depois;
        switch (campo)
        {
            case "vin":
                var vin = Vin.Normalizar(valor);
                if (!Vin.EhValido(vin)) { r.Erro(campo, "O VIN deve ter exatamente 17 caracteres alfanuméricos, sem espaços nem símbolos."); return r; }
                var outro = await repo.ObterPorVinAsync(vin, ct);
                if (outro is not null && outro.Id != v.Id) { r.Erro(campo, $"Já existe um veículo com este VIN (matrícula {outro.Matricula})."); return r; }
                antes = v.Vin; v.Vin = vin; depois = vin;
                v.NovoProcessoConfirmado = false; v.ChaveFaturacaoExistente = null;   // outro VIN: a confirmação anterior deixa de valer
                if (v.MatriculaAnterior is not null) (v.Matricula, v.MatriculaAnterior) = Matricula.Resolver(v.MatriculaAnterior, vin);   // os 6 últimos do VIN mudam com ele
                Certeza(v, "vin");
                break;
            case "matricula":
                if (string.IsNullOrWhiteSpace(valor)) { r.Erro(campo, "A matrícula é obrigatória."); return r; }
                var (mat, ant) = Matricula.Resolver(valor, v.Vin);
                var outra = await repo.ObterPorMatriculaAsync(mat, ct);
                if (outra is not null && outra.Id != v.Id) { r.Erro(campo, $"A matrícula '{mat}' já pertence à viatura com VIN {outra.Vin}. Introduza uma matrícula diferente."); return r; }
                antes = v.Matricula; v.Matricula = mat; v.MatriculaAnterior = ant; depois = mat;
                Certeza(v, "matricula");
                break;
            case "km":
                if (!int.TryParse(valor, out var km) || km < 0) { r.Erro(campo, "Quilómetros inválidos."); return r; }
                antes = v.Km.ToString(); v.Km = km; depois = valor!; Certeza(v, "km");
                break;
            case "tipo":
                if (string.IsNullOrWhiteSpace(valor)) { v.TipoImport = null; antes = ""; depois = ""; break; }
                var tipos = (await emp.ListarTiposProcessoAsync(ct)).Select(t => t.Abreviatura.Trim()).ToList();
                var t = tipos.FirstOrDefault(x => string.Equals(x, valor, StringComparison.OrdinalIgnoreCase));
                if (t is null) { r.Erro(campo, "O tipo de importação não existe nos tipos de processo."); return r; }
                antes = v.TipoImport ?? ""; v.TipoImport = t; depois = t;
                break;
            case "obs":
                if ((valor?.Length ?? 0) > _o.ObservacoesMaxLength) { r.Erro(campo, $"As observações têm no máximo {_o.ObservacoesMaxLength} caracteres."); return r; }
                antes = v.Observacoes ?? ""; v.Observacoes = string.IsNullOrEmpty(valor) ? null : valor; depois = valor ?? "";
                break;
            default: r.Erro("", "Campo desconhecido."); return r;
        }
        if (antes == depois) return r;
        v.AlteradoEm = DateTime.Now; v.AlteradoPor = user.Nome;
        if (v.PorImportar) { v.Estado = EstadoVeiculo.PorValidar; v.Selecionado = false; v.MensagemErro = null; }
        await repo.GuardarAsync(ct);
        await audit.RegistarAsync("VeiculoEditado", v.Id, $"{campo}: '{antes}' → '{depois}'", ct: ct);
        return r;
    }

    // O operador corrigiu o campo: deixa de estar assinalado como incerto
    private static void Certeza(Veiculo v, string campo)
    {
        if (v.CamposIncertos is null) return;
        var resto = v.CamposIncertos.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(c => c != campo).ToArray();
        v.CamposIncertos = resto.Length == 0 ? null : string.Join(',', resto);
    }

    /// <summary>Valida o input e copia-o para a entidade, aplicando as regras do VIN, da matrícula e da marca/modelo.</summary>
    private async Task<Resultado> AplicarAsync(Veiculo v, VeiculoInput i, CancellationToken ct)
    {
        var r = new Resultado();

        // VIN: 17 alfanuméricos, único (nesta aplicação)
        var vin = Vin.Normalizar(i.Vin);
        if (!Vin.EhValido(vin)) r.Erro(nameof(i.Vin), "O VIN deve ter exatamente 17 caracteres alfanuméricos, sem espaços nem símbolos.");
        else
        {
            var outro = await repo.ObterPorVinAsync(vin, ct);
            if (outro is not null && outro.Id != v.Id) r.Erro(nameof(i.Vin), "Já existe um veículo com este VIN nesta aplicação.");
        }

        // Marca e modelo existem na Emp_WEB
        string? descMarca = null, descModelo = null;
        if (string.IsNullOrWhiteSpace(i.CodMarca)) r.Erro(nameof(i.CodMarca), "A marca é obrigatória.");
        else
        {
            descMarca = (await emp.ListarMarcasAsync(ct)).FirstOrDefault(m => m.Codigo == i.CodMarca)?.Descricao;
            if (descMarca is null) r.Erro(nameof(i.CodMarca), "A marca não existe na base de dados de faturação.");
        }
        if (string.IsNullOrWhiteSpace(i.CodModelo)) r.Erro(nameof(i.CodModelo), "O modelo é obrigatório.");
        else if (descMarca is not null)
        {
            descModelo = (await emp.ListarModelosAsync(i.CodMarca!, ct)).FirstOrDefault(m => m.Codigo == i.CodModelo)?.Descricao;
            if (descModelo is null) r.Erro(nameof(i.CodModelo), "O modelo não existe para a marca escolhida.");
        }

        if (i.Km < 0) r.Erro(nameof(i.Km), "Os quilómetros não podem ser negativos.");
        if (string.IsNullOrWhiteSpace(i.TipoImport) || !_o.TiposImport.Contains(i.TipoImport))
            r.Erro(nameof(i.TipoImport), "Escolha um tipo de importação válido.");
        if ((i.Observacoes?.Length ?? 0) > _o.ObservacoesMaxLength)
            r.Erro(nameof(i.Observacoes), $"As observações têm no máximo {_o.ObservacoesMaxLength} caracteres.");

        // Matrícula: >6 caracteres → últimos 6 do VIN; conflito de chave assinalado ao operador
        string? matFinal = null, matAnterior = null;
        if (string.IsNullOrWhiteSpace(i.Matricula)) r.Erro(nameof(i.Matricula), "A matrícula é obrigatória.");
        else if (Vin.EhValido(vin))
        {
            (matFinal, matAnterior) = Matricula.Resolver(i.Matricula, vin);
            var outra = await repo.ObterPorMatriculaAsync(matFinal, ct);
            if (outra is not null && outra.Id != v.Id)
                r.Erro(nameof(i.Matricula), $"A matrícula resultante '{matFinal}' já pertence à viatura com VIN {outra.Vin}. Introduza uma matrícula diferente.");
        }

        if (!r.Ok) return r;
        v.Vin = vin; v.CodMarca = i.CodMarca; v.DescMarca = descMarca; v.CodModelo = i.CodModelo; v.DescModelo = descModelo;
        v.Km = i.Km; v.TipoImport = i.TipoImport; v.Matricula = matFinal!; v.MatriculaAnterior = matAnterior;
        v.Observacoes = string.IsNullOrWhiteSpace(i.Observacoes) ? null : i.Observacoes.Trim();
        return r;
    }

    private static Dictionary<string, string> Snapshot(Veiculo v) => new()
    {
        ["VIN"] = v.Vin, ["Marca"] = v.DescMarca ?? "", ["Modelo"] = v.DescModelo ?? "", ["Km"] = v.Km.ToString(),
        ["Tipo"] = v.TipoImport ?? "", ["Matrícula"] = v.Matricula, ["Observações"] = v.Observacoes ?? "",
    };
}
