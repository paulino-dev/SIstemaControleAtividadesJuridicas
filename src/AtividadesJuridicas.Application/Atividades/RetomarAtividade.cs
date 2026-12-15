using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>Retoma a atividade suspensa: volta à situação de antes, com a data de entrega confirmada ou trocada.</summary>
public sealed record RetomarAtividade(Guid Id, DateOnly? DataEntrega, string? Motivo, uint? VersaoEsperada) : IRequisicao<Resultado>;

public sealed class RetomarAtividadeManipulador(
    IContextoDeAcesso contexto,
    IAtividadeRepositorio atividades,
    IRelogio relogio,
    IUnidadeDeTrabalho unidade) : IManipulador<RetomarAtividade, Resultado>
{
    public async Task<Resultado> ManipularAsync(RetomarAtividade requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhDiretoria: true } ator)
            return Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        var atividade = await atividades.ObterPorIdAsync(requisicao.Id, ct);
        if (atividade is null) return Resultado.Falha(TipoErro.NaoEncontrado, AcessoAAtividade.NaoEncontrada);
        if (requisicao.VersaoEsperada is { } esperada && esperada != atividade.Versao)
            return Resultado.Falha(TipoErro.Conflito, AcessoAAtividade.Alterada);

        try
        {
            atividade.Retomar(requisicao.DataEntrega, requisicao.Motivo, relogio.AgoraUtc, ator.Id);
            await unidade.SalvarAsync(ct);
            return Resultado.Ok();
        }
        catch (ExcecaoDeDominio ex)
        {
            return Resultado.Falha(TipoErro.Validacao, ex.Message);
        }
        catch (ExcecaoDeConflito)
        {
            return Resultado.Falha(TipoErro.Conflito, AcessoAAtividade.Alterada);
        }
        catch (ExcecaoDeConcorrencia)
        {
            return Resultado.Falha(TipoErro.Conflito, AcessoAAtividade.Alterada);
        }
    }
}
