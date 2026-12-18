using System.Security.Claims;
using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Components.Atividades;
using AtividadesJuridicas.Web.Components.Layout;
using AtividadesJuridicas.Web.Infra;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O filtro que resulta de clicar num botão de linha da tela de auditoria.</summary>
public class FiltroDaTelaDeAuditoriaTests
{
    private static FiltroDaTelaDeAuditoria Cheio() => new()
    {
        De = new DateOnly(2026, 1, 1),
        Ate = new DateOnly(2026, 1, 31),
        UsuarioId = Guid.CreateVersion7(),
        Entidade = "Usuario",
        EntidadeId = Guid.CreateVersion7().ToString(),
        IdCorrelacao = Guid.CreateVersion7().ToString(),
        Operacao = OperacaoAuditada.Alteracao,
        TipoRecurso = "Usuario",
        Acao = AcaoDeAcesso.Listou,
    };

    [Fact]
    public void Clicar_no_registro_deixa_so_o_periodo_e_o_registro()
    {
        var atual = Cheio();
        var registro = Guid.CreateVersion7();

        var filtro = FiltroDaTelaDeAuditoria.PorRegistro(atual, registro);

        filtro.De.Should().Be(atual.De);
        filtro.Ate.Should().Be(atual.Ate);
        filtro.EntidadeId.Should().Be(registro.ToString());
        filtro.IdCorrelacao.Should().BeNull();
        filtro.Entidade.Should().BeNull();
        filtro.Operacao.Should().BeNull();
        filtro.UsuarioId.Should().BeNull();
    }

    [Fact]
    public void Clicar_na_correlacao_deixa_so_o_periodo_e_a_correlacao()
    {
        var atual = Cheio();
        var correlacao = Guid.CreateVersion7();

        var filtro = FiltroDaTelaDeAuditoria.PorCorrelacao(atual, correlacao);

        filtro.De.Should().Be(atual.De);
        filtro.Ate.Should().Be(atual.Ate);
        filtro.IdCorrelacao.Should().Be(correlacao.ToString());
        filtro.EntidadeId.Should().BeNull();
        filtro.Entidade.Should().BeNull();
        filtro.Operacao.Should().BeNull();
        filtro.UsuarioId.Should().BeNull();
    }

    [Fact]
    public void O_filtro_de_partida_nao_e_alterado()
    {
        var atual = Cheio();
        var entidadeId = atual.EntidadeId;

        _ = FiltroDaTelaDeAuditoria.PorRegistro(atual, Guid.CreateVersion7());
        _ = FiltroDaTelaDeAuditoria.PorCorrelacao(atual, Guid.CreateVersion7());

        atual.EntidadeId.Should().Be(entidadeId);
        atual.Entidade.Should().Be("Usuario");
        atual.Operacao.Should().Be(OperacaoAuditada.Alteracao);
        atual.UsuarioId.Should().NotBeNull();
    }

    [Fact]
    public void A_copia_tem_os_mesmos_valores_e_nao_muda_com_o_original()
    {
        var atual = Cheio();

        var copia = atual.Copia();

        copia.Should().NotBeSameAs(atual).And.BeEquivalentTo(atual);
        atual.Entidade = "Perfil";
        atual.UsuarioId = null;
        copia.Entidade.Should().Be("Usuario");
        copia.UsuarioId.Should().NotBeNull();
    }

    [Fact]
    public void Voltar_os_do_painel_traz_do_aplicado_tudo_menos_o_periodo()
    {
        var aplicado = Cheio();
        var campos = new FiltroDaTelaDeAuditoria
        {
            De = new DateOnly(2026, 2, 1),
            Ate = new DateOnly(2026, 2, 28),
            Entidade = "Perfil",
            Acao = AcaoDeAcesso.Baixou,
        };

        campos.VoltarOsDoPainel(aplicado);

        // O período fica fora do painel (na linha): o que está nos campos não muda.
        campos.De.Should().Be(new DateOnly(2026, 2, 1));
        campos.Ate.Should().Be(new DateOnly(2026, 2, 28));
        campos.Should().BeEquivalentTo(aplicado, o => o.Excluding(f => f.De).Excluding(f => f.Ate));
    }
}

/// <summary>As páginas que o perfil Cliente pode abrir.</summary>
public class RotasDoClienteTests
{
    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("minha-senha")]
    [InlineData("minha-senha/")]
    [InlineData("Minha-Senha")]
    [InlineData("minha-senha?x=1")]
    [InlineData("minha-senha#topo")]
    [InlineData("nao-encontrada")]
    [InlineData("meus-documentos")]
    [InlineData("documentos-comuns")]
    [InlineData("andamento")]
    public void Rotas_do_portal_sao_permitidas(string caminho) =>
        RotasDoCliente.Permite(caminho).Should().BeTrue();

    [Theory]
    [InlineData("meus-documentos/")]
    [InlineData("Meus-Documentos")]
    [InlineData("meus-documentos?x=1")]
    [InlineData("meus-documentos#topo")]
    [InlineData("meus%2Ddocumentos")]
    [InlineData("andamento")]
    [InlineData("andamento/")]
    [InlineData("Andamento")]
    [InlineData("andamento?situacao=1")]
    [InlineData("andamento#topo")]
    [InlineData("andamen%74o")]
    public void Variantes_do_endereco_das_paginas_so_do_portal_valem_nas_duas_funcoes(string caminho)
    {
        RotasDoCliente.Exclusiva(caminho).Should().BeTrue();
        RotasDoCliente.Permite(caminho).Should().BeTrue();
    }

    [Fact]
    public void Endereco_duplamente_codificado_nao_e_exclusivo_nem_permitido()
    {
        RotasDoCliente.Exclusiva("meus%252Ddocumentos").Should().BeFalse();
        RotasDoCliente.Permite("meus%252Ddocumentos").Should().BeFalse();
    }

    [Fact]
    public void So_meus_documentos_e_andamento_sao_exclusivas_do_portal()
    {
        RotasDoCliente.Exclusiva("meus-documentos").Should().BeTrue();
        RotasDoCliente.Exclusiva("andamento").Should().BeTrue();
        RotasDoCliente.Exclusiva("").Should().BeFalse();
        RotasDoCliente.Exclusiva("minha-senha").Should().BeFalse();
        RotasDoCliente.Exclusiva("documentos-comuns").Should().BeFalse();
        RotasDoCliente.Exclusiva("clientes").Should().BeFalse();
    }

    [Theory]
    [InlineData("clientes")]
    [InlineData("processos")]
    [InlineData("atividades")]
    [InlineData("agenda")]
    [InlineData("areas")]
    [InlineData("usuarios")]
    [InlineData("perfis")]
    [InlineData("auditoria")]
    [InlineData("produtores")]
    [InlineData("produtores/0199a3f2-7c1e-7000-8000-000000000001")]
    [InlineData("minha-senha/outra")]
    [InlineData("qualquer-coisa")]
    public void Paginas_internas_e_desconhecidas_nao_sao_permitidas(string caminho) =>
        RotasDoCliente.Permite(caminho).Should().BeFalse();

    [Theory]
    [InlineData("minhas-solicitacoes")]
    [InlineData("minhas-solicitacoes/")]
    [InlineData("Minhas-Solicitacoes")]
    [InlineData("minhas-solicitacoes?situacao=1")]
    [InlineData("minhas-solicitacoes/nova")]
    [InlineData("minhas-solicitacoes/Nova")]
    [InlineData("minhas-solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd")]
    [InlineData("minhas-solicitacoes/0199A3F2-7C1E-7000-8000-00000000ABCD")]
    [InlineData("minhas-solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd?enviada=1")]
    [InlineData("minhas-solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd#topo")]
    [InlineData("minhas-solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd/editar")]
    [InlineData("minhas-solicitacoes/0199A3F2-7C1E-7000-8000-00000000ABCD/Editar")]
    [InlineData("minhas-solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd/editar/")]
    // Os outros formatos que a restrição {Id:guid} do roteador aceita (Guid.TryParse): montam a mesma página, então
    // também são só do portal. Com o padrão de 36 caracteres do brief, a equipe abriria a página por eles.
    [InlineData("minhas-solicitacoes/0199a3f27c1e7000800000000000abcd")]
    [InlineData("minhas-solicitacoes/{0199a3f2-7c1e-7000-8000-00000000abcd}")]
    [InlineData("minhas-solicitacoes/%7B0199a3f2-7c1e-7000-8000-00000000abcd%7D")]
    [InlineData("minhas-solicitacoes/0199a3f27c1e7000800000000000abcd/editar")]
    public void Rotas_das_solicitacoes_do_portal_abrem_ao_cliente_e_sao_exclusivas(string caminho)
    {
        RotasDoCliente.Permite(caminho).Should().BeTrue();
        RotasDoCliente.Exclusiva(caminho).Should().BeTrue();
    }

    [Theory]
    [InlineData("minhas-solicitacoes/abc")]
    [InlineData("minhas-solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd/excluir")]
    [InlineData("minhas-solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd/editar/mais")]
    [InlineData("minhas-solicitacoes/nova/editar")]
    // 36 hífens casariam com o padrão [0-9a-fA-F-]{36} do brief, mas não são um Guid.
    [InlineData("minhas-solicitacoes/------------------------------------")]
    [InlineData("minhas-solicitacoes/------------------------------------/editar")]
    [InlineData("minhas-solicitacoes/0199a3f27c1e7000800000000000abc")]
    [InlineData("minhas-solicitacoesx")]
    [InlineData("solicitacoes")]
    [InlineData("solicitacoes/0199a3f2-7c1e-7000-8000-00000000abcd")]
    public void Rotas_parecidas_nao_abrem(string caminho)
    {
        RotasDoCliente.Permite(caminho).Should().BeFalse();
        RotasDoCliente.Exclusiva(caminho).Should().BeFalse();
    }
}

public class EnvioComConfirmacaoTests
{
    [Fact]
    public void Sem_exigencia_o_pedido_ja_envia()
    {
        var envio = new EnvioComConfirmacao(exigeConfirmacao: false);

        envio.Pedir().Should().BeTrue();
        envio.AguardandoConfirmacao.Should().BeFalse();
    }

    [Fact]
    public void Com_exigencia_o_pedido_so_mostra_o_aviso_e_a_confirmacao_envia_uma_vez()
    {
        var envio = new EnvioComConfirmacao(exigeConfirmacao: true);

        envio.Pedir().Should().BeFalse();
        envio.AguardandoConfirmacao.Should().BeTrue();
        envio.Confirmar().Should().BeTrue();
        envio.AguardandoConfirmacao.Should().BeFalse();
        envio.Confirmar().Should().BeFalse();

        // O aviso vale para um envio só.
        envio.Pedir().Should().BeFalse();
        envio.AguardandoConfirmacao.Should().BeTrue();
    }

    [Fact]
    public void Cancelar_fecha_o_aviso_e_o_proximo_pedido_avisa_de_novo()
    {
        var envio = new EnvioComConfirmacao(exigeConfirmacao: true);
        envio.Pedir();

        envio.Cancelar();

        envio.AguardandoConfirmacao.Should().BeFalse();
        envio.Confirmar().Should().BeFalse();
        envio.Pedir().Should().BeFalse();
        envio.AguardandoConfirmacao.Should().BeTrue();
    }

    [Fact]
    public void Confirmar_sem_aviso_na_tela_nao_envia()
    {
        var envio = new EnvioComConfirmacao(exigeConfirmacao: true);

        envio.Confirmar().Should().BeFalse();
    }
}

public class TamanhoDeArquivoTests
{
    [Fact]
    public void Formata_bytes_quilobytes_e_megabytes()
    {
        TamanhoDeArquivo.Formatar(0).Should().Be("0 B");
        TamanhoDeArquivo.Formatar(1023).Should().Be("1023 B");
        TamanhoDeArquivo.Formatar(1024).Should().Be("1 KB");
        TamanhoDeArquivo.Formatar(1536).Should().Be("1,5 KB");
        TamanhoDeArquivo.Formatar(1024 * 1024).Should().Be("1 MB");
        TamanhoDeArquivo.Formatar(5 * 1024 * 1024 + 512 * 1024).Should().Be("5,5 MB");
    }

    [Fact]
    public void A_formatacao_nao_depende_da_cultura_da_thread()
    {
        var anterior = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

            TamanhoDeArquivo.Formatar(1536).Should().Be("1,5 KB");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = anterior;
        }
    }
}

public class IdentidadeHttpTests
{
    private static ClaimsPrincipal Com(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "teste"));

    [Fact]
    public void Marca_do_portal_so_vale_com_a_claim()
    {
        IdentidadeHttp.EhDoPortal(Com(new Claim("atividades:portal", "1"))).Should().BeTrue();
        IdentidadeHttp.EhDoPortal(Com()).Should().BeFalse();
        IdentidadeHttp.EhDoPortal(Com(new Claim("atividades:portal", "0"))).Should().BeFalse();
        IdentidadeHttp.EhDoPortal(Com(new Claim("atividades:portal", "true"))).Should().BeFalse();
    }
}

public class RotulosDePerfilTests
{
    [Fact]
    public void Cada_tipo_tem_o_seu_rotulo()
    {
        RotulosDePerfil.DoTipo(TipoPerfil.Diretoria).Should().Be("Diretoria");
        RotulosDePerfil.DoTipo(TipoPerfil.Producao).Should().Be("Produção");
        RotulosDePerfil.DoTipo(TipoPerfil.Cliente).Should().Be("Cliente");
    }
}

public class RotulosDoAndamentoTests
{
    [Fact]
    public void Cada_situacao_tem_o_seu_rotulo()
    {
        RotulosDoAndamento.Da(SituacaoDoAndamento.EmAndamento).Should().Be("Em andamento");
        RotulosDoAndamento.Da(SituacaoDoAndamento.Concluida).Should().Be("Concluída");
    }
}

public class TextosDoClienteTests
{
    [Fact]
    public void Aviso_de_inativacao_conta_os_usuarios_do_portal()
    {
        TextosDoCliente.Inativado(0).Should().Be("Cliente inativado.");
        TextosDoCliente.Inativado(1).Should().Be("Cliente inativado. 1 usuário do portal ficou sem acesso.");
        TextosDoCliente.Inativado(3).Should().Be("Cliente inativado. 3 usuários do portal ficaram sem acesso.");
    }
}

/// <summary>As frases da confirmação de inativação de um usuário.</summary>
public class TextosDaInativacaoTests
{
    [Fact]
    public void So_partes()
    {
        TextosDaInativacao.Pendencias("Pedro", new PendenciasDoUsuario(2, 0, 0)).Should()
            .Be("Este usuário tem 2 partes pendentes. Esses itens continuam atribuídos a Pedro até serem redistribuídos.");
        TextosDaInativacao.Pendencias("Pedro", new PendenciasDoUsuario(1, 0, 0)).Should()
            .Be("Este usuário tem 1 parte pendente. Esses itens continuam atribuídos a Pedro até serem redistribuídos.");
    }

    [Fact]
    public void So_revisoes()
    {
        TextosDaInativacao.Pendencias("Davi", new PendenciasDoUsuario(0, 1, 0)).Should()
            .Be("Este usuário tem 1 revisão pendente. Esses itens continuam atribuídos a Davi até serem redistribuídos.");
        TextosDaInativacao.Pendencias("Davi", new PendenciasDoUsuario(0, 3, 0)).Should()
            .Be("Este usuário tem 3 revisões pendentes. Esses itens continuam atribuídos a Davi até serem redistribuídos.");
    }

    [Fact]
    public void So_eventos()
    {
        TextosDaInativacao.Pendencias("Paula", new PendenciasDoUsuario(0, 0, 1)).Should()
            .Be("Este usuário tem 1 evento futuro. Esses itens continuam atribuídos a Paula até serem redistribuídos.");
        TextosDaInativacao.Pendencias("Paula", new PendenciasDoUsuario(0, 0, 4)).Should()
            .Be("Este usuário tem 4 eventos futuros. Esses itens continuam atribuídos a Paula até serem redistribuídos.");
    }

    [Fact]
    public void Os_tres_e_dois_a_dois()
    {
        TextosDaInativacao.Pendencias("Ana", new PendenciasDoUsuario(1, 2, 3)).Should()
            .Be("Este usuário tem 1 parte pendente, 2 revisões pendentes e 3 eventos futuros. " +
                "Esses itens continuam atribuídos a Ana até serem redistribuídos.");
        TextosDaInativacao.Pendencias("Ana", new PendenciasDoUsuario(1, 0, 3)).Should()
            .Be("Este usuário tem 1 parte pendente e 3 eventos futuros. " +
                "Esses itens continuam atribuídos a Ana até serem redistribuídos.");
    }

    [Fact]
    public void Sem_pendencias_nao_ha_frase_de_pendencias_so_a_pergunta()
    {
        TextosDaInativacao.Pendencias("Ana", new PendenciasDoUsuario(0, 0, 0)).Should().BeNull();
        TextosDaInativacao.Pergunta("Ana").Should().Be("Confirmar a inativação de Ana?");
    }
}

public class ContagemTests
{
    [Theory]
    [InlineData(0, "0 documentos")]
    [InlineData(1, "1 documento")]
    [InlineData(8, "8 documentos")]
    public void Contagem_usa_o_singular_so_para_um(int quantidade, string esperado)
    {
        Contagem.De(quantidade, "documento", "documentos").Should().Be(esperado);
    }

    [Theory]
    [InlineData(5, 1, "5 áreas · 1 inativa")]
    [InlineData(5, 0, "5 áreas")]
    [InlineData(1, 1, "1 área · 1 inativa")]
    [InlineData(7, 2, "7 áreas · 2 inativas")]
    public void Contagem_com_inativos_so_fala_deles_quando_ha(int total, int inativos, string esperado)
    {
        Contagem.ComInativos(total, inativos, "área", "áreas", "inativa", "inativas").Should().Be(esperado);
    }
}

public class IdentificadorCurtoTests
{
    [Fact]
    public void Identificador_curto_traz_os_oito_primeiros_caracteres_e_reticencias()
    {
        IdentificadorCurto.De(Guid.Parse("0199a3f2-7c1e-7000-8000-000000000001")).Should().Be("0199a3f2…");
    }
}

public class RecadosTests
{
    [Fact]
    public void Recado_e_entregue_uma_vez_so_e_vale_o_ultimo()
    {
        var recados = new Recados();
        recados.Retirar().Should().BeNull();

        recados.Deixar("Usuário salvo.");
        recados.Deixar("Usuário inativado.", TipoDeAviso.Sucesso);

        recados.Retirar().Should().Be(new Recado("Usuário inativado.", TipoDeAviso.Sucesso));
        recados.Retirar().Should().BeNull();
    }

    [Fact]
    public void Recado_leva_as_sobreposicoes_e_as_entrega_uma_vez_so()
    {
        SobreposicaoDeAgenda[] sobreposicoes =
        [
            new(Guid.NewGuid(), "Rafael Teles", new DateTime(2026, 10, 7, 13, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 10, 7, 14, 30, 0, DateTimeKind.Utc)),
        ];
        var recados = new Recados();

        recados.Deixar("Evento salvo.", TipoDeAviso.Sucesso, sobreposicoes);

        var recado = recados.Retirar();
        recado.Should().NotBeNull();
        recado!.Texto.Should().Be("Evento salvo.");
        recado.Tipo.Should().Be(TipoDeAviso.Sucesso);
        recado.Sobreposicoes.Should().BeSameAs(sobreposicoes);
        recados.Retirar().Should().BeNull();
    }

    [Fact]
    public void Recado_sem_sobreposicoes_continua_como_era()
    {
        var recados = new Recados();

        recados.Deixar("Evento excluído.");

        recados.Retirar().Should().Be(new Recado("Evento excluído.", TipoDeAviso.Sucesso, null));
    }
}

public class ResumoDeAuditoriaTests
{
    private readonly FusoDoEscritorio _fuso = new("America/Sao_Paulo");

    [Theory]
    [InlineData("{\"Status\":{\"de\":\"Feita\",\"para\":\"Concluida\"}}", "Status: Feita → Concluida")]
    [InlineData("{\"De\":\"Feita\",\"Para\":\"Concluida\"}", "De: Feita · Para: Concluida")]
    [InlineData("{\"ConcluidoEm\":{\"de\":null,\"para\":\"2026-10-08T21:11:00Z\"}}", "ConcluidoEm: null → 08/10/2026 18:11")]
    [InlineData("{\"email\":\"desconhecido@correio.example\"}", "email: desconhecido@correio.example")]
    [InlineData("{\"DataEntrega\":\"2090-06-15\",\"Complexidade\":2,\"Ativo\":true}", "DataEntrega: 15/06/2090 · Complexidade: 2 · Ativo: true")]
    [InlineData("{\"Partes\":[1,2],\"Endereco\":{\"Cidade\":\"Maceió\"}}", "Partes: [1,2] · Endereco: {\"Cidade\":\"Maceió\"}")]
    [InlineData("{\"Quando\":\"2026-10-08T21:11:00\"}", "Quando: 08/10/2026 18:11")]
    public void Resumo_le_os_campos_gravados(string dados, string esperado)
    {
        ResumoDeAuditoria.De(dados, _fuso).Should().Be(esperado);
    }

    [Theory]
    [InlineData(null, "—")]
    [InlineData("", "—")]
    [InlineData("{}", "—")]
    [InlineData("texto solto", "texto solto")]
    [InlineData("[1,2]", "[1,2]")]
    [InlineData("{\"quebrado\":", "{\"quebrado\":")]
    public void Resumo_de_dados_fora_da_forma_mostra_o_que_veio(string? dados, string esperado)
    {
        ResumoDeAuditoria.De(dados, _fuso).Should().Be(esperado);
    }
}

public class TextosDeDocumentoTests
{
    private readonly FusoDoEscritorio _fuso = new("America/Sao_Paulo");

    [Fact]
    public void Endereco_leva_ao_download()
    {
        TextosDeDocumento.Endereco(Guid.Parse("0199a3f2-7c1e-7000-8000-000000000001"))
            .Should().Be("/documentos/0199a3f2-7c1e-7000-8000-000000000001/baixar");
    }

    [Fact]
    public void Detalhe_junta_tamanho_data_e_autor_sem_separador_solto()
    {
        var quando = new DateTime(2026, 9, 2, 13, 14, 0, DateTimeKind.Utc);

        TextosDeDocumento.Detalhe(412 * 1024, quando, "Marina Couto", _fuso).Should().Be("412 KB · 02/09/2026 10:14 · Marina Couto");
        TextosDeDocumento.Detalhe(412 * 1024, quando, null, _fuso).Should().Be("412 KB · 02/09/2026 10:14");
    }
}

public class RotulosDeProcessoTests
{
    [Theory]
    [InlineData(StatusProcesso.Ativo, "Ativo", "Ativos")]
    [InlineData(StatusProcesso.Suspenso, "Suspenso", "Suspensos")]
    [InlineData(StatusProcesso.Arquivado, "Arquivado", "Arquivados")]
    [InlineData(StatusProcesso.Encerrado, "Encerrado", "Encerrados")]
    public void Situacao_no_singular_e_no_plural(StatusProcesso status, string singular, string plural)
    {
        RotulosDeProcesso.Situacao(status).Should().Be(singular);
        RotulosDeProcesso.SituacaoNoPlural(status).Should().Be(plural);
    }

    [Fact]
    public void Numero_vazio_e_sem_numero()
    {
        RotulosDeProcesso.Numero(null).Should().Be("Sem número");
        RotulosDeProcesso.Numero("0000000-00.2026.5.19.0002").Should().Be("0000000-00.2026.5.19.0002");
        RotulosDeProcesso.Polo(PoloProcessual.Terceiro).Should().Be("Terceiro");
    }
}

public class TextosDoClienteDaFichaTests
{
    private static ClienteDetalhe Cliente(string? logradouro = null, string? numero = null, string? complemento = null,
        string? bairro = null, string? cidade = null, string? uf = null, string? cep = null) =>
        new(Guid.NewGuid(), TipoCliente.PessoaJuridica, "Transportes Litoral Ltda.", null, null,
            logradouro, numero, complemento, bairro, cidade, uf, cep, null, true,
            null, null, null, "00.000.000/0002-00", null, null, null, null);

    [Fact]
    public void Tipo_e_documento()
    {
        TextosDoCliente.Tipo(TipoCliente.PessoaFisica).Should().Be("Pessoa física");
        TextosDoCliente.Documento(TipoCliente.PessoaJuridica, "00.000.000/0002-00").Should().Be("CNPJ 00.000.000/0002-00");
        TextosDoCliente.Documento(TipoCliente.PessoaFisica, "529.982.247-25").Should().Be("CPF 529.982.247-25");
    }

    [Fact]
    public void Endereco_so_com_o_que_ha()
    {
        TextosDoCliente.Endereco(Cliente("Av. do Porto", "1200", null, "Jaraguá", "Maceió", "AL"))
            .Should().Be("Av. do Porto, 1200, Jaraguá, Maceió/AL");
        TextosDoCliente.Endereco(Cliente("Rua A", null, "sala 4", null, "Maceió", null, "57000-000"))
            .Should().Be("Rua A, sala 4, Maceió, CEP 57000-000");
        TextosDoCliente.Endereco(Cliente(uf: "AL")).Should().Be("AL");
        TextosDoCliente.Endereco(Cliente()).Should().BeNull();
    }

    [Theory]
    [InlineData(null, "Os usuários do portal deste cliente ficam sem acesso até ele ser reativado.")]
    [InlineData(0, "O cliente pode ser reativado depois.")]
    [InlineData(1, "1 usuário do portal fica sem acesso até o cliente ser reativado.")]
    [InlineData(3, "3 usuários do portal ficam sem acesso até o cliente ser reativado.")]
    public void Consequencia_da_inativacao(int? usuarios, string esperado)
    {
        TextosDoCliente.ConsequenciaDaInativacao(usuarios).Should().Be(esperado);
    }
}

public class ValorEmReaisTests
{
    [Theory]
    [InlineData("84.000,00", 84000)]
    [InlineData("84000", 84000)]
    [InlineData("84000,5", 84000.5)]
    [InlineData("1.234.567,89", 1234567.89)]
    [InlineData("0,50", 0.5)]
    [InlineData(" 84.000,00 ", 84000)]
    public void Le_o_formato_brasileiro(string texto, double esperado)
    {
        ValorEmReais.TentarLer(texto, out var valor).Should().BeTrue();
        valor.Should().Be((decimal)esperado);
    }

    [Theory]
    [InlineData("84000.50")]
    [InlineData("1.2.3")]
    [InlineData("84.00")]
    [InlineData("abc")]
    [InlineData("-10")]
    [InlineData("10,555")]
    [InlineData("٣")]
    [InlineData("８４.０００,００")]
    public void Recusa_o_que_nao_e_o_formato_brasileiro(string texto)
    {
        ValorEmReais.TentarLer(texto, out _).Should().BeFalse();
    }

    [Fact]
    public void Recusa_sem_lancar_o_que_estoura_o_decimal()
    {
        ValorEmReais.TentarLer(new string('1', 30), out var valor).Should().BeFalse();
        valor.Should().BeNull();
    }

    [Fact]
    public void Vazio_e_nulo_e_valido_e_escreve_com_duas_casas()
    {
        ValorEmReais.TentarLer("  ", out var vazio).Should().BeTrue();
        vazio.Should().BeNull();
        ValorEmReais.Escrever(84000m).Should().Be("84.000,00");
        ValorEmReais.Escrever(null).Should().BeNull();
    }
}

public class RotulosDeAtividadeTests
{
    [Theory]
    [InlineData(StatusAtividade.Criada, "Criadas")]
    [InlineData(StatusAtividade.EmAndamento, "Em andamento")]
    [InlineData(StatusAtividade.Feita, "Feitas")]
    [InlineData(StatusAtividade.ParaCorrecao, "Para correção")]
    [InlineData(StatusAtividade.Corrigida, "Corrigidas")]
    [InlineData(StatusAtividade.Concluida, "Concluídas")]
    [InlineData(StatusAtividade.Reaberta, "Reabertas")]
    [InlineData(StatusAtividade.Suspensa, "Suspensas")]
    [InlineData(StatusAtividade.Cancelada, "Canceladas")]
    public void Situacao_no_plural_e_o_nome_do_chip(StatusAtividade status, string plural)
    {
        RotulosDeAtividade.SituacaoNoPlural(status).Should().Be(plural);
    }

    [Theory]
    [InlineData(StatusAtividade.EmAndamento, "Em andamento", "andamento")]
    [InlineData(StatusAtividade.Suspensa, "Suspensa", "suspensa")]
    [InlineData(StatusAtividade.Cancelada, "Cancelada", "cancelada")]
    public void Rotulo_e_classe_da_etiqueta(StatusAtividade status, string rotulo, string classe)
    {
        RotulosDeAtividade.Status(status).Should().Be(rotulo);
        RotulosDeAtividade.ClasseDaEtiqueta(status).Should().Be(classe);
    }
}

public class AvatarDePessoaTests
{
    [Theory]
    [InlineData("Beatriz Lins", "BL")]
    [InlineData("Otávio Brandão", "OB")]
    [InlineData("Maria de Fátima Souza", "MS")]
    [InlineData("  ana   lima  ", "AL")]
    [InlineData("Marina", "MA")]
    [InlineData("é", "É")]
    [InlineData("", "?")]
    [InlineData("   ", "?")]
    public void Sigla_sao_as_iniciais_do_primeiro_e_do_ultimo_nome(string nome, string sigla)
    {
        AvatarDePessoa.Sigla(nome).Should().Be(sigla);
    }

    // A soma dos códigos dos caracteres, módulo 4: 1128, 1117, 1154 e 1159 dão 0, 1, 2 e 3.
    [Theory]
    [InlineData("Rafael Teles", "aj-avatar--azul")]
    [InlineData("Camila Prado", "aj-avatar--verde")]
    [InlineData("Marina Couto", "aj-avatar--ambar")]
    [InlineData("Beatriz Lins", "aj-avatar--lilas")]
    public void Classe_sai_da_soma_dos_codigos_do_nome(string nome, string classe)
    {
        AvatarDePessoa.Classe(nome).Should().Be(classe);
    }

    [Fact]
    public void Classe_nao_muda_com_espacos_nas_pontas_e_nome_vazio_e_azul()
    {
        AvatarDePessoa.Classe("  Marina Couto ").Should().Be("aj-avatar--ambar");
        AvatarDePessoa.Classe("").Should().Be("aj-avatar--azul");
    }

    // O "você" da agenda é o avatar dourado: o .aj-avatar sem modificador de cor. Os outros levam a cor de sempre, a
    // do nome.
    [Theory]
    [InlineData("Rafael Teles", "aj-avatar--azul")]
    [InlineData("Beatriz Lins", "aj-avatar--lilas")]
    public void Classes_de_outra_pessoa_levam_a_cor_de_sempre_do_nome(string nome, string classe)
    {
        AvatarDePessoa.Classe(nome).Should().Be(classe);
        AvatarDePessoa.Classes(nome, proprio: false).Should().Be($"aj-avatar {AvatarDePessoa.Classe(nome)}");
    }

    [Theory]
    [InlineData("Rafael Teles")]
    [InlineData("Marina Couto")]
    [InlineData("")]
    public void Classes_do_proprio_usuario_sao_as_do_avatar_dourado_qualquer_que_seja_o_nome(string nome)
    {
        AvatarDePessoa.Classes(nome, proprio: true).Should().Be("aj-avatar");
    }

    // A classe inteira, para as telas não montarem a string (nem aparar o espaço da classe vazia).
    [Theory]
    [InlineData("Rafael Teles", "aj-avatar aj-avatar--azul")]
    [InlineData("Beatriz Lins", "aj-avatar aj-avatar--lilas")]
    public void Classes_de_outra_pessoa_junta_o_avatar_e_a_cor(string nome, string classes)
    {
        AvatarDePessoa.Classes(nome, proprio: false).Should().Be(classes);
    }

    [Theory]
    [InlineData("Rafael Teles")]
    [InlineData("")]
    public void Classes_do_proprio_usuario_e_so_o_avatar_dourado_sem_espaco_sobrando(string nome)
    {
        AvatarDePessoa.Classes(nome, proprio: true).Should().Be("aj-avatar");
    }
}

public class TextosDeAtividadeTests
{
    private readonly FusoDoEscritorio _fuso = new("America/Sao_Paulo");

    [Theory]
    [InlineData(false, "Entrega em 09/10/2026 · Trabalhista")]
    [InlineData(true, "Entrega 09/10/2026 · Trabalhista")]
    public void Entrega_com_data_e_area(bool curta, string esperado)
    {
        TextosDeAtividade.Entrega(new DateOnly(2026, 10, 9), "Trabalhista", curta).Should().Be(esperado);
    }

    [Fact]
    public void Entrega_sem_area_ou_sem_data()
    {
        TextosDeAtividade.Entrega(new DateOnly(2026, 10, 9), null, curta: false).Should().Be("Entrega em 09/10/2026");
        TextosDeAtividade.Entrega(new DateOnly(2026, 10, 9), "  ", curta: true).Should().Be("Entrega 09/10/2026");
        TextosDeAtividade.Entrega(null, "Trabalhista", curta: false).Should().Be("Sem data de entrega · Trabalhista");
        TextosDeAtividade.Entrega(null, null, curta: true).Should().Be("Sem data de entrega");
    }

    [Fact]
    public void Mudanca_do_primeiro_registro_e_so_a_situacao()
    {
        TextosDeAtividade.Mudanca(null, StatusAtividade.Criada).Should().Be("Criada");
        TextosDeAtividade.Mudanca(StatusAtividade.Criada, StatusAtividade.EmAndamento).Should().Be("Criada → Em andamento");
        TextosDeAtividade.Mudanca(StatusAtividade.Feita, StatusAtividade.ParaCorrecao).Should().Be("Feita → Para correção");
    }

    [Fact]
    public void Data_curta_no_horario_do_escritorio()
    {
        TextosDeAtividade.DataCurta(_fuso, new DateTime(2026, 10, 7, 19, 42, 0, DateTimeKind.Utc)).Should().Be("07/10 16:42");
        // Perto da meia-noite vale o dia do escritório, não o de Greenwich.
        TextosDeAtividade.DataCurta(_fuso, new DateTime(2026, 10, 8, 2, 30, 0, DateTimeKind.Utc)).Should().Be("07/10 23:30");
    }

    [Theory]
    [InlineData(0, "0 atividades", null)]
    [InlineData(1, "1 atividade", "1 atrasada")]
    [InlineData(8, "8 atividades", "8 atrasadas")]
    public void Contagem_e_atrasadas_no_numero_certo(int quantidade, string contagem, string? atrasadas)
    {
        TextosDeAtividade.Contagem(quantidade).Should().Be(contagem);
        TextosDeAtividade.Atrasadas(quantidade).Should().Be(atrasadas);
    }
}

public class FiltroDeSituacaoTests
{
    public static TheoryData<string> ValoresDaUrl() =>
        ["em-aberto", "pendentes-de-conclusao", "criada", "em-andamento", "suspensa", "cancelada", "reaberta", "para-correcao", "corrigida", "feita", "concluida"];

    [Theory]
    [MemberData(nameof(ValoresDaUrl))]
    public void Ida_e_volta_de_todos_os_valores(string valor) =>
        FiltroDeSituacao.DaUrl(valor).ValorDaUrl.Should().Be(valor);

    [Fact]
    public void Em_aberto_e_uma_situacao()
    {
        FiltroDeSituacao.DaUrl("em-aberto").Should().Be(FiltroDeSituacao.Aberto);
        FiltroDeSituacao.Aberto.Grupo.Should().Be(GrupoDeSituacao.EmAberto);
        FiltroDeSituacao.Aberto.Status.Should().BeNull();
        FiltroDeSituacao.DaUrl("suspensa").Should().Be(FiltroDeSituacao.De(StatusAtividade.Suspensa));
        FiltroDeSituacao.De(StatusAtividade.Suspensa).Grupo.Should().BeNull();
        FiltroDeSituacao.Todas.ValorDaUrl.Should().BeNull();
    }

    [Theory]
    [InlineData("xyz")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Suspensa")]
    [InlineData("nao-encerradas")]
    public void Valor_desconhecido_ou_nulo_e_Todas(string? valor) =>
        FiltroDeSituacao.DaUrl(valor).Should().Be(FiltroDeSituacao.Todas);

    [Fact]
    public void Ordem_do_seletor() =>
        FiltroDeSituacao.OrdemDoSeletor.Select(f => f.Rotulo).Should().Equal(
            "Todas", "Em aberto", "Pendentes de conclusão (inclui as suspensas)", "Criada", "Em andamento", "Suspensa",
            "Cancelada", "Reaberta", "Para correção", "Corrigida", "Feita", "Concluída");
}

/// <summary>A origem de Produtores que a ficha da atividade e as telas de ação levam adiante, e o voltar da ficha.</summary>
public class OrigemDaAtividadeTests
{
    private static readonly Guid Produtor = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");

    [Fact]
    public void Consulta_leva_o_mes_so_com_produtor_valido_e_mes_no_formato()
    {
        OrigemDaAtividade.Consulta("produtores", Produtor.ToString(), "2026-10")
            .Should().Be($"?de=produtores&produtor={Produtor}&mes=2026-10");
        OrigemDaAtividade.Consulta("produtores", Produtor.ToString(), null).Should().Be($"?de=produtores&produtor={Produtor}");
        OrigemDaAtividade.Consulta("produtores", "lixo", "2026-10").Should().Be("?de=produtores");
        OrigemDaAtividade.Consulta("produtores", Produtor.ToString(), "<script>").Should().Be($"?de=produtores&produtor={Produtor}");
        OrigemDaAtividade.Consulta("produtores", Produtor.ToString(), "2026-1").Should().Be($"?de=produtores&produtor={Produtor}");
        OrigemDaAtividade.Consulta("produtores", Produtor.ToString(), "0001-01").Should().Be($"?de=produtores&produtor={Produtor}");
        OrigemDaAtividade.Consulta("produtores", Produtor.ToString(), "1999-12").Should().Be($"?de=produtores&produtor={Produtor}");
        OrigemDaAtividade.Consulta(null, Produtor.ToString(), "2026-10").Should().BeEmpty();
    }

    [Fact]
    public void Ficha_leva_a_origem()
    {
        var atividade = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a1");

        OrigemDaAtividade.Ficha(atividade, "produtores", Produtor.ToString(), "2026-10")
            .Should().Be($"/atividades/{atividade}?de=produtores&produtor={Produtor}&mes=2026-10");
        OrigemDaAtividade.Ficha(atividade, null, null, null).Should().Be($"/atividades/{atividade}");
    }

    [Fact]
    public void Voltar_da_ficha_vai_a_tela_do_produtor_no_mes()
    {
        OrigemDaAtividade.Voltar(null, Produtor.ToString(), "2026-10").Should().Be(("/atividades", "Atividades"));
        OrigemDaAtividade.Voltar("produtores", Produtor.ToString(), "2026-10")
            .Should().Be(($"/produtores/{Produtor}?mes=2026-10", "Produtor"));
        OrigemDaAtividade.Voltar("produtores", Produtor.ToString(), null).Should().Be(($"/produtores/{Produtor}", "Produtor"));
        OrigemDaAtividade.Voltar("produtores", Produtor.ToString(), "lixo").Should().Be(($"/produtores/{Produtor}", "Produtor"));
        OrigemDaAtividade.Voltar("produtores", Produtor.ToString(), "0001-01").Should().Be(($"/produtores/{Produtor}", "Produtor"));
        OrigemDaAtividade.Voltar("produtores", "lixo", "2026-10").Should().Be(("/produtores", "Produtores"));
        OrigemDaAtividade.Voltar("produtores", null, null).Should().Be(("/produtores", "Produtores"));
    }

    [Fact]
    public void Notificacoes_e_inicio_levam_so_a_origem_e_voltam_a_tela_de_onde_se_veio()
    {
        var atividade = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a1");

        OrigemDaAtividade.Voltar("notificacoes", null, null).Should().Be(("/notificacoes", "Notificações"));
        OrigemDaAtividade.Voltar("inicio", null, null).Should().Be(("/", "Início"));
        // Sem outros parâmetros: o que vier junto é descartado.
        OrigemDaAtividade.Consulta("notificacoes", Produtor.ToString(), "2026-10", "mes", "2026-12-10").Should().Be("?de=notificacoes");
        OrigemDaAtividade.Consulta("inicio", null, null).Should().Be("?de=inicio");
        OrigemDaAtividade.Ficha(atividade, "notificacoes", null, null).Should().Be($"/atividades/{atividade}?de=notificacoes");
        OrigemDaAtividade.Ficha(atividade, "inicio", null, null).Should().Be($"/atividades/{atividade}?de=inicio");
        OrigemDaAtividade.Consulta("Notificacoes", null, null).Should().BeEmpty("a origem é comparada exata, como as outras");
    }
}

/// <summary>
/// O pedido de abrir Minha senha pelo endereço (<c>/?abrir=minha-senha</c>): o favorito antigo de <c>/minha-senha</c>
/// leva ao Início com o pedido, e o layout abre o diálogo e tira o pedido do endereço.
/// </summary>
public class AberturaDaMinhaSenhaTests
{
    [Theory]
    [InlineData("?abrir=minha-senha")]
    [InlineData("?x=1&abrir=minha-senha")]
    public void Pede_so_no_inicio_com_o_valor_exato(string caminho) =>
        AberturaDaMinhaSenha.Pede(caminho).Should().BeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("?abrir=Minha-Senha")]
    [InlineData("?abrir=outra")]
    [InlineData("atividades?abrir=minha-senha")]
    [InlineData("minha-senha")]
    [InlineData("?abrir=")]
    [InlineData("#abrir=minha-senha")]
    public void Outro_valor_ou_outra_tela_nao_pede(string caminho) =>
        AberturaDaMinhaSenha.Pede(caminho).Should().BeFalse();

    [Theory]
    [InlineData("?abrir=minha-senha", "")]
    [InlineData("?x=1&abrir=minha-senha&y=2", "?x=1&y=2")]
    [InlineData("?abrir=minha-senha&busca=a%20b", "?busca=a%20b")]
    public void Sem_o_pedido_tira_so_o_parametro_abrir(string caminho, string esperado) =>
        AberturaDaMinhaSenha.SemOPedido(caminho).Should().Be(esperado);

    [Fact]
    public void O_endereco_do_pedido_e_um_caminho_local()
    {
        AberturaDaMinhaSenha.Endereco.Should().Be("/?abrir=minha-senha");
        UrlLocal.Normalizar(AberturaDaMinhaSenha.Endereco).Should().Be(AberturaDaMinhaSenha.Endereco);
        UrlLocal.Normalizar("/minha-senha").Should().Be("/minha-senha");
    }
}
