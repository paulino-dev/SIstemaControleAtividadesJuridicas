using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>Os nomes da urgência e das situações de uma solicitação, como as telas os escrevem, e a cor de cada situação.</summary>
public static class RotulosDeSolicitacao
{
    public static string Urgencia(UrgenciaDaSolicitacao urgencia) => TextosDeSolicitacao.Urgencia(urgencia);

    /// <summary>A situação como o cliente a lê no portal.</summary>
    public static string ParaOCliente(SituacaoParaOCliente situacao) => TextosDeSolicitacao.ParaOCliente(situacao);

    /// <summary>A situação do domínio, como a Diretoria a lê.</summary>
    public static string ParaADiretoria(SituacaoDaSolicitacao situacao) => TextosDeSolicitacao.ParaADiretoria(situacao);

    /// <summary>A etiqueta da situação do portal: a que aguarda chama a atenção; a cancelada tem a cor das canceladas.</summary>
    public static string Etiqueta(SituacaoParaOCliente situacao) => situacao switch
    {
        SituacaoParaOCliente.AguardandoAnalise => "aj-etiqueta aj-etiqueta--correcao",
        SituacaoParaOCliente.EmAndamento => "aj-etiqueta aj-etiqueta--andamento",
        SituacaoParaOCliente.Concluida => "aj-etiqueta aj-etiqueta--concluida",
        SituacaoParaOCliente.Cancelada => "aj-etiqueta aj-etiqueta--cancelada",
        _ => "aj-etiqueta aj-etiqueta--criada",
    };

    /// <summary>A etiqueta da situação da Diretoria, nas mesmas cores do portal.</summary>
    public static string Etiqueta(SituacaoDaSolicitacao situacao) => situacao switch
    {
        SituacaoDaSolicitacao.Aguardando => "aj-etiqueta aj-etiqueta--correcao",
        SituacaoDaSolicitacao.EmAtividade => "aj-etiqueta aj-etiqueta--andamento",
        SituacaoDaSolicitacao.Cancelada => "aj-etiqueta aj-etiqueta--cancelada",
        _ => "aj-etiqueta aj-etiqueta--criada",
    };
}
