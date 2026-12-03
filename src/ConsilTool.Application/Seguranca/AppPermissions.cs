namespace ConsilTool.Application.Seguranca;

/// <summary>Opções de menu/funcionalidades sujeitas a perfil.</summary>
public enum Opcao { Veiculos, Importar, Equivalencias, Ferramentas, InteligenciaArtificial }

/// <summary>Perfis: cada utilizador tem exatamente um.</summary>
public static class Perfis
{
    public const string Administrador = "Administrador";
    public const string GestorVeiculos = "Gestor de Veículos";
    public static readonly string[] Todos = { Administrador, GestorVeiculos };
}

/// <summary>
/// ÚNICO sítio onde se definem os perfis e as suas opções. Para acrescentar um perfil, basta uma linha aqui.
/// O Painel, a pesquisa global, o histórico e a exportação seguem o perfil (não têm direito próprio).
/// </summary>
public static class AppPermissions
{
    private static readonly Dictionary<string, Opcao[]> PorPerfil = new()
    {
        [Perfis.Administrador] = Enum.GetValues<Opcao>(),
        [Perfis.GestorVeiculos] = new[] { Opcao.Veiculos, Opcao.Importar, Opcao.Equivalencias },
    };

    public static bool Tem(string perfil, Opcao opcao) =>
        PorPerfil.TryGetValue(perfil, out var o) && o.Contains(opcao);

    public static bool Tem(IEnumerable<string> perfis, Opcao opcao) => perfis.Any(p => Tem(p, opcao));

    /// <summary>Nome da política de autorização associada a uma opção.</summary>
    public static string Politica(Opcao opcao) => "Opcao." + opcao;
}
