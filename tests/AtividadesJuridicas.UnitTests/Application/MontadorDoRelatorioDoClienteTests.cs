using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Cadastros;
using static AtividadesJuridicas.UnitTests.Application.DadosDeRelatorioComSentinelas;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>O montador do relatório do cliente: as duas versões, as regras de tempo e o que não pode vazar (spec, seção 5).</summary>
public class MontadorDoRelatorioDoClienteTests
{
    private static readonly CalendarioFixo Calendario = new();

    private static Relatorio Montar(DadosDoRelatorioDoCliente dados, VersaoDoRelatorioDoCliente versao) =>
        MontadorDoRelatorioDoCliente.Montar(dados, Parametros(versao), Calendario);

    private static Relatorio ParaOCliente(DadosDoRelatorioDoCliente dados) => Montar(dados, VersaoDoRelatorioDoCliente.ParaOCliente);

    private static Relatorio Interna(DadosDoRelatorioDoCliente dados) => Montar(dados, VersaoDoRelatorioDoCliente.Interna);

    private static TabelaDoRelatorio Tabela(Relatorio relatorio, string titulo) => relatorio.Tabelas.Single(t => t.Titulo == titulo);

    private static IReadOnlyList<IReadOnlyList<CelulaDoRelatorio>> Linhas(Relatorio relatorio, string titulo) =>
        Tabela(relatorio, titulo).Grupos.Single().Linhas;

    private static string? Celula(IReadOnlyList<CelulaDoRelatorio> linha, TabelaDoRelatorio tabela, string coluna)
    {
        var i = tabela.Colunas.Select(c => c.Titulo).ToList().IndexOf(coluna);
        i.Should().BeGreaterThanOrEqualTo(0, $"a coluna \"{coluna}\" existe");
        return FormatacaoDeRelatorio.Texto(linha[i], tabela.Colunas[i]);
    }

    private static List<string?> Coluna(Relatorio relatorio, string tabela, string coluna)
    {
        var t = Tabela(relatorio, tabela);
        return [.. t.Grupos.Single().Linhas.Select(l => Celula(l, t, coluna))];
    }

    // ---- Versão para o cliente ----

    [Fact]
    public void Versao_do_cliente_tem_so_atividades_e_solicitacoes()
    {
        ParaOCliente(Completo()).Tabelas.Select(t => t.Titulo).Should().Equal("Atividades", "Solicitações");
    }

    [Fact]
    public void Versao_do_cliente_tem_exatamente_as_colunas_do_portal()
    {
        var relatorio = ParaOCliente(Completo());

        Tabela(relatorio, "Atividades").Colunas.Select(c => c.Titulo).Should().Equal(
            "Título", "Área", "Processo", "Situação em 30/11/2026", "Concluída em");
        Tabela(relatorio, "Solicitações").Colunas.Select(c => c.Titulo).Should().Equal(
            "Aberta em", "Solicitante", "Pedido", "Urgência", "Situação em 30/11/2026");
    }

    [Fact]
    public void Versao_do_cliente_nao_tem_aviso_nem_emissor_e_mascara_o_cpf()
    {
        var relatorio = ParaOCliente(Completo());

        relatorio.Aviso.Should().BeNull();
        relatorio.EmitidoPor.Should().BeNull();
        relatorio.Titulo.Should().Be("Relatório do cliente");
        relatorio.Cabecalho.Select(c => (c.Rotulo, c.Valor)).Should().Equal(
            ("Cliente", "Ana Beatriz Moura"), ("CPF", "***.741.963-**"), ("Período", "01/11/2026 a 30/11/2026"));
        relatorio.Totais.Select(t => t.Rotulo).Should().Equal("Atividades", "Concluídas no período", "Solicitações");
        relatorio.Orientacao.Should().Be(OrientacaoDoRelatorio.Paisagem);
        relatorio.EmitidoEm.Should().Be(new DateTime(2026, 12, 14, 12, 0, 0));
    }

    [Fact]
    public void Versao_do_cliente_nao_contem_nenhuma_sentinela()
    {
        var texto = TodoOTexto(ParaOCliente(Completo()));

        foreach (var sentinela in Sentinelas) texto.Should().NotContain(sentinela);
    }

    [Fact]
    public void Versao_interna_contem_as_sentinelas()
    {
        var texto = TodoOTexto(Interna(Completo()));

        foreach (var sentinela in Sentinelas) texto.Should().Contain(sentinela);
    }

    [Fact]
    public void Face_do_portal()
    {
        var relatorio = ParaOCliente(Completo());

        Coluna(relatorio, "Atividades", "Título").Should().Equal("Contestação", "Recurso suspenso", "Acordo cancelado");
        Coluna(relatorio, "Atividades", "Situação em 30/11/2026").Should().Equal("Concluída", "Em andamento", "Cancelada");
        Coluna(relatorio, "Atividades", "Concluída em").Should().Equal("10/11/2026", "—", "—");
        Coluna(relatorio, "Atividades", "Processo").Should().Equal("0001234-56.2026.5.07.0001", "—", "—");
    }

    [Fact]
    public void Observacao_do_cliente()
    {
        ParaOCliente(Completo()).Observacao.Should().Be(
            "Situações e datas referentes ao fim do período. Os demais dados são os do momento da emissão.");
    }

    [Fact]
    public void Cnpj_mascarado_e_completo()
    {
        var empresa = Dados(cliente: new ClienteLido(ClienteId, "Empresa Ltda.", TipoCliente.PessoaJuridica, "12345678000190"));

        ParaOCliente(empresa).Cabecalho[1].Should().Be(new ItemDoCabecalho("CNPJ", "**.345.678/0001-**"));
        Interna(empresa).Cabecalho[1].Should().Be(new ItemDoCabecalho("CNPJ", "12.345.678/0001-90"));
    }

    // ---- Versão interna: atividades e solicitações ----

    [Fact]
    public void Interna_tem_aviso_emissor_cpf_completo_e_texto_B()
    {
        var relatorio = Interna(Completo());

        relatorio.Aviso.Should().Be("Uso interno — não enviar ao cliente");
        relatorio.EmitidoPor.Should().Be("SENTINELA-EMISSOR");
        relatorio.Cabecalho[1].Should().Be(new ItemDoCabecalho("CPF", CpfCompleto));
        relatorio.Observacao.Should().Be(
            "Situações no fim do período, pelo histórico. Os demais dados (títulos, responsáveis, processos, eventos) são " +
            "os do momento da emissão. Excluir uma atividade ou trocar o cliente dela muda relatórios de períodos passados. " +
            "A situação do processo é sempre a atual.");
        relatorio.Tabelas.Select(t => t.Titulo).Should().Equal(
            "Atividades", "Solicitações", "Processos", "Última consulta dos processos", "Audiências e reuniões",
            "Próximos compromissos");
    }

    [Fact]
    public void Interna_atividades_tem_as_dez_colunas()
    {
        var relatorio = Interna(Completo());

        Tabela(relatorio, "Atividades").Colunas.Select(c => c.Titulo).Should().Equal(
            "Título", "Área", "Processo", "Situação em 30/11/2026", "Concluída em", "Criada em", "Entrega", "Responsáveis",
            "Revisor", "Origem");
        var tabela = Tabela(relatorio, "Atividades");
        var contestacao = tabela.Grupos.Single().Linhas[0];
        Celula(contestacao, tabela, "Criada em").Should().Be("10/10/2026 09:00");
        Celula(contestacao, tabela, "Entrega").Should().Be("20/11/2026");
        Celula(contestacao, tabela, "Revisor").Should().Be("SENTINELA-REVISOR");
        Celula(contestacao, tabela, "Origem").Should().Be("Solicitação de 10/10/2026");
        Coluna(relatorio, "Atividades", "Situação em 30/11/2026").Should().Equal("Concluída", "Suspensa", "Cancelada");
    }

    [Fact]
    public void Solicitacao_interna_mostra_situacao_da_diretoria_e_atividade()
    {
        var relatorio = Interna(Completo());

        Tabela(relatorio, "Solicitações").Colunas.Select(c => c.Titulo).Should().Equal(
            "Aberta em", "Solicitante", "Pedido", "Urgência", "Situação em 30/11/2026", "Atividade");
        Coluna(relatorio, "Solicitações", "Situação em 30/11/2026").Should().Equal("Distribuída");
        Coluna(relatorio, "Solicitações", "Atividade").Should().Equal("SENTINELA-ATIVIDADE-DA-SOLICITACAO");
        Coluna(relatorio, "Solicitações", "Aberta em").Should().Equal("10/11/2026 09:00");
        Coluna(relatorio, "Solicitações", "Urgência").Should().Equal("Média");
        Coluna(ParaOCliente(Completo()), "Solicitações", "Situação em 30/11/2026").Should().Equal("Em andamento");
    }

    [Fact]
    public void Atividades_ordenadas_pela_criacao_e_depois_pelo_id()
    {
        var mesmoInstante = Dentro;
        var primeira = Atividade("B primeira pelo id", Transicoes((mesmoInstante, StatusAtividade.Criada)));
        var segunda = Atividade("A segunda pelo id", Transicoes((mesmoInstante, StatusAtividade.Criada)));
        var maisAntiga = Atividade("Z mais antiga", Transicoes((Antes, StatusAtividade.Criada)));

        Coluna(Interna(Dados([segunda, maisAntiga, primeira])), "Atividades", "Título")
            .Should().Equal("Z mais antiga", "B primeira pelo id", "A segunda pelo id");
    }

    [Fact]
    public void Atividade_sem_area_processo_entrega_e_responsaveis_tem_celulas_vazias()
    {
        var vazia = Atividade("Sem nada", Transicoes((Dentro, StatusAtividade.Criada)), area: null);
        var relatorio = Interna(Dados([vazia]));
        var tabela = Tabela(relatorio, "Atividades");
        var linha = tabela.Grupos.Single().Linhas.Single();

        foreach (var coluna in new[] { "Área", "Processo", "Concluída em", "Entrega", "Responsáveis", "Revisor", "Origem" })
            Celula(linha, tabela, coluna).Should().Be("—", coluna);
    }

    [Fact]
    public void Responsaveis_em_ordem_alfabetica_separados_por_virgula()
    {
        var atividade = Atividade("Com equipe", Transicoes((Dentro, StatusAtividade.Criada)),
            responsaveis: ["Zuleica", "Átila", "bruno"]);

        Coluna(Interna(Dados([atividade])), "Atividades", "Responsáveis").Should().Equal("Átila, bruno, Zuleica");
    }

    [Fact]
    public void Solicitacoes_abertas_no_inicio_entram_e_no_fim_nao()
    {
        var noInicio = Solicitacao("No início.", Inicio);
        var noFim = Solicitacao("No fim.", Fim);
        var antes = Solicitacao("Antes.", Inicio.AddTicks(-1));

        Coluna(ParaOCliente(Dados(solicitacoes: [noFim, noInicio, antes])), "Solicitações", "Pedido")
            .Should().Equal("No início.");
    }

    [Fact]
    public void Textos_de_vazio()
    {
        var relatorio = Interna(Dados());

        Tabela(relatorio, "Atividades").TextoDeVazio.Should().Be("Nenhuma atividade no período.");
        Tabela(relatorio, "Solicitações").TextoDeVazio.Should().Be("Nenhuma solicitação no período.");
        Tabela(relatorio, "Processos").TextoDeVazio.Should().Be("Nenhum processo.");
        Tabela(relatorio, "Audiências e reuniões").TextoDeVazio.Should().Be("Nenhuma audiência ou reunião no período.");
        Tabela(relatorio, "Próximos compromissos").TextoDeVazio.Should().Be("Nenhum compromisso marcado.");
        relatorio.Totais.Select(t => t.Valor).Should().AllBeEquivalentTo(0);
        relatorio.Tabelas.Should().OnlyContain(t => t.TotalDeLinhas == 0);
    }

    [Fact]
    public void Concluidas_no_periodo_conta_so_as_concluidas_dentro()
    {
        var relatorio = ParaOCliente(Dados(
        [
            Atividade("Dentro", Transicoes((Antes, StatusAtividade.Criada), (Dentro, StatusAtividade.Concluida))),
            Atividade("Depois", Transicoes((Antes, StatusAtividade.Criada), (Depois, StatusAtividade.Concluida))),
            Atividade("Aberta", Transicoes((Dentro, StatusAtividade.Criada))),
        ]));

        relatorio.Totais.Select(t => (t.Rotulo, t.Valor)).Should().Equal(
            ("Atividades", 3), ("Concluídas no período", 1), ("Solicitações", 0));
    }

    [Fact]
    public void Nome_do_arquivo_traz_periodo_versao_e_nome()
    {
        ParaOCliente(Completo()).NomeDoArquivo.Should().Be(
            "relatorio-cliente-2026-11-01-a-2026-11-30-para-o-cliente-ana-beatriz-moura");
        Interna(Completo()).NomeDoArquivo.Should().Be("relatorio-cliente-2026-11-01-a-2026-11-30-interno-ana-beatriz-moura");
    }

    [Fact]
    public void Texto_maior_que_a_coluna_e_cortado_com_reticencias()
    {
        var atividade = Atividade("Longa", Transicoes((Dentro, StatusAtividade.Criada)),
            responsaveis: [.. Enumerable.Range(1, 40).Select(i => $"Responsável número {i:00}")]);

        var responsaveis = Coluna(Interna(Dados([atividade])), "Atividades", "Responsáveis").Single()!;

        responsaveis.Length.Should().Be(RelatorioLimites.TextoMaximo);
        responsaveis.Should().EndWith("…");
    }

    // ---- Processos ----

    private static readonly VinculoLido VinculoAntigo = new(Antes, PoloProcessual.Ativo);

    [Fact]
    public void Processo_ativo_e_suspenso_com_vinculo_entram()
    {
        var relatorio = Interna(Dados(processos:
        [
            Processo("Ativo", VinculoAntigo),
            Processo("Suspenso", VinculoAntigo, StatusProcesso.Suspenso),
            Processo("Encerrado", VinculoAntigo, StatusProcesso.Encerrado),
        ]));

        Coluna(relatorio, "Processos", "Título").Should().Equal("Ativo", "Suspenso");
        Coluna(relatorio, "Processos", "Situação atual").Should().Equal("Ativo", "Suspenso");
        Coluna(relatorio, "Processos", "Número").Should().Equal("Sem número", "Sem número");
    }

    [Fact]
    public void Arquivado_so_entra_com_atividade()
    {
        var arquivado = Processo("Arquivado", VinculoAntigo, StatusProcesso.Arquivado);
        var outroArquivado = Processo("Outro arquivado", VinculoAntigo, StatusProcesso.Arquivado);
        var atividade = Atividade("Do arquivado", Transicoes((Dentro, StatusAtividade.Criada)), processoId: arquivado.Id,
            processoTitulo: arquivado.Titulo);

        Coluna(Interna(Dados([atividade], [arquivado, outroArquivado])), "Processos", "Título").Should().Equal("Arquivado");
    }

    [Fact]
    public void Vinculo_criado_depois_do_fim_nao_entra()
    {
        var recente = Processo("Recente", new VinculoLido(Fim, PoloProcessual.Ativo));
        var atividade = Atividade("Do recente", Transicoes((Dentro, StatusAtividade.Criada)), processoId: recente.Id);

        Linhas(Interna(Dados([atividade], [recente])), "Processos").Should().BeEmpty();
    }

    [Fact]
    public void Quem_saiu_e_voltou_vale_o_vinculo_mais_antigo()
    {
        // O vínculo vivo de hoje é de depois do fim, mas o mais antigo do par é de antes.
        Coluna(Interna(Dados(processos: [Processo("Voltou", new VinculoLido(Antes, PoloProcessual.Terceiro))])),
            "Processos", "Polo do cliente").Should().Equal("Terceiro");
    }

    [Fact]
    public void Atividades_no_periodo_conta_por_processo()
    {
        var processo = Processo("Com duas", VinculoAntigo);
        var relatorio = Interna(Dados(
        [
            Atividade("Uma", Transicoes((Dentro, StatusAtividade.Criada)), processoId: processo.Id),
            Atividade("Outra", Transicoes((Dentro, StatusAtividade.Criada)), processoId: processo.Id),
            Atividade("Fora do período", Transicoes((Depois, StatusAtividade.Criada)), processoId: processo.Id),
        ], [processo, Processo("Sem nenhuma", VinculoAntigo)]));

        Coluna(relatorio, "Processos", "Atividades no período").Should().Equal("2", "0");
    }

    [Fact]
    public void Polo_vazio_sem_vinculo_vivo()
    {
        var semVinculoVivo = Processo("Arquivado sem vínculo vivo", new VinculoLido(Antes, null), StatusProcesso.Arquivado);
        var atividade = Atividade("Dele", Transicoes((Dentro, StatusAtividade.Criada)), processoId: semVinculoVivo.Id);

        Coluna(Interna(Dados([atividade], [semVinculoVivo])), "Processos", "Polo do cliente").Should().Equal("—");
    }

    [Fact]
    public void Processos_por_titulo()
    {
        Coluna(Interna(Dados(processos: [Processo("Bravo", VinculoAntigo), Processo("alfa", VinculoAntigo)])),
            "Processos", "Título").Should().Equal("alfa", "Bravo");
    }

    // ---- Consultas ----

    [Fact]
    public void Consulta_mais_recente_antes_do_fim()
    {
        var processo = Processo("Com consultas", VinculoAntigo);
        var relatorio = Interna(Dados(processos: [processo], consultas:
        [
            Consulta(processo.Id, Antes, "Antiga."),
            Consulta(processo.Id, Dentro, "Vigente no fim."),
            Consulta(processo.Id, Fim, "Depois do fim."),
        ]));

        Coluna(relatorio, "Última consulta dos processos", "Andamento encontrado").Should().Equal("Vigente no fim.");
        Coluna(relatorio, "Última consulta dos processos", "Consultado em").Should().Equal("10/11/2026 09:00");
        Coluna(relatorio, "Última consulta dos processos", "Última movimentação no tribunal").Should().Equal("05/11/2026");
    }

    [Fact]
    public void Empate_de_ConsultadaEm_desempata_por_RegistradaEm()
    {
        var processo = Processo("Empate", VinculoAntigo);
        var relatorio = Interna(Dados(processos: [processo], consultas:
        [
            Consulta(processo.Id, Dentro, "Registrada depois.", registradaEm: Dentro.AddHours(2)),
            Consulta(processo.Id, Dentro, "Registrada antes.", registradaEm: Dentro.AddHours(1)),
        ]));

        Coluna(relatorio, "Última consulta dos processos", "Andamento encontrado").Should().Equal("Registrada depois.");
    }

    [Fact]
    public void Processo_sem_consulta_mostra_Nenhuma_consulta_registrada()
    {
        var processo = Processo("Sem consulta", VinculoAntigo, numero: "0009999-11.2026.8.06.0001");
        var relatorio = Interna(Dados(processos: [processo], consultas: [Consulta(processo.Id, Depois, "Depois do fim.")]));
        var tabela = Tabela(relatorio, "Última consulta dos processos");
        var linha = tabela.Grupos.Single().Linhas.Single();

        Celula(linha, tabela, "Processo").Should().Be("0009999-11.2026.8.06.0001");
        Celula(linha, tabela, "Andamento encontrado").Should().Be("Nenhuma consulta registrada");
        foreach (var coluna in new[] { "Consultado em", "Última movimentação no tribunal", "Texto escrito por", "Texto escrito em" })
            Celula(linha, tabela, coluna).Should().Be("—", coluna);
        tabela.Colunas.Single(c => c.Titulo == "Andamento encontrado").Tipo.Should().Be(TipoDeColuna.TextoLongo);
    }

    [Fact]
    public void Mostra_quem_escreveu_o_texto_vigente()
    {
        var processo = Processo("Corrigida", VinculoAntigo);
        var relatorio = Interna(Dados(processos: [processo],
            consultas: [Consulta(processo.Id, Dentro, "Texto corrigido.", escritaPor: "Bruno Revisor")]));

        Coluna(relatorio, "Última consulta dos processos", "Texto escrito por").Should().Equal("Bruno Revisor");
    }

    // ---- Eventos ----

    private static Relatorio ComEventos(IReadOnlyList<EventoLido> eventos, IReadOnlyList<ProcessoLido>? processos = null) =>
        Interna(Dados(processos: processos, eventos: eventos));

    [Fact]
    public void Evento_do_cliente_entra()
    {
        var relatorio = ComEventos([Evento("Audiência de instrução", Dentro, clienteId: ClienteId,
            participantes: ["Zélia", "Ana"], atividadeTitulo: "Preparar testemunhas", local: "Fórum")]);

        Coluna(relatorio, "Audiências e reuniões", "Título").Should().Equal("Audiência de instrução");
        Coluna(relatorio, "Audiências e reuniões", "Tipo").Should().Equal("Audiência");
        Coluna(relatorio, "Audiências e reuniões", "Participantes").Should().Equal("Ana, Zélia");
        Coluna(relatorio, "Audiências e reuniões", "Atividade").Should().Equal("Preparar testemunhas");
        Coluna(relatorio, "Audiências e reuniões", "Data e hora").Should().Equal("10/11/2026 09:00");
        Coluna(relatorio, "Audiências e reuniões", "Local").Should().Equal("Fórum");
    }

    [Fact]
    public void Evento_sem_cliente_no_processo_dele_entra()
    {
        var processo = Processo("Do cliente", VinculoAntigo, numero: "0001111-22.2026.8.06.0001");

        Coluna(ComEventos([Evento("Reunião sem cliente", Dentro, processoId: processo.Id, tipo: TipoEvento.Reuniao,
                processoNumero: processo.NumeroCnj, processoTitulo: processo.Titulo)], [processo]),
            "Audiências e reuniões", "Processo").Should().Equal("0001111-22.2026.8.06.0001");
    }

    [Fact]
    public void Evento_sem_cliente_em_processo_de_dois_clientes_entra_no_relatorio_dos_dois()
    {
        var compartilhado = NovoId();
        var evento = Evento("Audiência conjunta", Dentro, processoId: compartilhado);
        var doPrimeiro = Dados(processos: [Processo("Conjunto", VinculoAntigo, id: compartilhado)], eventos: [evento]);
        var doSegundo = Dados(processos: [Processo("Conjunto", VinculoAntigo, id: compartilhado)], eventos: [evento],
            cliente: new ClienteLido(OutroClienteId, "Bruno Souza", TipoCliente.PessoaFisica, null));

        Coluna(Interna(doPrimeiro), "Audiências e reuniões", "Título").Should().Equal("Audiência conjunta");
        Coluna(Interna(doSegundo), "Audiências e reuniões", "Título").Should().Equal("Audiência conjunta");
        Interna(doSegundo).Cabecalho[1].Valor.Should().Be("—");
    }

    [Fact]
    public void Evento_de_outro_cliente_no_processo_dele_nao_entra()
    {
        var processo = Processo("Do cliente", VinculoAntigo);

        Linhas(ComEventos([Evento("De outro", Dentro, clienteId: OutroClienteId, processoId: processo.Id)], [processo]),
            "Audiências e reuniões").Should().BeEmpty();
    }

    [Fact]
    public void Evento_em_processo_sem_vinculo_no_periodo_nao_entra()
    {
        var recente = Processo("Recente", new VinculoLido(Fim, PoloProcessual.Ativo));

        Linhas(ComEventos([Evento("Do recente", Dentro, processoId: recente.Id)], [recente]), "Audiências e reuniões")
            .Should().BeEmpty();
    }

    [Fact]
    public void Evento_so_com_atividade_do_cliente_entra()
    {
        var relatorio = ComEventos(
        [
            Evento("Da atividade", Dentro, atividadeDoCliente: true),
            Evento("De atividade alheia", Dentro, atividadeDoCliente: false),
        ]);

        Coluna(relatorio, "Audiências e reuniões", "Título").Should().Equal("Da atividade");
    }

    [Fact]
    public void Prazo_e_outro_nao_entram()
    {
        Linhas(ComEventos(
        [
            Evento("Prazo", Dentro, clienteId: ClienteId, tipo: TipoEvento.Prazo),
            Evento("Outro", Dentro, clienteId: ClienteId, tipo: TipoEvento.Outro),
        ]), "Audiências e reuniões").Should().BeEmpty();
    }

    [Fact]
    public void Eventos_no_limite_do_periodo()
    {
        Coluna(ComEventos(
        [
            Evento("No fim", Fim, clienteId: ClienteId),
            Evento("No início", Inicio, clienteId: ClienteId),
        ]), "Audiências e reuniões", "Título").Should().Equal("No início");
    }

    [Fact]
    public void Evento_de_hoje_depois_de_agora_entra_tambem_em_proximos_compromissos()
    {
        var parametros = new ParametrosDoRelatorioDoCliente(
            VersaoDoRelatorioDoCliente.Interna, De, new DateOnly(2026, 12, 14), Inicio,
            new DateTime(2026, 12, 15, 3, 0, 0, DateTimeKind.Utc), Agora, "Diana");
        var relatorio = MontadorDoRelatorioDoCliente.Montar(Dados(eventos:
        [
            Evento("Hoje à tarde", Agora.AddHours(2), clienteId: ClienteId),
            Evento("Hoje de manhã", Agora.AddHours(-2), clienteId: ClienteId),
        ]), parametros, Calendario);

        Coluna(relatorio, "Audiências e reuniões", "Título").Should().Equal("Hoje de manhã", "Hoje à tarde");
        Coluna(relatorio, "Próximos compromissos", "Título").Should().Equal("Hoje à tarde");
    }

    [Fact]
    public void Proximos_compromissos_exigem_vinculo_vivo_hoje()
    {
        var vivo = Processo("Vivo", new VinculoLido(Agora.AddDays(-1), PoloProcessual.Ativo));
        var removido = Processo("Removido", new VinculoLido(Antes, null), StatusProcesso.Arquivado);

        var relatorio = ComEventos(
        [
            Evento("Do vivo", Depois.AddDays(10), processoId: vivo.Id),
            Evento("Do removido", Depois.AddDays(10), processoId: removido.Id),
        ], [vivo, removido]);

        Coluna(relatorio, "Próximos compromissos", "Título").Should().Equal("Do vivo");
    }

    [Fact]
    public void Totais_da_interna()
    {
        var relatorio = Interna(Completo());

        relatorio.Totais.Select(t => (t.Rotulo, t.Valor)).Should().Equal(
            ("Atividades", 3), ("Concluídas no período", 1), ("Processos", 1), ("Audiências e reuniões", 1),
            ("Próximos compromissos", 1), ("Solicitações", 1));
    }
}
