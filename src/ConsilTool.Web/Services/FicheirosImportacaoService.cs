using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Importacao;
using ConsilTool.Application.Options;
using ConsilTool.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ConsilTool.Web.Services;

/// <summary>Valida os ficheiros arrastados (limites, extensão, assinatura) e encaminha cada um para o leitor certo, sempre para staging.</summary>
public class FicheirosImportacaoService(IExcelReader excel, IExtractionService ia, ImportacaoService staging,
    IOptions<ImportacaoOptions> opts, IWebHostEnvironment env, ILogger<FicheirosImportacaoService> log)
{
    private readonly ImportacaoOptions _o = opts.Value;

    /// <summary>Um resumo por ficheiro; erros de leitura de um ficheiro não impedem os restantes.</summary>
    public async Task<List<ResumoImportacao>> ProcessarAsync(IReadOnlyList<IFormFile> ficheiros, string? tipoLote, CancellationToken ct)
    {
        var res = new List<ResumoImportacao>();
        if (ficheiros.Count == 0) throw new ImportacaoException("Escolha pelo menos um ficheiro.");
        if (ficheiros.Count > _o.MaxFiles) throw new ImportacaoException($"Máximo de {_o.MaxFiles} ficheiros por lote (enviou {ficheiros.Count}).");
        var lote = Guid.NewGuid().ToString("N");

        foreach (var f in ficheiros)
        {
            try
            {
                var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                if (!_o.Extensoes.Contains(ext)) throw new ImportacaoException($"'{f.FileName}': só se aceitam ficheiros {string.Join(", ", _o.Extensoes)}.");
                if (f.Length == 0) throw new ImportacaoException($"'{f.FileName}': o ficheiro está vazio.");
                if (f.Length > _o.MaxFileSizeMb * 1024L * 1024L) throw new ImportacaoException($"'{f.FileName}': excede o tamanho máximo de {_o.MaxFileSizeMb} MB.");

                await using var ms = new MemoryStream();
                await f.CopyToAsync(ms, ct);
                var bytes = ms.ToArray();
                var nome = Path.GetFileName(f.FileName);

                if (ext == ".xlsx")
                {
                    if (!(bytes.Length > 3 && bytes[0] == 'P' && bytes[1] == 'K')) throw new ImportacaoException($"'{nome}' não é um Excel (.xlsx) válido.");   // assinatura ZIP
                    res.Add(await staging.ImportarAsync(excel.Ler(new MemoryStream(bytes)), OrigemImportacao.Excel, nome, tipoLote, lote, ct));
                }
                else
                {
                    if (!(bytes.Length > 4 && bytes[0] == '%' && bytes[1] == 'P' && bytes[2] == 'D' && bytes[3] == 'F')) throw new ImportacaoException($"'{nome}' não é um PDF válido.");
                    var leitura = await ia.ExtrairPdfAsync(bytes, nome, ct);
                    res.Add(await staging.ImportarAsync(leitura, OrigemImportacao.Pdf, nome, tipoLote, lote, ct));
                    Arquivar(bytes);       // RGPD: o PDF só fica guardado se a retenção estiver ativa
                }
            }
            catch (ImportacaoException ex)
            {
                res.Add(new ResumoImportacao(f.FileName, 0, [new ErroLinha(null, null, ex.Message)], []));
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Erro inesperado ao importar o ficheiro {Ficheiro}", f.FileName);
                res.Add(new ResumoImportacao(f.FileName, 0, [new ErroLinha(null, null, "Erro inesperado ao processar o ficheiro. Foi registado em log.")], []));
            }
        }
        return res;
    }

    public async Task<ResumoImportacao> ProcessarTextoAsync(string? texto, string? tipoLote, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(texto)) throw new ImportacaoException("Cole primeiro o texto com os veículos.");
        if (texto.Split('\n').Length > _o.MaxLinhasTexto) throw new ImportacaoException($"O texto tem mais de {_o.MaxLinhasTexto} linhas. Divida-o em partes.");
        var leitura = await ia.ExtrairTextoAsync(texto, ct);
        return await staging.ImportarAsync(leitura, OrigemImportacao.Texto, "Texto colado", tipoLote, Guid.NewGuid().ToString("N"), ct);
    }

    // PdfRetentionDays = 0 → não se grava nada (o PDF foi processado em memória e é descartado)
    private void Arquivar(byte[] pdf)
    {
        if (_o.PdfRetentionDays <= 0) return;
        var pasta = Path.IsPathRooted(_o.PastaPdfs) ? _o.PastaPdfs : Path.Combine(env.ContentRootPath, _o.PastaPdfs);
        Directory.CreateDirectory(pasta);
        File.WriteAllBytes(Path.Combine(pasta, Guid.NewGuid().ToString("N") + ".pdf"), pdf);   // nome aleatório, sem dados do cliente
    }
}

/// <summary>Apaga, todos os dias, os PDFs arquivados há mais do que o período de retenção.</summary>
public class PdfRetentionService(IOptions<ImportacaoOptions> opts, IWebHostEnvironment env, ILogger<PdfRetentionService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var o = opts.Value;
                var pasta = Path.IsPathRooted(o.PastaPdfs) ? o.PastaPdfs : Path.Combine(env.ContentRootPath, o.PastaPdfs);
                if (o.PdfRetentionDays > 0 && Directory.Exists(pasta))
                    foreach (var f in Directory.GetFiles(pasta, "*.pdf").Where(f => File.GetCreationTimeUtc(f) < DateTime.UtcNow.AddDays(-o.PdfRetentionDays)))
                    { File.Delete(f); log.LogInformation("PDF arquivado apagado por fim de retenção: {Ficheiro}", Path.GetFileName(f)); }
            }
            catch (Exception ex) { log.LogError(ex, "Falha na limpeza de PDFs arquivados"); }
            await Task.Delay(TimeSpan.FromHours(24), ct);
        }
    }
}
