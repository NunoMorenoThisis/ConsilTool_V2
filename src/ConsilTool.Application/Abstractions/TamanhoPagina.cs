namespace ConsilTool.Application.Abstractions;

/// <summary>Tamanhos de página permitidos nas listagens.</summary>
public static class TamanhoPagina
{
    public static readonly int[] Permitidos = [10, 20, 50];
    public const int Omissao = 20;
    /// <summary>Só aceita 10, 20 ou 50; qualquer outro valor usa 20.</summary>
    public static int Normalizar(int? t) => t is 10 or 20 or 50 ? t.Value : Omissao;
}
