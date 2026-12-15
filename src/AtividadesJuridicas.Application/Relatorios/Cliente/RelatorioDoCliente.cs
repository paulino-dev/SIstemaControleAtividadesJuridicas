using System.Globalization;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;

namespace AtividadesJuridicas.Application.Relatorios.Cliente;

/// <summary>
/// O relatório do cliente montado, para o resumo do diálogo: a tela mostra os totais dele. Só a Diretoria
/// (spec do relatório do cliente, seção 6).
/// </summary>
public sealed record ObterRelatorioDoCliente(Guid ClienteId, DateOnly? De, DateOnly? Ate, VersaoDoRelatorioDoCliente Versao)
    : IRequisicao<Resultado<Relatorio>>, IConsultaAuditavel
{
    public string TipoRecurso => RelatorioDoClienteOpcoes.TipoRecurso;
    public AcaoDeAcesso Acao => AcaoDeAcesso.Visualizou;
    public Guid? RecursoId => ClienteId;

    public string? Detalhe => DetalheDeConsulta.Serializar(new
    {
        de = De?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ate = Ate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        versao = RelatorioDoClienteOpcoes.Chave(Versao),
    });
}

/// <summary>
/// O arquivo do relatório do cliente. Os quatro parâmetros chegam como texto do endereço e são conferidos aqui, depois
/// do acesso: quem não tem acesso recebe acesso negado, nunca erro de validação (contrato da #8).
/// </summary>
public sealed record BaixarRelatorioDoCliente(Guid ClienteId, string? De, string? Ate, string? Versao, string? Formato)
    : IRequisicao<Resultado<ArquivoParaBaixar>>, IConsultaAuditavel
{
    private const int TamanhoNoDetalhe = 20;

    public string TipoRecurso => RelatorioDoClienteOpcoes.TipoRecurso;
    public AcaoDeAcesso Acao => AcaoDeAcesso.Baixou;
    public Guid? RecursoId => ClienteId;

    // Os textos como chegaram, cortados: o endereço é livre e o registro de acesso não guarda texto arbitrário.
    public string? Detalhe => DetalheDeConsulta.Serializar(
        new { de = Corte(De), ate = Corte(Ate), versao = Corte(Versao), formato = Corte(Formato) });

    private static string? Corte(string? texto) => texto is { Length: > TamanhoNoDetalhe } ? texto[..TamanhoNoDetalhe] : texto;
}

public static class RelatorioDoClienteOpcoes
{
    public const string TipoRecurso = "RelatorioDoCliente";

    /// <summary>A soma das linhas de todas as tabelas acima da qual o relatório pede um período menor.</summary>
    public const int LinhasMaximas = 5000;

    public static readonly DateOnly PrimeiroDia = new(2000, 1, 1);

    public const string AcessoNegado = "Acesso negado.";
    public const string ClienteNaoEncontrado = "Cliente não encontrado.";
    public const string PeriodoAusente = "Informe o início e o fim do período.";
    public const string InicioDepoisDoFim = "O início do período não pode ser depois do fim.";
    public const string FimDepoisDeHoje = "O fim do período não pode ser depois de hoje.";
    public const string AntesDe2000 = "Informe um período a partir de 2000.";
    public const string VersaoInvalida = "Versão inválida.";
    public const string FormatoInvalido = "Formato inválido. Use pdf ou excel.";
    public const string Grande = "O relatório passou de 5.000 linhas. Escolha um período menor.";

    /// <summary>"cliente" ou "interna", como no endereço do download.</summary>
    public static string Chave(VersaoDoRelatorioDoCliente versao) => versao switch
    {
        VersaoDoRelatorioDoCliente.ParaOCliente => "cliente",
        VersaoDoRelatorioDoCliente.Interna => "interna",
        _ => ((int)versao).ToString(CultureInfo.InvariantCulture),
    };

    public static bool TentarLerVersao(string? texto, out VersaoDoRelatorioDoCliente versao)
    {
        versao = texto switch
        {
            "cliente" => VersaoDoRelatorioDoCliente.ParaOCliente,
            "interna" => VersaoDoRelatorioDoCliente.Interna,
            _ => default,
        };
        return versao != default;
    }

    /// <summary>Exatamente <c>aaaa-MM-dd</c>.</summary>
    public static bool TentarLerData(string? texto, out DateOnly data) =>
        DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out data);
}

/// <summary>
/// O caminho comum do resumo e do download: acesso, validação, cliente, leitura, montador e limite de tamanho. Assim
/// o resumo e o arquivo nunca respondem coisas diferentes para o mesmo pedido.
/// </summary>
public sealed class PreparoDoRelatorioDoCliente(
    IContextoDeAcesso contexto, IDadosDoRelatorioDoCliente dados, ICalendarioDoEscritorio calendario, IRelogio relogio)
{
    /// <param name="validarTextos">Roda depois do acesso; devolve a mensagem de erro, ou nulo.</param>
    public async Task<Resultado<Relatorio>> MontarAsync(
        Guid clienteId, Func<(DateOnly? De, DateOnly? Ate, VersaoDoRelatorioDoCliente Versao, string? Erro)> validarTextos,
        CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhDiretoria: true } ator)
            return Resultado<Relatorio>.Falha(TipoErro.AcessoNegado, RelatorioDoClienteOpcoes.AcessoNegado);

        var (de, ate, versao, erro) = validarTextos();
        erro ??= Validar(de, ate, versao);
        if (erro is not null) return Resultado<Relatorio>.Falha(TipoErro.Validacao, erro);

        var cliente = await dados.ObterClienteAsync(clienteId, ct);
        if (cliente is null)
            return Resultado<Relatorio>.Falha(TipoErro.NaoEncontrado, RelatorioDoClienteOpcoes.ClienteNaoEncontrado);

        var inicio = calendario.InicioDoDiaEmUtc(de!.Value);
        var fim = calendario.InicioDoDiaEmUtc(ate!.Value.AddDays(1));
        var lidos = await dados.LerAsync(cliente, inicio, fim, ct);

        var relatorio = MontadorDoRelatorioDoCliente.Montar(
            lidos, new ParametrosDoRelatorioDoCliente(versao, de.Value, ate.Value, inicio, fim, relogio.AgoraUtc, ator.Nome),
            calendario);

        if (relatorio.Tabelas.Sum(t => t.TotalDeLinhas) > RelatorioDoClienteOpcoes.LinhasMaximas)
            return Resultado<Relatorio>.Falha(TipoErro.Validacao, RelatorioDoClienteOpcoes.Grande);

        return Resultado<Relatorio>.Ok(relatorio);
    }

    private string? Validar(DateOnly? de, DateOnly? ate, VersaoDoRelatorioDoCliente versao)
    {
        if (de is null || ate is null) return RelatorioDoClienteOpcoes.PeriodoAusente;
        if (de > ate) return RelatorioDoClienteOpcoes.InicioDepoisDoFim;
        if (ate > calendario.Hoje) return RelatorioDoClienteOpcoes.FimDepoisDeHoje;
        if (de < RelatorioDoClienteOpcoes.PrimeiroDia) return RelatorioDoClienteOpcoes.AntesDe2000;
        if (!Enum.IsDefined(versao)) return RelatorioDoClienteOpcoes.VersaoInvalida;
        return null;
    }
}

public sealed class ObterRelatorioDoClienteManipulador(
    IContextoDeAcesso contexto, IDadosDoRelatorioDoCliente dados, ICalendarioDoEscritorio calendario, IRelogio relogio)
    : IManipulador<ObterRelatorioDoCliente, Resultado<Relatorio>>
{
    public Task<Resultado<Relatorio>> ManipularAsync(ObterRelatorioDoCliente requisicao, CancellationToken ct) =>
        new PreparoDoRelatorioDoCliente(contexto, dados, calendario, relogio)
            .MontarAsync(requisicao.ClienteId, () => (requisicao.De, requisicao.Ate, requisicao.Versao, null), ct);
}

public sealed class BaixarRelatorioDoClienteManipulador(
    IContextoDeAcesso contexto, IDadosDoRelatorioDoCliente dados, ICalendarioDoEscritorio calendario, IRelogio relogio,
    IGeradorDeRelatorio gerador)
    : IManipulador<BaixarRelatorioDoCliente, Resultado<ArquivoParaBaixar>>
{
    public async Task<Resultado<ArquivoParaBaixar>> ManipularAsync(BaixarRelatorioDoCliente requisicao, CancellationToken ct)
    {
        var formato = default(FormatoDeRelatorio);

        var montado = await new PreparoDoRelatorioDoCliente(contexto, dados, calendario, relogio).MontarAsync(
            requisicao.ClienteId,
            () =>
            {
                if (!RelatorioDoClienteOpcoes.TentarLerData(requisicao.De, out var de)
                    || !RelatorioDoClienteOpcoes.TentarLerData(requisicao.Ate, out var ate))
                    return (null, null, default, RelatorioDoClienteOpcoes.PeriodoAusente);
                if (!RelatorioDoClienteOpcoes.TentarLerVersao(requisicao.Versao, out var versao))
                    return (de, ate, default, RelatorioDoClienteOpcoes.VersaoInvalida);
                if (!FormatosDeRelatorio.TentarLer(requisicao.Formato, out formato))
                    return (de, ate, versao, RelatorioDoClienteOpcoes.FormatoInvalido);
                return (de, ate, versao, null);
            },
            ct);

        return montado.Sucesso
            ? Resultado<ArquivoParaBaixar>.Ok(gerador.Gerar(montado.Valor!, formato))
            : Resultado<ArquivoParaBaixar>.Falha(montado.Erro!.Value, montado.Mensagem!);
    }
}
