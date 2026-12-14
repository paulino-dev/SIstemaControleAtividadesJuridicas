using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Identidade;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>
/// O resumo da semana da tela inicial. Relógio padrão: quarta, 16/12/2026, 13:00 UTC (10:00 em São Paulo); a semana
/// vai de 14 a 20/12 e acaba em 21/12, 03:00 UTC (meia-noite de lá).
/// </summary>
public class ResumoDaSemanaTests
{
    private static readonly DateTime Agora = new(2026, 12, 16, 13, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FimDaSemana = new(2026, 12, 21, 3, 0, 0, DateTimeKind.Utc);

    private readonly Cenario _c = new();
    private readonly Usuario _pedro, _paula;

    public ResumoDaSemanaTests()
    {
        _c.Relogio.AgoraUtc = Agora;
        _pedro = _c.NovoUsuario("Pedro", "pedro@x.com", _c.PerfilProducao);
        _paula = _c.NovoUsuario("Paula", "paula@x.com", _c.PerfilProducao);
    }

    private Evento Novo(Usuario criador, TipoEvento tipo, DateTime inicio, string titulo = "Audiência de instrução")
    {
        var evento = Evento.Criar(
            new DadosDoEvento(titulo, null, null, tipo, inicio, 60), VinculoDoEvento.Nenhum,
            new PessoaDoEvento(criador.Id, true), []);
        _c.Eventos.Itens.Add(evento);
        return evento;
    }

    private Task<Resultado<ResumoDaSemana>> Obter(Usuario? ator) =>
        new ObterResumoDaSemanaManipulador(_c.Como(ator), _c.Eventos, _c.Calendario, _c.Relogio)
            .ManipularAsync(new ObterResumoDaSemana(), default);

    [Fact]
    public async Task Sem_ator_e_acesso_negado()
    {
        var resultado = await Obter(null);

        resultado.Erro.Should().Be(TipoErro.AcessoNegado);
    }

    [Fact]
    public async Task Conta_audiencias_e_reunioes_que_comecam_de_agora_ate_o_fim_do_domingo()
    {
        Novo(_c.Diretor, TipoEvento.Audiencia, new DateTime(2026, 12, 16, 14, 0, 0, DateTimeKind.Utc));
        Novo(_c.Diretor, TipoEvento.Reuniao, new DateTime(2026, 12, 20, 23, 0, 0, DateTimeKind.Utc));
        Novo(_c.Diretor, TipoEvento.Prazo, new DateTime(2026, 12, 17, 14, 0, 0, DateTimeKind.Utc));
        Novo(_c.Diretor, TipoEvento.Outro, new DateTime(2026, 12, 18, 14, 0, 0, DateTimeKind.Utc));

        var resumo = (await Obter(_c.Diretor)).Valor!;

        resumo.Audiencias.Should().Be(1);
        resumo.Reunioes.Should().Be(1);
        resumo.Segunda.Should().Be(new DateOnly(2026, 12, 14));
        resumo.Hoje.Should().Be(new DateOnly(2026, 12, 16));
    }

    [Fact]
    public async Task Inicio_igual_a_agora_conta_e_inicio_no_fim_da_semana_nao()
    {
        Novo(_c.Diretor, TipoEvento.Audiencia, Agora);
        Novo(_c.Diretor, TipoEvento.Audiencia, Agora.AddMinutes(-1));
        Novo(_c.Diretor, TipoEvento.Reuniao, FimDaSemana);
        Novo(_c.Diretor, TipoEvento.Reuniao, FimDaSemana.AddMinutes(-1));

        var resumo = (await Obter(_c.Diretor)).Valor!;

        resumo.Audiencias.Should().Be(1);
        resumo.Reunioes.Should().Be(1);
    }

    [Fact]
    public async Task No_domingo_a_semana_e_a_que_comecou_seis_dias_antes()
    {
        _c.Relogio.AgoraUtc = new DateTime(2026, 12, 21, 2, 0, 0, DateTimeKind.Utc);
        Novo(_c.Diretor, TipoEvento.Reuniao, new DateTime(2026, 12, 21, 2, 30, 0, DateTimeKind.Utc));

        var resumo = (await Obter(_c.Diretor)).Valor!;

        resumo.Segunda.Should().Be(new DateOnly(2026, 12, 14));
        resumo.Hoje.Should().Be(new DateOnly(2026, 12, 20));
        resumo.Reunioes.Should().Be(1);
    }

    [Fact]
    public async Task Le_o_relogio_uma_vez()
    {
        await Obter(_c.Diretor);

        _c.Relogio.Leituras.Should().Be(1);
    }

    [Fact]
    public async Task Producao_consulta_so_o_que_ve_e_diretoria_tudo()
    {
        Novo(_paula, TipoEvento.Audiencia, Agora.AddHours(1));
        Novo(_pedro, TipoEvento.Audiencia, Agora.AddHours(2));

        (await Obter(_pedro)).Valor!.Audiencias.Should().Be(1);
        (await Obter(_c.Diretor)).Valor!.Audiencias.Should().Be(2);
    }

    [Fact]
    public async Task Proxima_audiencia_e_a_primeira_a_partir_de_agora_mesmo_em_outra_semana()
    {
        Novo(_c.Diretor, TipoEvento.Reuniao, Agora.AddHours(1));
        Novo(_c.Diretor, TipoEvento.Audiencia, Agora.AddMinutes(-1));
        var proxima = Novo(_c.Diretor, TipoEvento.Audiencia, new DateTime(2027, 1, 5, 13, 0, 0, DateTimeKind.Utc));

        var resumo = (await Obter(_c.Diretor)).Valor!;

        resumo.Audiencias.Should().Be(0);
        resumo.ProximaAudiencia!.Id.Should().Be(proxima.Id);
        resumo.ProximaAudiencia.InicioEm.Should().Be(proxima.InicioEm);
    }

    [Fact]
    public async Task Sem_audiencia_a_frente_a_proxima_e_nula()
    {
        Novo(_c.Diretor, TipoEvento.Reuniao, Agora.AddHours(1));

        (await Obter(_c.Diretor)).Valor!.ProximaAudiencia.Should().BeNull();
    }

    [Fact]
    public void Nao_e_consulta_auditavel()
    {
        typeof(ObterResumoDaSemana).Should().NotImplement<IConsultaAuditavel>();
    }
}
