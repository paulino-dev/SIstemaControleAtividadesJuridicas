using System.Globalization;
using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Cadastros;

namespace AtividadesJuridicas.Application.Relatorios.Cliente;

/// <summary>
/// Monta o relatório do cliente num período (spec do relatório do cliente, seções 4 e 5). Puro: recebe os dados crus e
/// decide, num lugar só, o que entra e o que cada versão mostra. A versão para o cliente tem só "Atividades" e
/// "Solicitações", com as colunas do portal.
/// </summary>
public static class MontadorDoRelatorioDoCliente
{
    public const string Titulo = "Relatório do cliente";
    public const string AvisoInterno = "Uso interno — não enviar ao cliente";

    public const string ObservacaoParaOCliente =
        "Situações e datas referentes ao fim do período. Os demais dados são os do momento da emissão.";

    public const string ObservacaoInterna =
        "Situações no fim do período, pelo histórico. Os demais dados (títulos, responsáveis, processos, eventos) são " +
        "os do momento da emissão. Excluir uma atividade ou trocar o cliente dela muda relatórios de períodos passados. " +
        "A situação do processo é sempre a atual.";

    public const string Atividades = "Atividades";
    public const string ConcluidasNoPeriodo = "Concluídas no período";
    public const string Solicitacoes = "Solicitações";
    public const string Processos = "Processos";
    public const string UltimaConsulta = "Última consulta dos processos";
    public const string AudienciasEReunioes = "Audiências e reuniões";
    public const string ProximosCompromissos = "Próximos compromissos";

    public const string SemAtividades = "Nenhuma atividade no período.";
    public const string SemSolicitacoes = "Nenhuma solicitação no período.";
    public const string SemProcessos = "Nenhum processo.";
    public const string SemConsulta = "Nenhuma consulta registrada";
    public const string SemEventos = "Nenhuma audiência ou reunião no período.";
    public const string SemCompromissos = "Nenhum compromisso marcado.";

    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    public static Relatorio Montar(
        DadosDoRelatorioDoCliente dados, ParametrosDoRelatorioDoCliente p, ICalendarioDoEscritorio calendario)
    {
        ArgumentNullException.ThrowIfNull(dados);
        ArgumentNullException.ThrowIfNull(p);
        ArgumentNullException.ThrowIfNull(calendario);

        var interna = p.Versao == VersaoDoRelatorioDoCliente.Interna;
        var rotuloDaSituacao = "Situação em " + Data(p.Ate);

        var atividades = dados.Atividades
            .Select(a => (Atividade: a, Periodo: AtividadeNoPeriodo.Avaliar(a.Transicoes, p.InicioUtc, p.FimUtc)))
            .Where(x => x.Periodo.Entra)
            .OrderBy(x => x.Periodo.CriadaEm).ThenBy(x => x.Atividade.Id)
            .ToList();

        var solicitacoes = dados.Solicitacoes
            .Where(s => s.AbertaEm >= p.InicioUtc && s.AbertaEm < p.FimUtc)
            .OrderBy(s => s.AbertaEm).ThenBy(s => s.Id)
            .ToList();

        var tabelas = new List<TabelaDoRelatorio>
        {
            TabelaDeAtividades(atividades, interna, rotuloDaSituacao, calendario),
            TabelaDeSolicitacoes(solicitacoes, interna, rotuloDaSituacao, p.FimUtc, calendario),
        };

        var concluidas = atividades.Count(x => x.Periodo.ConcluidaNoPeriodo);
        List<TotalDoRelatorio> totais;

        if (interna)
        {
            var processos = ProcessosDaSecao(dados.Processos, atividades.Select(x => x.Atividade), p.FimUtc);
            var porProcesso = atividades.Where(x => x.Atividade.ProcessoId is not null)
                .GroupBy(x => x.Atividade.ProcessoId!.Value).ToDictionary(g => g.Key, g => g.Count());
            var vinculos = dados.Processos.ToDictionary(x => x.Id, x => x.Vinculo);

            var doPeriodo = dados.Eventos
                .Where(e => e.InicioEm >= p.InicioUtc && e.InicioEm < p.FimUtc)
                .Where(e => EhDoCliente(e, dados.Cliente.Id, vinculos, v => VinculoNoPeriodo(v, p.FimUtc)))
                .OrderBy(e => e.InicioEm).ThenBy(e => e.Id).ToList();
            var proximos = dados.Eventos
                .Where(e => e.InicioEm > p.AgoraUtc)
                .Where(e => EhDoCliente(e, dados.Cliente.Id, vinculos, v => v?.PoloVivo is not null))
                .OrderBy(e => e.InicioEm).ThenBy(e => e.Id).ToList();

            tabelas.Add(TabelaDeProcessos(processos, porProcesso));
            tabelas.Add(TabelaDeConsultas(processos, dados.Consultas, p.FimUtc, calendario));
            tabelas.Add(TabelaDeEventos(AudienciasEReunioes, doPeriodo, SemEventos, calendario));
            tabelas.Add(TabelaDeEventos(ProximosCompromissos, proximos, SemCompromissos, calendario));

            totais =
            [
                new(Atividades, atividades.Count), new(ConcluidasNoPeriodo, concluidas), new(Processos, processos.Count),
                new(AudienciasEReunioes, doPeriodo.Count), new(ProximosCompromissos, proximos.Count),
                new(Solicitacoes, solicitacoes.Count),
            ];
        }
        else
        {
            totais = [new(Atividades, atividades.Count), new(ConcluidasNoPeriodo, concluidas), new(Solicitacoes, solicitacoes.Count)];
        }

        return new Relatorio(
            Titulo,
            NomeDoArquivo(dados.Cliente.Nome, p.De, p.Ate, p.Versao),
            OrientacaoDoRelatorio.Paisagem,
            Cabecalho(dados.Cliente, p, interna),
            totais,
            tabelas,
            calendario.ParaLocal(p.AgoraUtc),
            interna ? p.EmitidoPor : null,
            Aviso: interna ? AvisoInterno : null,
            Observacao: interna ? ObservacaoInterna : ObservacaoParaOCliente);
    }

    /// <summary>
    /// <c>NomeDeArquivo.Limpo("relatorio cliente {De} a {Ate} {para o cliente|interno} {nome}")</c>: o nome vem no fim,
    /// para o corte do tamanho máximo levar só ele.
    /// </summary>
    public static string NomeDoArquivo(string nome, DateOnly de, DateOnly ate, VersaoDoRelatorioDoCliente versao)
    {
        var qual = versao == VersaoDoRelatorioDoCliente.Interna ? "interno" : "para o cliente";
        return NomeDeArquivo.Limpo(
            $"relatorio cliente {de.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} a " +
            $"{ate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} {qual} {nome}");
    }

    private static IReadOnlyList<ItemDoCabecalho> Cabecalho(ClienteLido cliente, ParametrosDoRelatorioDoCliente p, bool interna)
    {
        var pessoaFisica = cliente.Tipo == TipoCliente.PessoaFisica;
        var documento = cliente.Documento switch
        {
            null => "—",
            { } cpf when pessoaFisica => interna ? $"{cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}" : DocumentoMascarado.Cpf(cpf),
            { } cnpj => interna ? $"{cnpj[..2]}.{cnpj[2..5]}.{cnpj[5..8]}/{cnpj[8..12]}-{cnpj[12..]}" : DocumentoMascarado.Cnpj(cnpj),
        };

        return
        [
            new("Cliente", cliente.Nome),
            new(pessoaFisica ? "CPF" : "CNPJ", documento),
            new("Período", $"{Data(p.De)} a {Data(p.Ate)}"),
        ];
    }

    // ---- Atividades ----

    private static TabelaDoRelatorio TabelaDeAtividades(
        IReadOnlyList<(AtividadeLida Atividade, SituacaoNoPeriodo Periodo)> atividades, bool interna, string rotuloDaSituacao,
        ICalendarioDoEscritorio calendario)
    {
        List<ColunaDoRelatorio> colunas =
        [
            new("Título", TipoDeColuna.Texto, 2.2f),
            new("Área", TipoDeColuna.Texto, 1.3f),
            new("Processo", TipoDeColuna.Texto, 3),
            new(rotuloDaSituacao, TipoDeColuna.Texto, 1.5f),
            new("Concluída em", TipoDeColuna.Data, 1.4f),
        ];
        if (interna)
            colunas.AddRange(
            [
                new("Criada em", TipoDeColuna.DataHora, 1.5f),
                new("Entrega", TipoDeColuna.Data, 1.4f),
                new("Responsáveis", TipoDeColuna.Texto, 1.8f),
                new("Revisor", TipoDeColuna.Texto, 1.6f),
                new("Origem", TipoDeColuna.Texto, 1.5f),
            ]);

        var linhas = atividades.Select(x =>
        {
            var (a, periodo) = x;
            var situacao = periodo.SituacaoNoFim!.Value;
            List<CelulaDoRelatorio> linha =
            [
                Texto(a.Titulo),
                Texto(a.AreaNome),
                Texto(NumeroOuTitulo(a.ProcessoNumero, a.ProcessoTitulo)),
                Texto(interna ? TextosDeSituacao.Status(situacao) : TextosDoAndamento.Da(Andamento.SituacaoDe(situacao))),
                new CelulaDeData(periodo.ConcluidaEm is { } em ? Dia(em, calendario) : null),
            ];
            if (interna)
                linha.AddRange(
                [
                    new CelulaDeDataHora(calendario.ParaLocal(periodo.CriadaEm)),
                    new CelulaDeData(a.DataEntrega),
                    Texto(Lista(a.Responsaveis)),
                    Texto(a.RevisorNome),
                    Texto(a.SolicitacaoAbertaEm is { } aberta ? "Solicitação de " + Data(Dia(aberta, calendario)) : null),
                ]);
            return (IReadOnlyList<CelulaDoRelatorio>)linha;
        }).ToList();

        return new TabelaDoRelatorio(Atividades, colunas, [new GrupoDaTabela(null, linhas)], SemAtividades);
    }

    // ---- Solicitações ----

    private static TabelaDoRelatorio TabelaDeSolicitacoes(
        IReadOnlyList<SolicitacaoLida> solicitacoes, bool interna, string rotuloDaSituacao, DateTime fim,
        ICalendarioDoEscritorio calendario)
    {
        List<ColunaDoRelatorio> colunas =
        [
            new("Aberta em", TipoDeColuna.DataHora, 1.4f),
            new("Solicitante", TipoDeColuna.Texto, 1.8f),
            new("Pedido", TipoDeColuna.Texto, 4),
            new("Urgência", TipoDeColuna.Texto, 1),
            new(rotuloDaSituacao, TipoDeColuna.Texto, 1.6f),
        ];
        if (interna) colunas.Add(new ColunaDoRelatorio("Atividade", TipoDeColuna.Texto, 2.5f));

        var linhas = solicitacoes.Select(s =>
        {
            List<CelulaDoRelatorio> linha =
            [
                new CelulaDeDataHora(calendario.ParaLocal(s.AbertaEm)),
                Texto(s.SolicitanteNome),
                Texto(s.Trecho),
                Texto(TextosDeSolicitacao.Urgencia(s.Urgencia)),
                Texto(interna
                    ? TextosDeSolicitacao.ParaADiretoria(SolicitacaoNoPeriodo.ParaADiretoria(s.TransicoesDaAtividade, s.CanceladaEm, fim))
                    : TextosDeSolicitacao.ParaOCliente(SolicitacaoNoPeriodo.ParaOCliente(s.TransicoesDaAtividade, s.CanceladaEm, fim))),
            ];
            if (interna)
                linha.Add(Texto(SolicitacaoNoPeriodo.AtividadeExistiaNoFim(s.TransicoesDaAtividade, fim) ? s.AtividadeTitulo : null));
            return (IReadOnlyList<CelulaDoRelatorio>)linha;
        }).ToList();

        return new TabelaDoRelatorio(Solicitacoes, colunas, [new GrupoDaTabela(null, linhas)], SemSolicitacoes);
    }

    // ---- Processos e consultas (só interna) ----

    /// <summary>Vínculo vivo hoje e o mais antigo do par criado antes do fim.</summary>
    private static bool VinculoNoPeriodo(VinculoLido? vinculo, DateTime fim) =>
        vinculo is { PoloVivo: not null } && vinculo.MaisAntigoEm < fim;

    private static List<ProcessoLido> ProcessosDaSecao(
        IReadOnlyList<ProcessoLido> processos, IEnumerable<AtividadeLida> atividades, DateTime fim)
    {
        var dasAtividades = atividades.Where(a => a.ProcessoId is not null).Select(a => a.ProcessoId!.Value).ToHashSet();

        return processos
            .Where(x =>
                (VinculoNoPeriodo(x.Vinculo, fim) && x.Status is StatusProcesso.Ativo or StatusProcesso.Suspenso)
                || (dasAtividades.Contains(x.Id) && x.Vinculo is not null && x.Vinculo.MaisAntigoEm < fim))
            .OrderBy(x => x.Titulo, StringComparer.Create(Cultura, ignoreCase: true)).ThenBy(x => x.Id)
            .ToList();
    }

    private static TabelaDoRelatorio TabelaDeProcessos(IReadOnlyList<ProcessoLido> processos, IReadOnlyDictionary<Guid, int> porProcesso)
    {
        ColunaDoRelatorio[] colunas =
        [
            new("Título", TipoDeColuna.Texto, 3),
            new("Número", TipoDeColuna.Texto, 2.4f),
            new("Área", TipoDeColuna.Texto, 1.5f),
            new("Situação atual", TipoDeColuna.Texto, 1.2f),
            new("Polo do cliente", TipoDeColuna.Texto, 1.2f),
            new("Parte contrária", TipoDeColuna.Texto, 2.5f),
            new("Atividades no período", TipoDeColuna.Numero, 1.2f),
        ];

        var linhas = processos.Select(x => (IReadOnlyList<CelulaDoRelatorio>)
        [
            Texto(x.Titulo),
            Texto(TextosDeProcesso.Numero(x.NumeroCnj)),
            Texto(x.AreaNome),
            Texto(TextosDeProcesso.Situacao(x.Status)),
            Texto(x.Vinculo?.PoloVivo is { } polo ? TextosDeProcesso.Polo(polo) : null),
            Texto(x.ParteContraria),
            new CelulaDeNumero(porProcesso.GetValueOrDefault(x.Id)),
        ]).ToList();

        return new TabelaDoRelatorio(Processos, colunas, [new GrupoDaTabela(null, linhas)], SemProcessos);
    }

    private static TabelaDoRelatorio TabelaDeConsultas(
        IReadOnlyList<ProcessoLido> processos, IReadOnlyList<ConsultaLida> consultas, DateTime fim, ICalendarioDoEscritorio calendario)
    {
        ColunaDoRelatorio[] colunas =
        [
            new("Processo", TipoDeColuna.Texto, 2.2f),
            new("Consultado em", TipoDeColuna.DataHora, 1.3f),
            new("Última movimentação no tribunal", TipoDeColuna.Data, 1.3f),
            new("Andamento encontrado", TipoDeColuna.TextoLongo, 5),
            new("Texto escrito por", TipoDeColuna.Texto, 1.5f),
            new("Texto escrito em", TipoDeColuna.DataHora, 1.3f),
        ];

        var linhas = processos.Select(x =>
        {
            var consulta = consultas
                .Where(c => c.ProcessoId == x.Id && c.ConsultadaEm < fim)
                .OrderByDescending(c => c.ConsultadaEm).ThenByDescending(c => c.RegistradaEm).ThenByDescending(c => c.Id)
                .FirstOrDefault();
            var processo = Texto(NumeroOuTitulo(x.NumeroCnj, x.Titulo));

            return consulta is null
                ? (IReadOnlyList<CelulaDoRelatorio>)
                [
                    processo, new CelulaDeDataHora(null), new CelulaDeData(null), new CelulaDeTexto(SemConsulta),
                    new CelulaDeTexto(null), new CelulaDeDataHora(null),
                ]
                :
                [
                    processo,
                    new CelulaDeDataHora(calendario.ParaLocal(consulta.ConsultadaEm)),
                    new CelulaDeData(consulta.UltimaMovimentacaoEm),
                    new CelulaDeTexto(Cortar(consulta.Texto, RelatorioLimites.TextoLongoMaximo)),
                    Texto(consulta.EscritaPor),
                    new CelulaDeDataHora(calendario.ParaLocal(consulta.EscritaEm)),
                ];
        }).ToList();

        return new TabelaDoRelatorio(UltimaConsulta, colunas, [new GrupoDaTabela(null, linhas)], SemProcessos);
    }

    // ---- Eventos (só interna) ----

    /// <summary>
    /// O evento é do cliente: pelo cliente; sem cliente, pelo processo com o vínculo exigido; sem cliente nem processo,
    /// pela atividade do cliente. Prazos e "Outro" não entram.
    /// </summary>
    private static bool EhDoCliente(
        EventoLido evento, Guid clienteId, IReadOnlyDictionary<Guid, VinculoLido?> vinculos, Func<VinculoLido?, bool> vinculoValido)
    {
        if (evento.Tipo is not (TipoEvento.Audiencia or TipoEvento.Reuniao)) return false;
        if (evento.ClienteId is { } cliente) return cliente == clienteId;
        if (evento.ProcessoId is { } processo) return vinculos.TryGetValue(processo, out var vinculo) && vinculoValido(vinculo);
        return evento.AtividadeEhDoCliente;
    }

    private static TabelaDoRelatorio TabelaDeEventos(
        string titulo, IReadOnlyList<EventoLido> eventos, string textoDeVazio, ICalendarioDoEscritorio calendario)
    {
        ColunaDoRelatorio[] colunas =
        [
            new("Data e hora", TipoDeColuna.DataHora, 1.6f),
            new("Tipo", TipoDeColuna.Texto, 1),
            new("Título", TipoDeColuna.Texto, 2.4f),
            new("Local", TipoDeColuna.Texto, 2),
            new("Processo", TipoDeColuna.Texto, 2.2f),
            new("Participantes", TipoDeColuna.Texto, 2.2f),
            new("Atividade", TipoDeColuna.Texto, 2.2f),
        ];

        var linhas = eventos.Select(e => (IReadOnlyList<CelulaDoRelatorio>)
        [
            new CelulaDeDataHora(calendario.ParaLocal(e.InicioEm)),
            Texto(TextosDeAgenda.Tipo(e.Tipo)),
            Texto(e.Titulo),
            Texto(e.Local),
            Texto(NumeroOuTitulo(e.ProcessoNumero, e.ProcessoTitulo)),
            Texto(Lista(e.Participantes)),
            Texto(e.AtividadeTitulo),
        ]).ToList();

        return new TabelaDoRelatorio(titulo, colunas, [new GrupoDaTabela(null, linhas)], textoDeVazio);
    }

    // ---- Apoio ----

    /// <summary>O número CNJ ou, sem número, o título; nulo sem processo.</summary>
    private static string? NumeroOuTitulo(string? numero, string? titulo) =>
        string.IsNullOrWhiteSpace(numero) ? titulo : numero;

    /// <summary>Os nomes por ordem alfabética, separados por vírgula; nulo sem nenhum.</summary>
    private static string? Lista(IReadOnlyList<string> nomes) =>
        nomes.Count == 0 ? null : string.Join(", ", nomes.Order(StringComparer.Create(Cultura, ignoreCase: true)));

    private static CelulaDeTexto Texto(string? valor) => new(Cortar(valor, RelatorioLimites.TextoMaximo));

    /// <summary>Corta no limite da coluna, com "…", sem partir um par substituto.</summary>
    private static string? Cortar(string? valor, int maximo)
    {
        if (valor is null || valor.Length <= maximo) return valor;
        var corte = char.IsHighSurrogate(valor[maximo - 2]) ? maximo - 2 : maximo - 1;
        return valor[..corte] + "…";
    }

    private static DateOnly Dia(DateTime utc, ICalendarioDoEscritorio calendario) =>
        DateOnly.FromDateTime(calendario.ParaLocal(utc));

    private static string Data(DateOnly dia) => dia.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
