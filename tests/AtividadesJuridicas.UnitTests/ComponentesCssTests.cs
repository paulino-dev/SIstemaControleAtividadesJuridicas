namespace AtividadesJuridicas.UnitTests;

/// <summary>
/// A barra de ações fixa é, no desktop como no tablet, uma faixa presa ao pé da coluna de conteúdo (e não um cartão
/// flutuante). Estas regras vêm do design system (<c>css/componentes.css</c>, cópia do <c>bundle.css</c> do artifact).
/// </summary>
public class ComponentesCssTests
{
    // A faixa: de borda a borda da coluna, com linha no topo, sem cantos arredondados nem sombra.
    private const string Faixa =
        "position:absolute;left:0;right:0;bottom:0;z-index:5;max-width:none;gap:var(--espaco-10);" +
        "padding:var(--espaco-14) var(--espaco-24);border:0;border-top:1px solid var(--borda);border-radius:0;box-shadow:none";

    private static string Componentes() =>
        File.ReadAllText(Path.Combine(
            GravacoesPorForaTests.RaizDoRepositorio(), "src", "AtividadesJuridicas.Web", "wwwroot", "css", "componentes.css"));

    [Fact]
    public void Barra_fixa_do_desktop_e_rodape_da_coluna()
    {
        var css = Componentes();
        css.Should().Contain(".aj-acoes--fixa{" + Faixa + "}")
            .And.Contain("[data-visao=\"desktop\"] .aj-acoes--fixa{display:flex;" + Faixa + "}")
            .And.NotContain("position:sticky");
    }

    [Fact]
    public void Espaco_da_barra_no_desktop_so_vale_com_a_barra_do_desktop()
    {
        var css = Componentes();
        css.Should().Contain("@media (min-width:1200px){.aj-app:has(.aj-so-desktop>.aj-acoes--fixa) .aj-app__conteudo{padding-bottom:104px}}")
            .And.Contain("[data-visao=\"desktop\"] .aj-app:has(.aj-so-desktop>.aj-acoes--fixa) .aj-app__conteudo{padding-bottom:104px}");
    }

    [Fact]
    public void Link_nos_detalhes_da_ficha_usa_a_cor_da_marca_como_na_tabela_e_na_linha()
    {
        var css = Componentes();
        foreach (var bloco in new[] { ".aj-tabela", ".aj-linha", ".aj-detalhes" })
            css.Should().Contain($":where({bloco} a){{color:var(--verde)}}")
                .And.Contain($":where({bloco} a:hover){{color:var(--tinta)}}");
    }

    [Fact]
    public void Barra_fixa_media_ocupa_a_coluna()
    {
        var css = Componentes();
        var medio = css.IndexOf(".aj-acoes--medio{max-width:680px}", StringComparison.Ordinal);
        var fixaMedia = css.IndexOf(".aj-acoes--fixa.aj-acoes--medio{max-width:none}", StringComparison.Ordinal);
        medio.Should().BeGreaterThan(-1);
        fixaMedia.Should().BeGreaterThan(medio);
    }

    // O calendário de atividades (2026-12-14): o cartão e o ponto com a cor da situação, e o selo "Revisão".
    [Theory]
    [InlineData("criada")]
    [InlineData("andamento")]
    [InlineData("feita")]
    [InlineData("correcao")]
    [InlineData("corrigida")]
    [InlineData("reaberta")]
    [InlineData("suspensa")]
    [InlineData("cancelada")]
    [InlineData("concluida")]
    [InlineData("atrasada")]
    public void Cartao_e_ponto_do_calendario_por_situacao(string sufixo)
    {
        var css = Componentes();
        css.Should().Contain($".aj-evento--situacao-{sufixo}{{background:var(--situacao-")
            .And.Contain($".aj-ponto-evento--situacao-{sufixo}{{background:var(--situacao-");
    }

    [Fact]
    public void Ponto_da_concluida_e_da_atrasada_usa_o_fundo()
    {
        var css = Componentes();
        css.Should().Contain(".aj-ponto-evento--situacao-concluida{background:var(--situacao-concluida-fundo)}")
            .And.Contain(".aj-ponto-evento--situacao-atrasada{background:var(--situacao-atrasada-fundo)}")
            .And.Contain(".aj-evento__selo{");
    }

    private static string Tokens() =>
        File.ReadAllText(Path.Combine(
            GravacoesPorForaTests.RaizDoRepositorio(), "src", "AtividadesJuridicas.Web", "wwwroot", "css", "tokens.css"));

    // As situações da atividade (2026-12-14): "Direcionada" passou a "Em andamento", e entraram Suspensa e Cancelada.
    [Fact]
    public void Etiquetas_de_suspensa_e_cancelada()
    {
        var css = Componentes();
        css.Should()
            .Contain(".aj-etiqueta--suspensa{background:var(--situacao-suspensa-fundo);color:var(--situacao-suspensa-texto)}")
            .And.Contain(".aj-etiqueta--cancelada{background:var(--situacao-cancelada-fundo);color:var(--situacao-cancelada-texto)}")
            .And.Contain(".aj-historico__ponto--suspensa{color:var(--situacao-suspensa-texto)}")
            .And.Contain(".aj-historico__ponto--cancelada{color:var(--situacao-cancelada-texto)}")
            .And.Contain(".aj-historico__ponto--andamento{color:var(--situacao-direcionada-texto)}")
            .And.Contain(".aj-etiqueta--andamento{background:var(--situacao-direcionada-fundo);color:var(--situacao-direcionada-texto)}")
            .And.NotContain("aj-etiqueta--direcionada")
            .And.NotContain("aj-historico__ponto--direcionada");
    }

    [Fact]
    public void Tokens_de_suspensa_e_cancelada()
    {
        Tokens().Should()
            .Contain("--situacao-suspensa-fundo: #E5E9EC;")
            .And.Contain("--situacao-suspensa-texto: #3D4F5C;")
            .And.Contain("--situacao-cancelada-fundo: #ECE7E7;")
            .And.Contain("--situacao-cancelada-texto: #6B4B4B;");
    }

    // Os quadros do início e a etiqueta Urgente (2026-12-15, issue #12).
    [Theory]
    [InlineData(".aj-quadros{")]
    [InlineData(".aj-quadro{")]
    [InlineData(".aj-quadro__nome{")]
    [InlineData(".aj-quadro__ajuda{")]
    [InlineData(".aj-quadro__numero{")]
    [InlineData(".aj-quadro__numero--alerta{color:var(--situacao-atrasada-fundo)}")]
    [InlineData(".aj-painel__cabecalho--quebra{")]
    [InlineData(".aj-etiqueta--urgente{")]
    [InlineData(".aj-etiqueta--urgente::before{display:none}")]
    public void Quadros_do_inicio_e_etiqueta_urgente(string regra) => Componentes().Should().Contain(regra);

    // As notificações (2026-12-18, issue #11): a pílula à direita do item do menu, o selo posicionado sobre o ícone do
    // Início (o invólucro do trilho e o span do ícone da barra inferior são a referência; o texto do leitor ao lado fica
    // de fora), a marca "Novo" e a tabela de cada grupo, com as colunas alinhadas entre os grupos.
    [Theory]
    [InlineData(".aj-menu__contador{flex:0 0 auto;")]
    [InlineData("margin-left:auto;")]
    [InlineData(".aj-trilho__icone{position:relative;display:inline-flex}")]
    [InlineData(".aj-nav-inferior__item>span:not(.aj-so-leitor){position:relative}")]
    [InlineData(".aj-tabela--lembretes{table-layout:fixed}")]
    [InlineData(".aj-tabela--lembretes td:nth-child(4){white-space:normal}")]
    [InlineData(".aj-selo{position:absolute;")]
    [InlineData(".aj-trilho .aj-selo{")]
    [InlineData(".aj-marca-novo{display:inline-block;")]
    public void Notificacoes(string regra) =>
        Componentes()[Componentes().IndexOf("/* ---------- Notificações (dez/2026) ---------- */", StringComparison.Ordinal)..]
            .Should().Contain(regra);
}
