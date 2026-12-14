using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Application.Cadastros;

/// <summary>Registra uma consulta processual. <paramref name="ConsultadaEm"/> chega em UTC.</summary>
public sealed record RegistrarConsultaDoProcesso(
    Guid ProcessoId, DateTime ConsultadaEm, DateOnly? UltimaMovimentacaoEm, string Texto) : IRequisicao<Resultado<Guid>>;

public sealed class RegistrarConsultaDoProcessoManipulador(
    IContextoDeAcesso contexto,
    IProcessoRepositorio processos,
    IProcessoConsultaRepositorio consultas,
    ICalendarioDoEscritorio calendario,
    IRelogio relogio,
    IUnidadeDeTrabalho unidade) : IManipulador<RegistrarConsultaDoProcesso, Resultado<Guid>>
{
    public async Task<Resultado<Guid>> ManipularAsync(RegistrarConsultaDoProcesso requisicao, CancellationToken ct)
    {
        // Toda a equipe registra; o usuário de cliente nunca chega aqui pelo despachante, e é recusado também aqui.
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado<Guid>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        if (await processos.ObterPorIdAsync(requisicao.ProcessoId, ct) is null)
            return Resultado<Guid>.Falha(TipoErro.NaoEncontrado, "Processo não encontrado.");

        if (requisicao.ConsultadaEm.Kind != DateTimeKind.Utc)
            return Resultado<Guid>.Falha(TipoErro.Validacao, ConsultasDoProcessoOpcoes.ForaDeUtc);

        try
        {
            var consulta = ProcessoConsulta.Registrar(
                requisicao.ProcessoId, ator.Id, requisicao.ConsultadaEm, requisicao.UltimaMovimentacaoEm,
                DateOnly.FromDateTime(calendario.ParaLocal(requisicao.ConsultadaEm)), requisicao.Texto, relogio.AgoraUtc);
            consultas.Adicionar(consulta);
            await unidade.SalvarAsync(ct);
            return Resultado<Guid>.Ok(consulta.Id);
        }
        catch (ExcecaoDeDominio ex)
        {
            return Resultado<Guid>.Falha(TipoErro.Validacao, ex.Message);
        }
    }
}
