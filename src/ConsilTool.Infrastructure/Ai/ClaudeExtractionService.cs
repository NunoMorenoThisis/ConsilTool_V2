using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Options;
using ConsilTool.Domain.Rules;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ConsilTool.Infrastructure.Ai;

/// <summary>
/// Extração de veículos de texto colado e de PDFs de faturas com a API da Claude.
/// A IA devolve JSON estruturado (ferramenta registar_veiculos) que vai SEMPRE para staging, nunca para a faturação.
/// RGPD: o pedido manda extrair só campos do veículo e ignorar dados pessoais; o texto/PDF só é enviado para este fim.
/// </summary>
public class ClaudeExtractionService(HttpClient http, IOptions<AiOptions> opts, IEmpWebReader emp, ILogger<ClaudeExtractionService> log) : IExtractionService
{
    private readonly AiOptions _o = opts.Value;
    private const string Ferramenta = "registar_veiculos";

    private const string Regras = """
        És um assistente que extrai dados de VEÍCULOS de documentos de uma empresa automóvel portuguesa.
        Regras obrigatórias:
        - Responde SEMPRE chamando a ferramenta registar_veiculos (mesmo que não encontres veículos: lista vazia). Não escrevas texto.
        - Extrai APENAS estes campos por veículo: marca, modelo, vin, matricula, km.
        - IGNORA tudo o resto: nomes de clientes, moradas, NIF, contactos, números e datas de fatura, preços, totais. Nunca os devolvas.
        - Cada veículo é uma linha própria (um documento pode ter vários veículos).
        - NUNCA inventes. Se um campo não existir ou não tiveres certeza, devolve null e acrescenta o nome do campo a campos_incertos.
        - vin: 17 caracteres alfanuméricos (sem espaços). matricula: tal como aparece. km: inteiro, só se estiver no documento.
        - marca: se corresponder a uma da lista fornecida, devolve exatamente o texto da lista.
        - modelo: o modelo SEM a marca. Se algum modelo da lista fornecida corresponder à descrição, devolve exatamente o texto desse modelo;
          caso contrário devolve a descrição sem a marca. A versão/acabamento não é usada.
        - linha: o número da linha do texto de onde vem o veículo (formato "L12:"), quando existir; null nos PDFs.
        """;

    private static readonly JsonObject EsquemaVeiculos = JsonNode.Parse("""
        {
          "type": "object",
          "properties": { "veiculos": { "type": "array", "items": { "type": "object", "properties": {
              "linha": { "type": ["integer", "null"] },
              "marca": { "type": ["string", "null"] },
              "modelo": { "type": ["string", "null"] },
              "vin": { "type": ["string", "null"] },
              "matricula": { "type": ["string", "null"] },
              "km": { "type": ["integer", "null"] },
              "campos_incertos": { "type": "array", "items": { "type": "string", "enum": ["marca", "modelo", "vin", "matricula", "km"] } }
          }, "required": ["marca", "modelo", "vin", "matricula", "campos_incertos"] } } },
          "required": ["veiculos"]
        }
        """)!.AsObject();

    public async Task<ResultadoLeitura> ExtrairTextoAsync(string texto, CancellationToken ct = default)
    {
        var linhas = texto.Replace("\r\n", "\n").Split('\n').Select((t, i) => (N: i + 1, T: t.Trim())).Where(x => x.T.Length > 0).ToList();
        if (linhas.Count == 0) throw new ImportacaoException("O texto está vazio.");
        var marcas = await emp.ListarMarcasAsync(ct);
        var todas = new List<LinhaImportada>(); var avisos = new List<string>();

        // Textos grandes vão em vários pedidos, mantendo o número da linha original
        foreach (var bloco in linhas.Chunk(Math.Max(10, _o.LinhasPorPedido)))
        {
            var textoBloco = string.Join('\n', bloco.Select(x => $"L{x.N}: {x.T}"));
            var contexto = await ContextoMarcasAsync(marcas, textoBloco, ct);
            var r = await ChamarAsync(new JsonArray
            {
                new JsonObject { ["type"] = "text", ["text"] = $"{contexto}\n\nTexto a interpretar (uma viatura por linha começada por \"- \"; as outras linhas são cabeçalhos de clientes e ignoram-se):\n{textoBloco}" },
            }, ct);
            todas.AddRange(r);
        }
        if (todas.Count == 0) avisos.Add("A IA não encontrou veículos no texto.");
        return new ResultadoLeitura(todas, avisos);
    }

    public async Task<ResultadoLeitura> ExtrairPdfAsync(byte[] pdf, string nomeFicheiro, CancellationToken ct = default)
    {
        var marcas = await emp.ListarMarcasAsync(ct);
        var linhas = await ChamarAsync(new JsonArray
        {
            new JsonObject { ["type"] = "document", ["source"] = new JsonObject { ["type"] = "base64", ["media_type"] = "application/pdf", ["data"] = Convert.ToBase64String(pdf) } },
            new JsonObject { ["type"] = "text", ["text"] = $"{ListaMarcas(marcas)}\n\nExtrai todos os veículos deste PDF (fatura). Um registo por veículo." },
        }, ct);
        var avisos = linhas.Count == 0 ? new[] { $"Não encontrei veículos em '{nomeFicheiro}'." } : Array.Empty<string>();
        return new ResultadoLeitura(linhas, avisos);
    }

    // Lista de marcas e, para as marcas que aparecem no texto, os seus modelos (ajuda a separar marca de modelo)
    private async Task<string> ContextoMarcasAsync(IReadOnlyList<ItemCodigo> marcas, string texto, CancellationToken ct)
    {
        var nt = " " + TextoNormalizado.Normalizar(texto) + " ";
        var presentes = marcas.Where(m => nt.Contains(" " + TextoNormalizado.Normalizar(m.Descricao) + " ")).Take(8).ToList();
        var sb = new StringBuilder(ListaMarcas(marcas));
        foreach (var m in presentes)
        {
            var modelos = (await emp.ListarModelosAsync(m.Codigo, ct)).Take(400).Select(x => x.Descricao);
            sb.Append($"\n\nModelos da marca {m.Descricao}:\n").Append(string.Join('\n', modelos));
        }
        return sb.ToString();
    }

    private static string ListaMarcas(IReadOnlyList<ItemCodigo> marcas) => "Marcas conhecidas:\n" + string.Join(", ", marcas.Select(m => m.Descricao));

    private async Task<IReadOnlyList<LinhaImportada>> ChamarAsync(JsonArray conteudo, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_o.ApiKey)) throw new ImportacaoException("A chave da API de IA não está configurada (Ai:ApiKey nos user-secrets).");
        var corpo = new JsonObject
        {
            ["model"] = _o.Model, ["max_tokens"] = _o.MaxTokens, ["system"] = Regras,
            ["tools"] = new JsonArray { new JsonObject { ["name"] = Ferramenta, ["description"] = "Regista os veículos extraídos.", ["input_schema"] = EsquemaVeiculos.DeepClone() } },
            ["tool_choice"] = new JsonObject { ["type"] = "auto" },       // alguns modelos não aceitam forçar a ferramenta (erro 400): a instrução das regras obriga a usá-la
            ["messages"] = new JsonArray { new JsonObject { ["role"] = "user", ["content"] = conteudo } },
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, _o.Endpoint) { Content = JsonContent.Create(corpo) };
        req.Headers.Add("x-api-key", _o.ApiKey);            // a chave nunca é registada em log
        req.Headers.Add("anthropic-version", "2023-06-01");

        HttpResponseMessage resp;
        try { resp = await http.SendAsync(req, ct); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            log.LogError(ex, "Falha de ligação à API de IA");
            throw new ImportacaoException("Não foi possível contactar o serviço de IA. Tente de novo mais tarde.");
        }
        using (resp)
        {
            if (!resp.IsSuccessStatusCode)
            {
                var detalhe = await resp.Content.ReadAsStringAsync(ct);
                log.LogError("API de IA respondeu {Status}: {Corpo}", (int)resp.StatusCode, detalhe.Length > 500 ? detalhe[..500] : detalhe);
                throw new ImportacaoException(resp.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "A chave da API de IA é inválida.",
                    HttpStatusCode.TooManyRequests => "Limite de pedidos à IA atingido. Tente dentro de momentos.",
                    _ => $"O serviço de IA devolveu um erro ({(int)resp.StatusCode}).",
                });
            }
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var root = doc.RootElement;
            if (root.TryGetProperty("stop_reason", out var sr) && sr.GetString() == "max_tokens")
                throw new ImportacaoException("A resposta da IA foi cortada por ser demasiado grande. Divida o texto ou o PDF em partes menores.");
            foreach (var bloco in root.GetProperty("content").EnumerateArray())
                if (bloco.GetProperty("type").GetString() == "tool_use") return ClaudeResponseMapper.Mapear(bloco.GetProperty("input"));
            throw new ImportacaoException("A IA não devolveu dados estruturados.");
        }
    }
}
