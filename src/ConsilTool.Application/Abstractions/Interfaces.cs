using ConsilTool.Domain.Entities;
using ConsilTool.Domain.Enums;

namespace ConsilTool.Application.Abstractions;

public record ItemCodigo(string Codigo, string Descricao);

/// <summary>Leitura (só leitura!) da Emp_WEB.</summary>
public interface IEmpWebReader
{
    Task<IReadOnlyList<ItemCodigo>> ListarMarcasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemCodigo>> ListarModelosAsync(string codMarca, CancellationToken ct = default);
    /// <summary>Tipos de processo (Tbl_Aut_TiposProcessos) com o estado inicial e o IVA de 2.ª mão.</summary>
    Task<IReadOnlyList<TipoProcesso>> ListarTiposProcessoAsync(CancellationToken ct = default);
    /// <summary>Dos VINs dados, devolve os que já existem em Tbl_Aut_Viaturas com as chaves (strChave) das viaturas (comparação ignora espaços e maiúsculas).</summary>
    Task<Dictionary<string, List<string>>> ChavesPorVinAsync(IEnumerable<string> vins, CancellationToken ct = default);
    /// <summary>Das chaves (matrículas) dadas, devolve as que já existem em Tbl_Aut_Viaturas.strChave.</summary>
    Task<HashSet<string>> ChavesExistentesAsync(IEnumerable<string> chaves, CancellationToken ct = default);
}

public record TipoProcesso(string Abreviatura, int? CodEstadoInicial, bool Iva2Mao);

/// <summary>Utilizador autenticado no pedido atual.</summary>
public interface ICurrentUser { string Nome { get; } }

public interface IAuditService
{
    Task RegistarAsync(string accao, int? veiculoId = null, string? detalhe = null, string? utilizador = null, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEntry>> HistoricoAsync(int veiculoId, CancellationToken ct = default);
    /// <summary>Várias entradas de uma vez (um só SaveChanges).</summary>
    Task RegistarVariosAsync(IEnumerable<AuditEntry> entradas, CancellationToken ct = default);
}

// Marca/Modelo filtram pela descrição; Ordem (coluna) e Desc só afetam a listagem. Parâmetros novos são opcionais.
public record VeiculoFiltro(string? Texto, EstadoVeiculo? Estado, OrigemImportacao? Origem, bool? Importado,
    string? Marca = null, string? Modelo = null, string? Ordem = null, bool Desc = true);
public record PaginaResultado<T>(IReadOnlyList<T> Itens, int Total, int Pagina, int TamanhoPagina)
{
    public int TotalPaginas => (int)Math.Ceiling(Total / (double)TamanhoPagina);
}

public interface IVeiculoRepository
{
    Task<PaginaResultado<Veiculo>> ListarAsync(VeiculoFiltro f, int pagina, int tamanho, CancellationToken ct = default);
    /// <summary>Marcas e modelos (descrição) existentes nos veículos, para os filtros; os modelos limitam-se à marca, se indicada.</summary>
    Task<(List<string> Marcas, List<string> Modelos)> OpcoesFiltroAsync(string? marca, CancellationToken ct = default);
    Task<Veiculo?> ObterAsync(int id, CancellationToken ct = default);
    Task<Veiculo?> ObterPorVinAsync(string vin, CancellationToken ct = default);
    Task<Veiculo?> ObterPorMatriculaAsync(string matricula, CancellationToken ct = default);
    Task<IReadOnlyList<Veiculo>> PesquisarMatriculaAsync(string texto, int max, CancellationToken ct = default);
    Task AdicionarAsync(Veiculo v, CancellationToken ct = default);
    Task GuardarAsync(CancellationToken ct = default);
    Task ApagarAsync(Veiculo v, CancellationToken ct = default);
    Task<Dictionary<EstadoVeiculo, int>> ContarPorEstadoAsync(CancellationToken ct = default);

    // --- staging / validação / importação ---
    Task AdicionarVariosAsync(IEnumerable<Veiculo> vs, CancellationToken ct = default);
    Task<List<Veiculo>> ObterVariosAsync(IEnumerable<int> ids, CancellationToken ct = default);          // com tracking
    Task<List<Veiculo>> ListarPorImportarAsync(CancellationToken ct = default);                         // PorValidar/Validado/ComErro, com tracking
    Task<List<Veiculo>> ListarSelecionadosValidosAsync(CancellationToken ct = default);                 // Validado + Selecionado, com tracking
    Task<PaginaResultado<Veiculo>> ListarValidacaoAsync(ValidacaoFiltro f, int pagina, int tamanho, CancellationToken ct = default);
    Task<List<Veiculo>> ListarPorMatriculasAsync(IEnumerable<string> matriculas, CancellationToken ct = default);
    Task<List<Veiculo>> ListarPorLoteAsync(string? lote, CancellationToken ct = default);               // por importar do mesmo lote, com tracking
    IAsyncEnumerable<Veiculo> StreamAsync(VeiculoFiltro f);                                              // exportação em fluxo contínuo
    IAsyncEnumerable<Veiculo> StreamValidacaoAsync(ValidacaoFiltro f);
}

/// <summary>Âmbito do ecrã de validação: cada contador funciona como filtro.</summary>
public enum EscopoValidacao { PorImportar, Importados, Rejeitados, Todos }
public record ValidacaoFiltro(EscopoValidacao Escopo, string? Texto, string? Lote, bool? ComErro = null);

public interface IEquivalenciaRepository
{
    Task<List<EquivalenciaModelo>> ListarTodasAsync(CancellationToken ct = default);
    Task<PaginaResultado<EquivalenciaModelo>> ListarAsync(string? texto, int pagina, int tamanho, CancellationToken ct = default);
    Task<EquivalenciaModelo?> ObterAsync(int id, CancellationToken ct = default);
    Task<EquivalenciaModelo?> ProcurarAsync(string codMarca, string textoNormalizado, CancellationToken ct = default);
    Task AdicionarAsync(EquivalenciaModelo e, CancellationToken ct = default);
    Task ApagarAsync(EquivalenciaModelo e, CancellationToken ct = default);
    Task GuardarAsync(CancellationToken ct = default);
}

public interface IImportacaoErroRepository
{
    Task AdicionarVariosAsync(IEnumerable<ImportacaoErro> erros, CancellationToken ct = default);
    Task<List<ImportacaoErro>> UltimosAsync(int n, CancellationToken ct = default);
    Task<List<ImportacaoErro>> DaExecucaoAsync(Guid execucaoId, CancellationToken ct = default);
    Task<PaginaResultado<ImportacaoErro>> ListarAsync(int pagina, int tamanho, CancellationToken ct = default);
}

/// <summary>Uma linha lida de um ficheiro, texto ou PDF, ainda sem validar.</summary>
public record LinhaImportada(string? Vin, string? Marca, string? Modelo, int? Km, string? Matricula, string? TipoImport,
    int? LinhaOrigem, string? Observacoes = null, IReadOnlyCollection<string>? Incertos = null);

public record ResultadoLeitura(IReadOnlyList<LinhaImportada> Linhas, IReadOnlyList<string> Avisos);

/// <summary>Erro de leitura com mensagem clara para o operador (coluna em falta, ficheiro inválido, IA indisponível…).</summary>
public class ImportacaoException(string mensagem) : Exception(mensagem);

public interface IExcelReader { ResultadoLeitura Ler(Stream xlsx); }

/// <summary>Extração de veículos por IA (texto colado e PDFs de faturas).</summary>
public interface IExtractionService
{
    Task<ResultadoLeitura> ExtrairTextoAsync(string texto, CancellationToken ct = default);
    Task<ResultadoLeitura> ExtrairPdfAsync(byte[] pdf, string nomeFicheiro, CancellationToken ct = default);
}

public record VeiculoParaEnvio(string Matricula, string? MatriculaAnterior, string Vin, string CodMarca, string CodModelo, int Km, string TipoImport, string? ChaveExistente = null);
public record ResultadoEnvio(bool Ok, string? Erro = null, string? NumeroProcesso = null, DateTime? DataInsercao = null);

/// <summary>Envio de UMA viatura para a faturação (uma transação). Isolado para trocar o destino/mapeamento por configuração.</summary>
public interface IBillingSender
{
    Task<ResultadoEnvio> EnviarAsync(VeiculoParaEnvio v, string utilizador, DateTime agora, CancellationToken ct = default);
}

/// <summary>Escrita de .xlsx em fluxo contínuo (sem carregar tudo em memória).</summary>
public interface IExcelWriter
{
    Task EscreverAsync(Stream destino, string folha, IReadOnlyList<string> cabecalhos, IAsyncEnumerable<object?[]> linhas, CancellationToken ct = default);
}

/// <summary>Mensagem de uma conversa do chat (role = "user" ou "assistant").</summary>
public record MensagemChat(string Role, string Conteudo);
public record RespostaChat(string Texto, IReadOnlyList<string> Ferramentas);

/// <summary>Chat de IA que responde a perguntas sobre os veículos. Só lê, através de ferramentas fixas; nunca executa SQL livre.</summary>
public interface IChatService
{
    /// <summary>Ferramentas de consulta disponíveis (as que têm a ligação só de leitura configurada).</summary>
    IReadOnlyList<string> FerramentasDisponiveis { get; }
    Task<RespostaChat> PerguntarAsync(IReadOnlyList<MensagemChat> conversa, CancellationToken ct = default);
}
