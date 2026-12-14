using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>
/// O que a tela e a exportação da produtividade têm em comum: quem pode ver, quem é produtor e como as atividades
/// realizadas se agrupam. Assim as duas respondem igual para o mesmo pedido.
/// </summary>
internal static class AcessoAProdutividade
{
    /// <summary>O resultado da verificação: o produtor encontrado ou a falha pronta.</summary>
    internal sealed record Verificacao(
        UsuarioAutenticado? Ator, Usuario? Produtor, Perfil? Perfil, TipoErro? Erro, string? Mensagem)
    {
        public bool Falhou => Erro is not null;

        public static Verificacao Falha(TipoErro erro, string mensagem) => new(null, null, null, erro, mensagem);
    }

    /// <summary>
    /// Na ordem: só a Diretoria (<c>AcessoNegado</c>); depois <paramref name="validar"/>, que devolve a mensagem de
    /// validação ou nulo; por fim o produtor, que é quem tem hoje um perfil de Produção, ativo ou não. Qualquer outro
    /// Id responde como inexistente.
    /// </summary>
    public static async Task<Verificacao> VerificarAsync(
        IContextoDeAcesso contexto, IUsuarioRepositorio usuarios, IPerfilRepositorio perfis, Guid produtorId,
        Func<string?> validar, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhDiretoria: true } ator)
            return Verificacao.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        if (validar() is { } mensagem) return Verificacao.Falha(TipoErro.Validacao, mensagem);

        var produtor = await usuarios.ObterPorIdAsync(produtorId, ct);
        var perfil = produtor is null ? null : await perfis.ObterPorIdAsync(produtor.PerfilId, ct);
        if (produtor is null || perfil is not { Tipo: TipoPerfil.Producao })
            return Verificacao.Falha(TipoErro.NaoEncontrado, ProdutividadeOpcoes.ProdutorNaoEncontrado);

        return new Verificacao(ator, produtor, perfil, null, null);
    }

    /// <summary>As realizadas de <c>[deUtc, ateUtc)</c>, um grupo por complexidade, sempre os três, mesmo vazios.</summary>
    public static async Task<ProdutividadeDoProdutor> ConsultarAsync(
        IAtividadeRepositorio atividades, Usuario produtor, Perfil perfil, DateTime deUtc, DateTime ateUtc,
        CancellationToken ct)
    {
        var realizadas = await atividades.ListarRealizadasAsync(produtor.Id, deUtc, ateUtc, ct);

        var grupos = Enumerable
            .Range(Atividade.ComplexidadeMinima, Atividade.ComplexidadeMaxima - Atividade.ComplexidadeMinima + 1)
            .Select(complexidade => new GrupoDeComplexidade(
                complexidade, [.. realizadas.Where(a => a.Complexidade == complexidade)]))
            .ToList();

        return new ProdutividadeDoProdutor(
            produtor.Id, produtor.Nome, perfil.Nome, produtor.NumeroOab, produtor.Ativo, grupos,
            await atividades.ObterPrimeiraConclusaoAsync(produtor.Id, ct));
    }
}
