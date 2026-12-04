using System.Reflection;
using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Validacao;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;

namespace ConsilTool.Tests;

/// <summary>Regra: viatura que já existe na faturação (mesmo VIN) não se insere; pede-se confirmação para abrir só um processo novo.</summary>
public class NovoProcessoTests
{
    // Implementa qualquer interface: métodos por omissão devolvem Task concluída / valor por omissão; os que interessam são dados em "respostas"
    private class Falso<T> : DispatchProxy where T : class
    {
        public Dictionary<string, object?> Respostas { get; } = [];
        protected override object? Invoke(MethodInfo? m, object?[]? args)
        {
            var valor = Respostas.TryGetValue(m!.Name, out var r) ? r : null;
            var tipo = m.ReturnType;
            if (tipo == typeof(Task)) return Task.CompletedTask;
            if (tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var t = tipo.GetGenericArguments()[0];
                valor ??= t.IsValueType ? Activator.CreateInstance(t) : null;
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(t).Invoke(null, [valor]);
            }
            return valor;
        }
        public static (T Obj, Falso<T> Cfg) Criar() { var o = Create<T, Falso<T>>(); return (o, (Falso<T>)(object)o); }
    }

    private sealed class Utilizador : ICurrentUser { public string Nome => "teste"; }

    private static (ValidacaoService Svc, Veiculo V) Montar(Dictionary<string, List<string>> vinsEmp, HashSet<string>? chaves = null, bool confirmado = false)
    {
        var v = new Veiculo { Id = 1, Vin = "VF7SXHMRVPT555585", Matricula = "555585", CodMarca = "CIT", DescMarca = "CITROEN", CodModelo = "C3", DescModelo = "C3",
            MarcaTexto = "Citroen", ModeloTexto = "C3", TipoImport = "Novo", Estado = EstadoVeiculo.PorValidar, NovoProcessoConfirmado = confirmado };
        var (emp, e) = Falso<IEmpWebReader>.Criar();
        e.Respostas["ListarMarcasAsync"] = (IReadOnlyList<ItemCodigo>)[new("CIT", "CITROEN")];
        e.Respostas["ListarModelosAsync"] = (IReadOnlyList<ItemCodigo>)[new("C3", "C3")];
        e.Respostas["ListarTiposProcessoAsync"] = (IReadOnlyList<TipoProcesso>)[new("Novo", 1, false)];
        e.Respostas["ChavesPorVinAsync"] = vinsEmp;
        e.Respostas["ChavesExistentesAsync"] = chaves ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var (repo, r) = Falso<IVeiculoRepository>.Criar();
        r.Respostas["ObterVariosAsync"] = new List<Veiculo> { v };
        r.Respostas["ListarPorMatriculasAsync"] = new List<Veiculo>();
        var (eq, q) = Falso<IEquivalenciaRepository>.Criar(); q.Respostas["ListarTodasAsync"] = new List<EquivalenciaModelo>();
        var (aud, _) = Falso<IAuditService>.Criar();
        return (new ValidacaoService(repo, emp, eq, aud, new Utilizador()), v);
    }

    [Fact]
    public async Task Vin_existente_sem_confirmacao_fica_com_aviso_e_a_chave_da_viatura()
    {
        var (svc, v) = Montar(new() { ["VF7SXHMRVPT555585"] = ["555585"] }, ["555585"]);
        await svc.ValidarAsync([v]);
        Assert.Equal(EstadoVeiculo.ComErro, v.Estado);
        Assert.Equal("555585", v.ChaveFaturacaoExistente);
        Assert.Contains("já existe na faturação", v.MensagemErro);
        Assert.Contains("processo novo", v.MensagemErro);
    }

    [Fact]
    public async Task Confirmar_novo_processo_valida_a_viatura_existente()
    {
        var (svc, v) = Montar(new() { ["VF7SXHMRVPT555585"] = ["555585"] }, ["555585"]);
        await svc.ValidarAsync([v]);
        var r = await svc.ConfirmarNovoProcessoAsync(1);
        Assert.True(r.Ok);
        Assert.True(v.NovoProcessoConfirmado);
        Assert.Equal(EstadoVeiculo.Validado, v.Estado);       // a matrícula é a própria chave existente: não é conflito
        Assert.Null(v.MensagemErro);
    }

    [Fact]
    public async Task Sem_viatura_existente_nao_ha_confirmacao_possivel()
    {
        var (svc, v) = Montar([]);
        await svc.ValidarAsync([v]);
        Assert.Equal(EstadoVeiculo.Validado, v.Estado);
        Assert.Null(v.ChaveFaturacaoExistente);
        Assert.False((await svc.ConfirmarNovoProcessoAsync(1)).Ok);
    }

    [Fact]
    public async Task Confirmacao_antiga_perde_validade_se_a_viatura_deixou_de_existir()
    {
        var (svc, v) = Montar([], confirmado: true);
        await svc.ValidarAsync([v]);
        Assert.False(v.NovoProcessoConfirmado);
        Assert.Equal(EstadoVeiculo.Validado, v.Estado);
    }

    [Fact]
    public async Task Vin_em_varias_viaturas_nao_permite_novo_processo()
    {
        var (svc, v) = Montar(new() { ["VF7SXHMRVPT555585"] = ["A1", "B2"] }, confirmado: true);
        await svc.ValidarAsync([v]);
        Assert.Equal(EstadoVeiculo.ComErro, v.Estado);
        Assert.Contains("várias viaturas", v.MensagemErro);
    }

    [Fact]
    public async Task Matricula_de_outra_viatura_continua_a_ser_conflito_mesmo_com_confirmacao()
    {
        var (svc, v) = Montar(new() { ["VF7SXHMRVPT555585"] = ["999999"] }, ["999999", "555585"], confirmado: true);
        await svc.ValidarAsync([v]);
        Assert.Equal(EstadoVeiculo.ComErro, v.Estado);
        Assert.Contains("já existe na faturação", v.MensagemErro);
    }
}
