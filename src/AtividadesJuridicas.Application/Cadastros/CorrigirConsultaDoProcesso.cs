using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Application.Cadastros;

/// <summary>
/// Corrige uma consulta processual, guardando a versão substituída. <paramref name="NumeroDaVersaoVista"/> é a versão
/// com que a tela abriu o formulário. Devolve se houve mudança.
/// </summary>
public sealed record CorrigirConsultaDoProcesso(
    Guid ConsultaId, int NumeroDaVersaoVista, DateTime ConsultadaEm, DateOnly? UltimaMovimentacaoEm, string Texto)
    : IRequisicao<Resultado<bool>>;

public sealed class CorrigirConsultaDoProcessoManipulador(
    IContextoDeAcesso contexto,
    IProcessoConsultaRepositorio consultas,
    ICalendarioDoEscritorio calendario,
    IRelogio relogio,
    IUnidadeDeTrabalho unidade,
    IAuditoria auditoria) : IManipulador<CorrigirConsultaDoProcesso, Resultado<bool>>
{
    /// <summary>Duas correções da mesma versão copiam o mesmo número: o índice único recusa a segunda.</summary>
    public const string IndiceDasVersoes = "ix_processos_consultas_versoes_consulta_id_numero";

    public async Task<Resultado<bool>> ManipularAsync(CorrigirConsultaDoProcesso requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado<bool>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        var consulta = await consultas.ObterPorIdAsync(requisicao.ConsultaId, ct);
        if (consulta is null)
            return Resultado<bool>.Falha(TipoErro.NaoEncontrado, ConsultasDoProcessoOpcoes.NaoEncontrada);

        // A Produção lê a consulta legitimamente: a resposta não finge que ela não existe, mas a tentativa fica registrada.
        if (!ator.EhDiretoria && consulta.AutorId != ator.Id)
        {
            await auditoria.RegistrarAsync(
                EventosDeSeguranca.AcessoNegado, "ProcessoConsulta", consulta.Id,
                new { requisicao = nameof(CorrigirConsultaDoProcesso), resposta = "validacao" }, ct: CancellationToken.None);
            return Resultado<bool>.Falha(TipoErro.Validacao, ConsultasDoProcessoOpcoes.SoAutorOuDiretoria);
        }

        if (requisicao.NumeroDaVersaoVista != consulta.NumeroDaVersao)
            return Resultado<bool>.Falha(TipoErro.Conflito, ConsultasDoProcessoOpcoes.Alterada);

        if (requisicao.ConsultadaEm.Kind != DateTimeKind.Utc)
            return Resultado<bool>.Falha(TipoErro.Validacao, ConsultasDoProcessoOpcoes.ForaDeUtc);

        try
        {
            var mudou = consulta.Corrigir(
                ator.Id, requisicao.ConsultadaEm, requisicao.UltimaMovimentacaoEm,
                DateOnly.FromDateTime(calendario.ParaLocal(requisicao.ConsultadaEm)), requisicao.Texto, relogio.AgoraUtc);
            if (mudou) await unidade.SalvarAsync(ct);
            return Resultado<bool>.Ok(mudou);
        }
        catch (ExcecaoDeDominio ex)
        {
            return Resultado<bool>.Falha(TipoErro.Validacao, ex.Message);
        }
        catch (ExcecaoDeConcorrencia)
        {
            return Resultado<bool>.Falha(TipoErro.Conflito, ConsultasDoProcessoOpcoes.Alterada);
        }
        catch (ExcecaoDeConflito ex) when (ex.Restricao == IndiceDasVersoes)
        {
            return Resultado<bool>.Falha(TipoErro.Conflito, ConsultasDoProcessoOpcoes.Alterada);
        }
    }
}
