using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Importacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsilTool.Web.Controllers;

/// <summary>Menu Inteligência Artificial: chat de perguntas sobre os veículos. Só o Administrador (política da opção).</summary>
[Authorize(Policy = "Opcao.InteligenciaArtificial")]
public class IAController(IChatService chat, IAuditService audit, ILogger<IAController> log) : Controller
{
    private const int MaxPergunta = 1000;

    [HttpGet]
    public IActionResult Index() => View(chat.FerramentasDisponiveis);

    public record PedidoChat(List<MensagemChat> Mensagens);

    [HttpPost]
    public async Task<IActionResult> Perguntar([FromBody] PedidoChat p, CancellationToken ct)
    {
        var ultima = p.Mensagens?.LastOrDefault(m => m.Role == "user")?.Conteudo?.Trim();
        if (string.IsNullOrEmpty(ultima)) return Json(new { erro = "Escreva uma pergunta." });
        if (ultima.Length > MaxPergunta) return Json(new { erro = $"A pergunta tem mais de {MaxPergunta} caracteres." });
        try
        {
            var r = await chat.PerguntarAsync(p.Mensagens!, ct);
            // Auditoria: quem perguntou, o quê e que consultas a IA fez (a resposta não é guardada)
            await audit.RegistarAsync("ChatPergunta", detalhe: $"{(ultima.Length > 300 ? ultima[..300] : ultima)} [ferramentas: {string.Join(", ", r.Ferramentas)}]", ct: ct);
            return Json(new { resposta = r.Texto, ferramentas = r.Ferramentas });
        }
        catch (ImportacaoException ex) { return Json(new { erro = ex.Message }); }      // mensagem pensada para o operador
        catch (OperationCanceledException) { return new EmptyResult(); }
        catch (Exception ex)
        {
            log.LogError(ex, "Falha no chat de IA");
            return Json(new { erro = "Não foi possível responder neste momento. O erro ficou registado." });
        }
    }
}
