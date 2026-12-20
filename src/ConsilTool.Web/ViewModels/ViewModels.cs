using System.ComponentModel.DataAnnotations;
using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;

namespace ConsilTool.Web.ViewModels;

public class LoginVm
{
    [Required(ErrorMessage = "Indique o utilizador.")] public string Utilizador { get; set; } = "";
    [Required(ErrorMessage = "Indique a palavra-passe."), DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class MudarPasswordVm
{
    [Required(ErrorMessage = "Indique a palavra-passe atual."), DataType(DataType.Password), Display(Name = "Palavra-passe atual")] public string Atual { get; set; } = "";
    [Required(ErrorMessage = "Indique a nova palavra-passe."), DataType(DataType.Password), Display(Name = "Nova palavra-passe")] public string Nova { get; set; } = "";
    [Compare(nameof(Nova), ErrorMessage = "A confirmação não coincide."), DataType(DataType.Password), Display(Name = "Confirmar")] public string Confirmar { get; set; } = "";
}

public class PainelVm
{
    public int PorImportar { get; set; }      // por validar, validados e com erro (ainda não enviados nem rejeitados)
    public int Importados { get; set; }
    public int Rejeitados { get; set; }
    public bool VerVeiculos { get; set; }
    public bool VerFerramentas { get; set; }
    public bool VerIA { get; set; }
    public int Utilizadores { get; set; }
    public List<ImportacaoErro> UltimosErros { get; set; } = [];
}

public class VeiculoListaVm
{
    public PaginaResultado<Veiculo> Pagina { get; set; } = null!;
    public string? Texto { get; set; }
    public EstadoVeiculo? Estado { get; set; }
    public OrigemImportacao? Origem { get; set; }
    public bool? Importado { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string? Ordem { get; set; }                     // coluna de ordenação (lista fechada no repositório)
    public bool Desc { get; set; } = true;
    public List<string> Marcas { get; set; } = [];        // opções dos filtros
    public List<string> Modelos { get; set; } = [];
}

public class VeiculoFormVm
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "O VIN é obrigatório."), RegularExpression("^[A-Za-z0-9]{17}$", ErrorMessage = "O VIN deve ter exatamente 17 caracteres alfanuméricos, sem espaços nem símbolos.")]
    [Display(Name = "VIN (chassis)")] public string? Vin { get; set; }
    [Required(ErrorMessage = "A marca é obrigatória.")] [Display(Name = "Marca")] public string? CodMarca { get; set; }
    [Required(ErrorMessage = "O modelo é obrigatório.")] [Display(Name = "Modelo")] public string? CodModelo { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Quilómetros inválidos.")] [Display(Name = "Km")] public int Km { get; set; }
    [Required(ErrorMessage = "Escolha o tipo de importação.")] [Display(Name = "Tipo de importação")] public string? TipoImport { get; set; }
    [Required(ErrorMessage = "A matrícula é obrigatória.")] [Display(Name = "Matrícula")] public string? Matricula { get; set; }
    [Display(Name = "Observações")] public string? Observacoes { get; set; }

    public IReadOnlyList<ItemCodigo> Marcas { get; set; } = [];
    public IReadOnlyList<ItemCodigo> Modelos { get; set; } = [];
    public string[] Tipos { get; set; } = [];
    public int ObservacoesMax { get; set; }
    public string? MatriculaAnterior { get; set; }
}

public class UtilizadorVm
{
    public string? Id { get; set; }
    [Required(ErrorMessage = "Indique o utilizador.")] [Display(Name = "Utilizador")] public string UserName { get; set; } = "";
    [Required(ErrorMessage = "Indique o nome.")] [Display(Name = "Nome")] public string Nome { get; set; } = "";
    [Required(ErrorMessage = "Escolha o perfil.")] [Display(Name = "Perfil")] public string Perfil { get; set; } = "";
    [Display(Name = "Palavra-passe inicial"), DataType(DataType.Password)] public string? Password { get; set; }
    public bool Ativo { get; set; } = true;
}

public class UtilizadorLinha { public string Id = ""; public string UserName = ""; public string Nome = ""; public string Perfil = ""; public bool Ativo; public bool Bloqueado; }

public class ImportarVm
{
    public string[] Tipos { get; set; } = [];
    public int MaxFiles { get; set; }
    public int MaxFileSizeMb { get; set; }
    public string[] Extensoes { get; set; } = [];
    public string? Texto { get; set; }
    public string? Erro { get; set; }
}

public class ImportacaoResultadoVm
{
    public List<ConsilTool.Application.Importacao.ResumoImportacao> Resumos { get; set; } = [];
    public int TotalInseridas => Resumos.Sum(r => r.Inseridas);
}

public class ValidacaoVm
{
    public PaginaResultado<Veiculo> Pagina { get; set; } = null!;
    public EscopoValidacao Escopo { get; set; }
    public string? Texto { get; set; }
    public string? Lote { get; set; }
    public bool? ComErro { get; set; }
    public int PorImportar { get; set; }
    public int Importados { get; set; }
    public int Rejeitados { get; set; }
    public int SelecionadosValidos { get; set; }      // o botão Importar fica inativo se for 0
    public string[] Tipos { get; set; } = [];
}

public class ResultadoImportacaoVm
{
    public Guid ExecucaoId { get; set; }
    public int Importados { get; set; }
    public List<ImportacaoErro> Erros { get; set; } = [];
}

public class EquivalenciasVm
{
    public PaginaResultado<EquivalenciaModelo> Pagina { get; set; } = null!;
    public string? Texto { get; set; }
}

public class EquivalenciaEditarVm
{
    public int Id { get; set; }
    public string CodMarca { get; set; } = "";
    public string TextoOrigem { get; set; } = "";
    public string? CodModelo { get; set; }
    public IReadOnlyList<ItemCodigo> Modelos { get; set; } = [];
}

/// <summary>Alteração da palavra-passe de outro utilizador pelo administrador.</summary>
public class ReporPasswordVm
{
    public string Id { get; set; } = "";
    public string UserName { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Indique a nova palavra-passe.")]
    public string? NovaPassword { get; set; }
    [System.ComponentModel.DataAnnotations.Compare(nameof(NovaPassword), ErrorMessage = "As palavras-passe não coincidem.")]
    public string? Confirmar { get; set; }
    public bool ObrigarMudar { get; set; } = true;               // por omissão o utilizador muda-a no próximo login
}

/// <summary>Dados da barra de paginação partilhada: página, tamanho (10/20/50) e os filtros a manter nos links.</summary>
public record PaginacaoVm(int Pagina, int TotalPaginas, int Total, int Tamanho, Dictionary<string, string?> Rota)
{
    public static int[] Tamanhos => TamanhoPagina.Permitidos;
    public static int Normalizar(int? t) => TamanhoPagina.Normalizar(t);
}
