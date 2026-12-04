using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ConsilTool.Application.Faturacao;

public record ResultadoImportacao(Guid ExecucaoId, int Importados, IReadOnlyList<ImportacaoErro> Erros);

/// <summary>
/// Botão "Importar para a base de dados": envia SÓ os veículos validados e selecionados, um a um
/// (cada viatura na sua transação, dentro do IBillingSender). Uma falha não afeta as outras.
/// </summary>
public class EnvioFaturacaoService(IVeiculoRepository repo, IBillingSender sender, IImportacaoErroRepository erros,
    IAuditService audit, ICurrentUser user, ILogger<EnvioFaturacaoService> log)
{
    public async Task<int> ContarPendentesAsync(CancellationToken ct = default) => (await repo.ListarSelecionadosValidosAsync(ct)).Count;

    public async Task<ResultadoImportacao> ImportarSelecionadosAsync(CancellationToken ct = default)
    {
        var execId = Guid.NewGuid(); var falhas = new List<ImportacaoErro>(); int ok = 0;
        var lista = await repo.ListarSelecionadosValidosAsync(ct);
        await audit.RegistarAsync("ImportacaoIniciada", detalhe: $"{lista.Count} veículos selecionados; execução {execId}", ct: ct);

        foreach (var v in lista)
        {
            if (string.IsNullOrEmpty(v.CodMarca) || string.IsNullOrEmpty(v.CodModelo) || string.IsNullOrEmpty(v.TipoImport))
            { falhas.Add(Falha(execId, v, "Dados incompletos: volte a validar o veículo.")); continue; }

            ResultadoEnvio r;
            try
            {
                var agora = DateTime.Now;     // a data do processo é a da importação (o trigger valida a ordem das datas)
                r = await sender.EnviarAsync(new VeiculoParaEnvio(v.Matricula, v.MatriculaAnterior, v.Vin, v.CodMarca, v.CodModelo, v.Km, v.TipoImport, v.NovoProcessoConfirmado ? v.ChaveFaturacaoExistente : null), user.Nome, agora, ct);
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Falha inesperada ao enviar a viatura {Vin} para a faturação", v.Vin);
                r = new ResultadoEnvio(false, "Falha na inserção na base de dados de faturação.");
            }

            if (!r.Ok)
            {
                var f = Falha(execId, v, r.Erro ?? "Falha na inserção na base de dados de faturação.");
                falhas.Add(f);
                v.MensagemErro = f.Mensagem;      // mantém-se por importar e selecionado, para corrigir e repetir
                await TentarGuardarAsync(v, ct);
                await audit.RegistarAsync("ImportacaoFalhada", v.Id, f.Mensagem, ct: ct);
                continue;
            }

            // A transação da faturação já foi confirmada: só agora se marca como enviado
            v.Estado = EstadoVeiculo.Importado; v.Selecionado = false; v.MensagemErro = null;
            v.ImportadoEm = r.DataInsercao ?? DateTime.Now; v.ImportadoPor = user.Nome; v.NumeroProcesso = r.NumeroProcesso;
            try { await repo.GuardarAsync(ct); }
            catch (Exception ex)
            {
                // Situação grave: gravado na faturação mas não aqui. Não reimportar (a validação do VIN o impediria de qualquer forma).
                log.LogCritical(ex, "Viatura {Vin} gravada na faturação (processo {Proc}) mas o registo local falhou", v.Vin, r.NumeroProcesso);
                falhas.Add(Falha(execId, v, $"Gravada na faturação (processo {r.NumeroProcesso}) mas falhou o registo local. Não importar de novo; contacte o administrador."));
                continue;
            }
            await audit.RegistarAsync("ImportadoFaturacao", v.Id, v.NovoProcessoConfirmado ? $"Processo {v.NumeroProcesso} (novo processo sobre a viatura existente {v.ChaveFaturacaoExistente})" : $"Processo {v.NumeroProcesso}", ct: ct);
            ok++;
        }

        if (falhas.Count > 0) await erros.AdicionarVariosAsync(falhas, ct);
        await audit.RegistarAsync("ImportacaoConcluida", detalhe: $"{ok} importados, {falhas.Count} com erro; execução {execId}", ct: ct);
        return new ResultadoImportacao(execId, ok, falhas);
    }

    private ImportacaoErro Falha(Guid exec, Veiculo v, string msg) => new()
    { ExecucaoId = exec, Quando = DateTime.Now, Utilizador = user.Nome, VeiculoId = v.Id, Vin = v.Vin, Marca = v.DescMarca ?? v.MarcaTexto, Modelo = v.DescModelo ?? v.ModeloTexto, Mensagem = msg };

    private async Task TentarGuardarAsync(Veiculo v, CancellationToken ct)
    { try { await repo.GuardarAsync(ct); } catch (Exception ex) { log.LogError(ex, "Não foi possível guardar o erro da viatura {Vin}", v.Vin); } }
}
