using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;

namespace AtividadesJuridicas.UnitTests.Domain;

/// <summary>A marca Urgente e a regra "prazo hoje" (issue #12).</summary>
public class UrgenciaDaAtividadeTests
{
    private static readonly DateTime T0 = new(2026, 10, 9, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Hoje = new(2026, 10, 20);

    private readonly PessoaDaAtividade _diana = new(Guid.CreateVersion7(), TipoPerfil.Diretoria, true);
    private readonly PessoaDaAtividade _pedro = new(Guid.CreateVersion7(), TipoPerfil.Producao, true);

    private Atividade Nova(bool urgente = false, DateOnly? entrega = null, bool semEntrega = false) =>
        Atividade.Criar(
            new DadosDaAtividade("Elaborar contestação", "Prazo de 15 dias.", semEntrega ? null : entrega ?? Hoje, 1),
            VinculoDaAtividade.Avulsa, TipoAutor.Usuario, _diana.UsuarioId, T0, urgente: urgente);

    private Atividade Em(StatusAtividade status, bool urgente = false, DateOnly? entrega = null)
    {
        var atividade = Nova(urgente, entrega);
        if (status == StatusAtividade.Criada) return atividade;

        atividade.DefinirResponsaveis([new ResponsavelInformado(_pedro, null)], _diana, T0.AddMinutes(1), _diana.UsuarioId);
        switch (status)
        {
            case StatusAtividade.EmAndamento:
                return atividade;
            case StatusAtividade.Suspensa:
                atividade.Suspender("Aguardando", T0.AddHours(1), _diana.UsuarioId);
                return atividade;
            case StatusAtividade.Cancelada:
                atividade.Cancelar("Desistiu", T0.AddHours(1), _diana.UsuarioId);
                return atividade;
        }

        atividade.ConcluirParte(_pedro, T0.AddHours(1));
        if (status == StatusAtividade.Feita) return atividade;
        if (status is StatusAtividade.ParaCorrecao or StatusAtividade.Corrigida)
        {
            atividade.Devolver(_diana, "Ajustar", [_pedro.UsuarioId], T0.AddHours(2));
            if (status == StatusAtividade.Corrigida) atividade.ConcluirParte(_pedro, T0.AddHours(3));
            return atividade;
        }

        atividade.Aprovar(_diana, T0.AddHours(2));
        if (status == StatusAtividade.Concluida) return atividade;
        atividade.Reabrir("Ajuste", [_pedro.UsuarioId], T0.AddHours(3), _diana.UsuarioId);
        return atividade;
    }

    public static TheoryData<StatusAtividade> Todas => [.. Enum.GetValues<StatusAtividade>()];

    [Fact]
    public void Criar_sem_urgente_nasce_sem_a_marca() => Nova().Urgente.Should().BeFalse();

    [Fact]
    public void Criar_com_urgente_nasce_com_a_marca() => Nova(urgente: true).Urgente.Should().BeTrue();

    [Theory]
    [MemberData(nameof(Todas))]
    public void DefinirUrgencia_liga_e_desliga_em_qualquer_situacao(StatusAtividade status)
    {
        var atividade = Em(status);
        atividade.Status.Should().Be(status);

        atividade.DefinirUrgencia(true);
        atividade.Urgente.Should().BeTrue();
        atividade.DefinirUrgencia(false);
        atividade.Urgente.Should().BeFalse();
    }

    [Fact]
    public void Acoes_do_fluxo_nao_mudam_a_marca()
    {
        var atividade = Em(StatusAtividade.EmAndamento, urgente: true);
        atividade.Suspender("Parar", T0.AddHours(1), _diana.UsuarioId);
        atividade.Retomar(Hoje, null, T0.AddHours(2), _diana.UsuarioId);
        atividade.Cancelar("Parar", T0.AddHours(3), _diana.UsuarioId);
        atividade.Reativar(Hoje, "Voltar", T0.AddHours(4), _diana.UsuarioId);
        atividade.ConcluirParte(_pedro, T0.AddHours(5));
        atividade.Aprovar(_diana, T0.AddHours(6));
        atividade.Urgente.Should().BeTrue();
        atividade.Reabrir("Ajuste", [_pedro.UsuarioId], T0.AddHours(7), _diana.UsuarioId);

        atividade.Urgente.Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(Todas))]
    public void MostraUrgente_so_em_nao_encerrada(StatusAtividade status)
    {
        var esperado = status is not (StatusAtividade.Concluida or StatusAtividade.Cancelada);

        Em(status, urgente: true).MostraUrgente.Should().Be(esperado);
        Em(status, urgente: false).MostraUrgente.Should().BeFalse();
    }

    [Fact]
    public void MostraUrgente_volta_depois_de_reabrir_e_de_reativar()
    {
        var concluida = Em(StatusAtividade.Concluida, urgente: true);
        concluida.Reabrir("Ajuste", [_pedro.UsuarioId], T0.AddDays(1), _diana.UsuarioId);
        concluida.MostraUrgente.Should().BeTrue();

        var cancelada = Em(StatusAtividade.Cancelada, urgente: true);
        cancelada.Reativar(Hoje, "Voltar", T0.AddDays(1), _diana.UsuarioId);
        cancelada.MostraUrgente.Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(Todas))]
    public void VenceHoje_so_em_aberto_com_entrega_hoje(StatusAtividade status)
    {
        var emAberto = status.EstaEmAberto();

        Em(status).VenceHoje(Hoje).Should().Be(emAberto);
        Em(status).VenceHoje(Hoje.AddDays(1)).Should().BeFalse();
        Em(status).VenceHoje(Hoje.AddDays(-1)).Should().BeFalse();
    }

    [Fact]
    public void VenceHoje_falso_sem_data() => Nova(semEntrega: true).VenceHoje(Hoje).Should().BeFalse();
}
