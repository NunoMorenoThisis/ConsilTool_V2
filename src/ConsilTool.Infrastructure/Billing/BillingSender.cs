using ConsilTool.Application.Abstractions;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Data;

namespace ConsilTool.Infrastructure.Billing;

/// <summary>
/// Envia UMA viatura para a Emp_WEB numa única transação: lê e incrementa o numerador (linha bloqueada),
/// insere em Tbl_Aut_Viaturas e em Mov_Std_Processos. Só escreve nas 3 tabelas permitidas.
/// Tudo o que é destino/mapeamento vem de BillingOptions (configuração).
/// </summary>
public class BillingSender(IConfiguration cfg, IOptions<BillingOptions> opts, ILogger<BillingSender> log) : IBillingSender
{
    private readonly BillingOptions _o = opts.Value;

    private SqlConnection Abrir()
    {
        // Ideal: um utilizador SQL só com INSERT/UPDATE nestas 3 tabelas (EmpWebWrite). Em desenvolvimento usa a mesma ligação.
        var cs = cfg.GetConnectionString("EmpWebWrite") ?? cfg.GetConnectionString("EmpWebRead")
            ?? throw new InvalidOperationException("Falta a connection string 'EmpWebWrite' (user-secrets).");
        return new SqlConnection(cs);
    }

    public async Task<ResultadoEnvio> EnviarAsync(VeiculoParaEnvio v, string utilizador, DateTime agora, CancellationToken ct = default)
    {
        var s = _o.Schema; var tVia = BillingSql.Id(_o.TabelaViaturas); var tNum = BillingSql.Id(_o.TabelaNumeradores);
        var tTipos = BillingSql.Id(_o.TabelaTiposProcessos); var sch = BillingSql.Id(s);
        var exercicio = agora.Year.ToString();
        await using var conn = Abrir();
        await conn.OpenAsync(ct);
        var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            // Tipo de processo: estado inicial e IVA de 2.ª mão
            var tipo = await conn.QuerySingleOrDefaultAsync<(int? Estado, bool Iva)?>(new CommandDefinition(
                $"SELECT intCodEstadoInicial, bitIva2Mao FROM {sch}.{tTipos} WHERE strAbreviatura = @t", new { t = v.TipoImport }, tx, cancellationToken: ct));
            if (tipo is null) return await Falhar(tx, $"O tipo de processo '{v.TipoImport}' não existe.");

            // A aplicação verifica sempre a duplicação antes de inserir (o índice do chassis não é único)
            var vin = ConsilTool.Domain.Rules.Vin.ChaveComparacao(v.Vin);
            var existentes = (await conn.QueryAsync<string>(new CommandDefinition(
                $"SELECT strChave FROM {sch}.{tVia} WHERE UPPER(REPLACE(strNumChassis, ' ', '')) = @vin", new { vin }, tx, cancellationToken: ct))).Distinct().ToList();
            var soProcesso = v.ChaveExistente is not null;             // viatura já existente: só se abre um processo novo
            if (soProcesso)
            {
                // A viatura confirmada tem de continuar a ser a única com este VIN (pode ter mudado desde a validação)
                if (existentes.Count != 1 || !string.Equals(existentes[0], v.ChaveExistente, StringComparison.OrdinalIgnoreCase))
                    return await Falhar(tx, "A viatura existente na faturação mudou desde a validação. Volte a validar o veículo.");
            }
            else
            {
                if (existentes.Count > 0) return await Falhar(tx, "Já existe na base de dados de faturação (VIN).");
                if (await conn.ExecuteScalarAsync<int>(new CommandDefinition(
                    $"SELECT COUNT(1) FROM {sch}.{tVia} WHERE strChave = @m", new { m = v.Matricula }, tx, cancellationToken: ct)) > 0)
                    return await Falhar(tx, $"A matrícula '{v.Matricula}' já existe na faturação.");
            }

            // Numerador: linha bloqueada até ao fim da transação (sem números repetidos nem falhas). Nunca se cria a linha.
            var chaveNum = new { ex = exercicio, tp = _o.TipoNumerador, sec = _o.Seccao, tipo = v.TipoImport };
            var ultimo = await conn.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(
                $@"SELECT intNum_Mes00 FROM {sch}.{tNum} WITH (UPDLOCK, HOLDLOCK)
                   WHERE strCodExercicio = @ex AND intTpNumerador = @tp AND strCodSeccao = @sec AND strAbrevTpDoc = @tipo", chaveNum, tx, cancellationToken: ct));
            if (ultimo is null) return await Falhar(tx, $"Não existe o numerador de {exercicio} para o tipo '{v.TipoImport}'. A viatura não foi importada.");
            var numero = ultimo.Value + 1;
            if (await conn.ExecuteAsync(new CommandDefinition(
                $@"UPDATE {sch}.{tNum} SET intNum_Mes00 = @novo
                   WHERE strCodExercicio = @ex AND intTpNumerador = @tp AND strCodSeccao = @sec AND strAbrevTpDoc = @tipo",
                new { novo = numero, chaveNum.ex, chaveNum.tp, chaveNum.sec, chaveNum.tipo }, tx, cancellationToken: ct)) != 1)
                return await Falhar(tx, "Não foi possível atualizar o numerador.");

            // strNumero: 2 últimos dígitos do ano + número com zeros à esquerda (ex.: 260753)
            var strNumero = exercicio[^_o.DigitosAno..] + numero.ToString().PadLeft(_o.DigitosNumero, '0');
            var fontes = new Dictionary<string, object?>
            {
                ["Matricula"] = v.Matricula, ["MatriculaAnterior"] = v.MatriculaAnterior, ["Vin"] = v.Vin, ["CodMarca"] = v.CodMarca, ["CodModelo"] = v.CodModelo,
                ["Km"] = v.Km.ToString(), ["TipoImport"] = v.TipoImport, ["Utilizador"] = utilizador, ["Agora"] = agora, ["Exercicio"] = exercicio,
                ["Seccao"] = _o.Seccao, ["AplicacaoOrigem"] = _o.AplicacaoOrigem, ["IntNumero"] = numero, ["StrNumero"] = strNumero, ["Chave"] = v.ChaveExistente ?? v.Matricula,   // o processo liga-se à viatura existente quando for o caso
               
                ["CodEstadoInicial"] = tipo.Value.Estado, ["Iva2Mao"] = tipo.Value.Iva,
            };
            if (!soProcesso)    // viatura existente: NUNCA se insere em Tbl_Aut_Viaturas
            {
                var (sqlV, pV) = BillingSql.MontarInsert(s, _o.TabelaViaturas, _o.CamposViatura, fontes);
                await conn.ExecuteAsync(new CommandDefinition(sqlV, pV, tx, cancellationToken: ct));   // trigger A_Viaturas_Validacoes
            }
            var (sqlP, pP) = BillingSql.MontarInsert(s, _o.TabelaProcessos, _o.CamposProcesso, fontes);
            await conn.ExecuteAsync(new CommandDefinition(sqlP, pP, tx, cancellationToken: ct));   // trigger A_ProcSTD_Validacoes

            await tx.CommitAsync(ct);
            return new ResultadoEnvio(true, null, strNumero, agora);
        }
        catch (SqlException ex)
        {
            log.LogWarning(ex, "Erro SQL ao enviar a viatura {Vin} para a faturação (n.º {Numero})", v.Vin, ex.Number);
            await RollbackSeguroAsync(tx);
            return new ResultadoEnvio(false, ErrosFaturacao.Traduzir(ex));
        }
        catch
        {
            await RollbackSeguroAsync(tx);
            throw;
        }
    }

    private static async Task<ResultadoEnvio> Falhar(SqlTransaction tx, string msg)
    {
        await RollbackSeguroAsync(tx);
        return new ResultadoEnvio(false, msg);
    }

    // Um trigger pode já ter desfeito a transação: não se tenta um segundo rollback que daria erro
    private static async Task RollbackSeguroAsync(SqlTransaction tx)
    {
        try { if (tx.Connection is not null) await tx.RollbackAsync(); }
        catch (InvalidOperationException) { /* transação já terminada pelo trigger */ }
        catch (SqlException) { /* idem */ }
    }
}
