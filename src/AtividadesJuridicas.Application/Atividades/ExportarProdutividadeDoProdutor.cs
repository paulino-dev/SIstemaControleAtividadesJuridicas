using System.Globalization;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Domain.Auditoria;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>
/// O relatório de produtividade de um produtor num mês (<c>aaaa-MM</c>, no fuso do escritório), em PDF ou Excel.
/// <paramref name="Mes"/> e <paramref name="Formato"/> chegam como texto do endereço e são conferidos aqui, depois do
/// acesso (spec da exportação, seção 7.1).
/// </summary>
public sealed record ExportarProdutividadeDoProdutor(Guid ProdutorId, string? Mes, string? Formato)
    : IRequisicao<Resultado<ArquivoParaBaixar>>, IConsultaAuditavel
{
    private const int TamanhoNoDetalhe = 20;

    public string TipoRecurso => "Produtividade";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Baixou;
    public Guid? RecursoId => ProdutorId;

    // Os textos como chegaram, cortados: o endereço é livre e o registro de acesso não guarda texto arbitrário.
    public string? Detalhe => DetalheDeConsulta.Serializar(new { mes = Corte(Mes), formato = Corte(Formato) });

    private static string? Corte(string? texto) => texto is { Length: > TamanhoNoDetalhe } ? texto[..TamanhoNoDetalhe] : texto;
}

public sealed class ExportarProdutividadeDoProdutorManipulador(
    IContextoDeAcesso contexto, IUsuarioRepositorio usuarios, IPerfilRepositorio perfis, IAtividadeRepositorio atividades,
    ICalendarioDoEscritorio calendario, IRelogio relogio, IGeradorDeRelatorio gerador)
    : IManipulador<ExportarProdutividadeDoProdutor, Resultado<ArquivoParaBaixar>>
{
    public const string MesInvalido = "Mês inválido.";
    public const string MesFuturo = "O mês não pode ser posterior ao mês corrente.";
    public const string FormatoInvalido = "Formato inválido. Use pdf ou excel.";

    public async Task<Resultado<ArquivoParaBaixar>> ManipularAsync(
        ExportarProdutividadeDoProdutor requisicao, CancellationToken ct)
    {
        var mes = default(DateOnly);
        var formato = default(FormatoDeRelatorio);

        var verificacao = await AcessoAProdutividade.VerificarAsync(contexto, usuarios, perfis, requisicao.ProdutorId, () =>
        {
            if (!TentarLerMes(requisicao.Mes, out mes)) return MesInvalido;
            if (mes > new DateOnly(calendario.Hoje.Year, calendario.Hoje.Month, 1)) return MesFuturo;
            if (!FormatosDeRelatorio.TentarLer(requisicao.Formato, out formato)) return FormatoInvalido;
            return null;
        }, ct);
        if (verificacao.Falhou) return Resultado<ArquivoParaBaixar>.Falha(verificacao.Erro!.Value, verificacao.Mensagem!);

        // O mesmo intervalo da tela: o mês inteiro no fuso do escritório.
        var produtividade = await AcessoAProdutividade.ConsultarAsync(
            atividades, verificacao.Produtor!, verificacao.Perfil!,
            calendario.InicioDoDiaEmUtc(mes), calendario.InicioDoDiaEmUtc(mes.AddMonths(1)), ct);

        var relatorio = MontadorDoRelatorioDeProdutividade.Montar(
            produtividade, mes, calendario, relogio.AgoraUtc, verificacao.Ator!.Nome);

        return Resultado<ArquivoParaBaixar>.Ok(gerador.Gerar(relatorio, formato));
    }

    /// <summary>Exatamente <c>aaaa-MM</c> (sete caracteres), a partir de janeiro de 2000.</summary>
    private static bool TentarLerMes(string? texto, out DateOnly mes)
    {
        mes = default;
        if (texto is not { Length: 7 }
            || !DateOnly.TryParseExact(texto, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var lido)
            || lido < ProdutividadeOpcoes.PrimeiroMes)
            return false;

        mes = lido;
        return true;
    }
}
