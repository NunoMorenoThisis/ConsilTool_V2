namespace ConsilTool.Application.Options;

/// <summary>API da Claude (secção "Ai"). A ApiKey vem SEMPRE de user-secrets/configuração segura.</summary>
public class AiOptions
{
    public const string Secao = "Ai";
    public string? ApiKey { get; set; }
    public string Endpoint { get; set; } = "https://api.anthropic.com/v1/messages";
    public string Model { get; set; } = "claude-sonnet-5-5";
    public int MaxTokens { get; set; } = 8000;
    public int TimeoutSeconds { get; set; } = 180;
    public int LinhasPorPedido { get; set; } = 60;                     // o texto grande é dividido em pedidos
}
