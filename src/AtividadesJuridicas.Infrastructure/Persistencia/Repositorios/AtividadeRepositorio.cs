using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Atividades;
using Microsoft.EntityFrameworkCore;

namespace AtividadesJuridicas.Infrastructure.Persistencia.Repositorios;

public sealed class AtividadeRepositorio(AppDbContext db) : IAtividadeRepositorio
{
    public Task<Atividade?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        db.Atividades.Include(a => a.Responsaveis).Include(a => a.Historico).FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<ClienteAtualDaAtividade?> ObterClienteAtualAsync(Guid atividadeId, CancellationToken ct) =>
        db.Atividades.AsNoTracking().Where(a => a.Id == atividadeId)
            .Select(a => new ClienteAtualDaAtividade(a.ClienteId)).FirstOrDefaultAsync(ct);

    public async Task<Pagina<AtividadeResumo>> ListarAsync(
        FiltroDeAtividades filtro, int pagina, int tamanho, CancellationToken ct)
    {
        var consulta = Filtrar(db.Atividades.AsNoTracking(), filtro);

        var total = await consulta.CountAsync(ct);
        var atividades = await consulta
            .OrderBy(a => a.DataEntrega == null).ThenBy(a => a.DataEntrega)
            .ThenByDescending(a => a.CriadoEm).ThenByDescending(a => a.Id)
            .Skip((pagina - 1) * tamanho).Take(tamanho)
            .Include(a => a.Responsaveis)
            .ToListAsync(ct);

        // Registros excluídos logicamente continuam identificados pelo nome nas atividades que os citam.
        var idsDeClientes = atividades.Where(a => a.ClienteId != null).Select(a => a.ClienteId!.Value).Distinct().ToList();
        var idsDeProcessos = atividades.Where(a => a.ProcessoId != null).Select(a => a.ProcessoId!.Value).Distinct().ToList();
        var idsDeAreas = atividades.Where(a => a.AreaAtuacaoId != null).Select(a => a.AreaAtuacaoId!.Value).Distinct().ToList();
        var idsDeUsuarios = atividades
            .SelectMany(a => a.Responsaveis.Select(r => r.UsuarioId).Concat(a.RevisorId is { } r ? [r] : []))
            .Distinct().ToList();

        var clientes = await db.Clientes.IgnoreQueryFilters().AsNoTracking()
            .Where(c => idsDeClientes.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome, ct);
        var processos = await db.Processos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => idsDeProcessos.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Titulo, ct);
        var areas = await db.AreasAtuacao.IgnoreQueryFilters().AsNoTracking()
            .Where(x => idsDeAreas.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Nome, ct);
        var usuarios = await db.Usuarios.IgnoreQueryFilters().AsNoTracking()
            .Where(u => idsDeUsuarios.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Nome, ct);

        static string? Nome(Dictionary<Guid, string> nomes, Guid? id) =>
            id is { } x && nomes.TryGetValue(x, out var nome) ? nome : null;

        var itens = atividades.Select(a => new AtividadeResumo(
            a.Id, a.Titulo, a.Status, a.DataEntrega, a.EstaAtrasada(filtro.Hoje),
            Nome(clientes, a.ClienteId), Nome(processos, a.ProcessoId), Nome(areas, a.AreaAtuacaoId),
            [.. a.Responsaveis.Select(r => Nome(usuarios, r.UsuarioId) ?? string.Empty)
                .Order(StringComparer.CurrentCultureIgnoreCase)],
            Nome(usuarios, a.RevisorId), a.Complexidade, a.MostraUrgente)).ToList();

        return new Pagina<AtividadeResumo>(itens, total, pagina, tamanho);
    }

    public async Task<IReadOnlyList<int>> ContarPorFiltrosAsync(IReadOnlyList<FiltroDeAtividades> filtros, CancellationToken ct)
    {
        // Uma contagem por filtro, em sequência (o contexto não aceita consultas simultâneas), cada uma pelo mesmo
        // Filtrar da lista.
        var numeros = new List<int>(filtros.Count);
        foreach (var filtro in filtros)
            numeros.Add(await Filtrar(db.Atividades.AsNoTracking(), filtro).CountAsync(ct));
        return numeros;
    }

    /// <summary>
    /// Todos os filtros da lista sobre uma consulta, num lugar só: a lista e a contagem dos quadros partem daqui, e por
    /// isso o número de um quadro é o total da lista do seu link. Pelas entidades mapeadas: a atividade excluída e a
    /// entrada de responsável excluída ficam de fora pelo filtro de exclusão lógica.
    /// </summary>
    private static IQueryable<Atividade> Filtrar(IQueryable<Atividade> consulta, FiltroDeAtividades filtro)
    {
        if (filtro.MinhasDe is { } minhasDe) consulta = DasMinhas(consulta, minhasDe);
        if (filtro.Status is { } status) consulta = consulta.Where(a => a.Status == status);
        if (filtro.ResponsavelId is { } responsavelId) consulta = DoResponsavel(consulta, responsavelId);
        if (filtro.RevisorId is { } revisorId) consulta = consulta.Where(a => a.RevisorId == revisorId);
        if (filtro.ClienteId is { } clienteId) consulta = consulta.Where(a => a.ClienteId == clienteId);
        if (filtro.ProcessoId is { } processoId) consulta = consulta.Where(a => a.ProcessoId == processoId);
        if (filtro.Prazo == PrazoDoFiltro.Atrasadas) consulta = SoAtrasadas(consulta, filtro.Hoje);
        if (filtro.Prazo == PrazoDoFiltro.Hoje) consulta = SoVenceHoje(consulta, filtro.Hoje);
        if (filtro.Grupo is { } grupo) consulta = DoGrupo(consulta, grupo);
        if (filtro.SomenteUrgentes) consulta = consulta.Where(a => a.Urgente);

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            // % e _ digitados pelo usuário são texto, não curingas.
            var padrao = "%" + filtro.Busca.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            consulta = consulta.Where(a => EF.Functions.ILike(EF.Functions.Unaccent(a.Titulo), EF.Functions.Unaccent(padrao), "\\"));
        }

        return consulta;
    }

    public async Task<ContagemDeAtividades> ContarAsync(Guid? responsavelId, Guid? minhasDe, DateOnly hoje, CancellationToken ct)
    {
        // Só o escopo de acesso, nenhum filtro da tela. Pelas entidades mapeadas: a atividade excluída e a entrada de
        // responsável excluída ficam de fora pelo filtro de exclusão lógica, como na listagem.
        var noEscopo = db.Atividades.AsNoTracking();
        if (responsavelId is { } id) noEscopo = DoResponsavel(noEscopo, id);
        if (minhasDe is { } minhas) noEscopo = DasMinhas(noEscopo, minhas);

        return new ContagemDeAtividades(await noEscopo.CountAsync(ct), await SoAtrasadas(noEscopo, hoje).CountAsync(ct));
    }

    public async Task<IReadOnlyList<AtividadeNoCalendario>> ListarDoCalendarioAsync(
        FiltroDoCalendario filtro, CancellationToken ct)
    {
        // Pelas entidades mapeadas: a atividade excluída e a entrada de responsável excluída ficam de fora pelo filtro
        // de exclusão lógica. A atividade sem data não passa pela comparação de datas.
        var consulta = db.Atividades.AsNoTracking()
            .Where(a => a.DataEntrega >= filtro.De && a.DataEntrega < filtro.Ate);

        if (!filtro.IncluirEncerradasESuspensas) consulta = SoEmAberto(consulta);
        if (filtro.AreaAtuacaoId is { } areaId) consulta = consulta.Where(a => a.AreaAtuacaoId == areaId);
        if (filtro.SemArea) consulta = consulta.Where(a => a.AreaAtuacaoId == null);
        if (filtro.SomenteResponsavel is { } responsavelId) consulta = DoResponsavel(consulta, responsavelId);

        if (filtro.PessoaIds is { } pessoas)
        {
            var ids = pessoas.ToList();
            var semResponsavel = filtro.SemResponsavel;
            consulta = consulta.Where(a =>
                a.Responsaveis.Any(r => ids.Contains(r.UsuarioId))
                || (a.RevisorId != null && ids.Contains(a.RevisorId.Value))
                || (semResponsavel && !a.Responsaveis.Any()));
        }

        var atividades = await consulta.Include(a => a.Responsaveis).ToListAsync(ct);

        // Registros excluídos logicamente continuam identificados pelo nome nas atividades que os citam.
        var idsDeClientes = atividades.Where(a => a.ClienteId != null).Select(a => a.ClienteId!.Value).Distinct().ToList();
        var idsDeAreas = atividades.Where(a => a.AreaAtuacaoId != null).Select(a => a.AreaAtuacaoId!.Value).Distinct().ToList();
        var idsDeUsuarios = atividades
            .SelectMany(a => a.Responsaveis.Select(r => r.UsuarioId).Concat(a.RevisorId is { } r ? [r] : []))
            .Distinct().ToList();

        var clientes = await db.Clientes.IgnoreQueryFilters().AsNoTracking()
            .Where(c => idsDeClientes.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome, ct);
        var areas = await db.AreasAtuacao.IgnoreQueryFilters().AsNoTracking()
            .Where(x => idsDeAreas.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Nome, ct);
        var usuarios = await db.Usuarios.IgnoreQueryFilters().AsNoTracking()
            .Where(u => idsDeUsuarios.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Nome, ct);

        static string? Nome(Dictionary<Guid, string> nomes, Guid? id) =>
            id is { } x && nomes.TryGetValue(x, out var nome) ? nome : null;

        // Entre as pessoas filtradas, a atividade só aparece como revisão: alguma é a revisora e nenhuma é responsável.
        bool SomenteRevisao(Atividade a) =>
            filtro.PessoaIds is { } pessoas && a.RevisorId is { } revisor && pessoas.Contains(revisor)
            && !a.Responsaveis.Any(r => pessoas.Contains(r.UsuarioId));

        return [.. atividades.Select(a => new AtividadeNoCalendario(
            a.Id, a.Titulo, a.Status, a.DataEntrega!.Value, a.EstaAtrasada(filtro.Hoje), SomenteRevisao(a),
            Nome(clientes, a.ClienteId), Nome(areas, a.AreaAtuacaoId),
            [.. a.Responsaveis.Select(r => Nome(usuarios, r.UsuarioId) ?? string.Empty)
                .Order(StringComparer.CurrentCultureIgnoreCase)],
            Nome(usuarios, a.RevisorId)))];
    }

    // A mesma regra na listagem e na contagem: o filtro "só atrasadas" e o contador de atrasadas contam igual.
    private static IQueryable<Atividade> DoResponsavel(IQueryable<Atividade> consulta, Guid responsavelId) =>
        consulta.Where(a => a.Responsaveis.Any(r => r.UsuarioId == responsavelId));

    /// <summary>O "Minhas" de um diretor: responsável, revisor, ou a atividade sem nenhum responsável vivo.</summary>
    private static IQueryable<Atividade> DasMinhas(IQueryable<Atividade> consulta, Guid usuarioId) =>
        consulta.Where(a => a.Responsaveis.Any(r => r.UsuarioId == usuarioId) || a.RevisorId == usuarioId || !a.Responsaveis.Any());

    private static IQueryable<Atividade> SoAtrasadas(IQueryable<Atividade> consulta, DateOnly hoje) =>
        SoEmAberto(consulta).Where(a => a.DataEntrega < hoje);

    /// <summary>A mesma regra de <see cref="Atividade.VenceHoje"/>, traduzível pelo EF.</summary>
    private static IQueryable<Atividade> SoVenceHoje(IQueryable<Atividade> consulta, DateOnly hoje) =>
        SoEmAberto(consulta).Where(a => a.DataEntrega == hoje);

    private static IQueryable<Atividade> SoEmAberto(IQueryable<Atividade> consulta) =>
        consulta.Where(a => SituacoesDaAtividade.EmAberto.Contains(a.Status));

    private static IQueryable<Atividade> DoGrupo(IQueryable<Atividade> consulta, GrupoDeSituacao grupo)
    {
        var situacoes = SituacoesDaAtividade.Do(grupo);
        return consulta.Where(a => situacoes.Contains(a.Status));
    }

    public async Task<IReadOnlyList<AtividadeRealizada>> ListarRealizadasAsync(
        Guid responsavelId, DateTime deUtc, DateTime ateUtc, CancellationToken ct)
    {
        // Pelas entidades mapeadas: o filtro de exclusão lógica vale para a atividade e para a entrada do responsável.
        var atividades = await db.Atividades.AsNoTracking()
            .Where(a => a.Status == StatusAtividade.Concluida && a.ConcluidaEm >= deUtc && a.ConcluidaEm < ateUtc
                        && a.Responsaveis.Any(r => r.UsuarioId == responsavelId))
            .OrderBy(a => a.ConcluidaEm).ThenBy(a => a.Id)
            .Select(a => new
            {
                a.Id, a.Titulo, a.Complexidade, a.ConcluidaEm, a.ClienteId, a.ProcessoId, a.AreaAtuacaoId, a.DataEntrega,
                // A parte deste responsável, não a de quem concluiu por último.
                ParteConcluidaEm = a.Responsaveis.Where(r => r.UsuarioId == responsavelId).Select(r => r.ConcluidoEm).FirstOrDefault(),
            })
            .ToListAsync(ct);

        // Cliente, processo e área excluídos logicamente continuam identificados pelo nome.
        var idsDeClientes = atividades.Where(a => a.ClienteId != null).Select(a => a.ClienteId!.Value).Distinct().ToList();
        var clientes = await db.Clientes.IgnoreQueryFilters().AsNoTracking()
            .Where(c => idsDeClientes.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome, ct);

        var idsDeProcessos = atividades.Where(a => a.ProcessoId != null).Select(a => a.ProcessoId!.Value).Distinct().ToList();
        var processos = await db.Processos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => idsDeProcessos.Contains(p.Id)).Select(p => new { p.Id, p.Titulo, p.NumeroCnj })
            .ToDictionaryAsync(p => p.Id, ct);

        var idsDeAreas = atividades.Where(a => a.AreaAtuacaoId != null).Select(a => a.AreaAtuacaoId!.Value).Distinct().ToList();
        var areas = await db.AreasAtuacao.IgnoreQueryFilters().AsNoTracking()
            .Where(x => idsDeAreas.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Nome, ct);

        return [.. atividades.Select(a =>
        {
            var processo = a.ProcessoId is { } processoId && processos.TryGetValue(processoId, out var p) ? p : null;
            return new AtividadeRealizada(
                a.Id, a.Titulo, a.Complexidade, a.ConcluidaEm!.Value,
                a.ClienteId is { } clienteId && clientes.TryGetValue(clienteId, out var nome) ? nome : null,
                processo?.NumeroCnj?.Formatado,
                processo?.Titulo,
                a.AreaAtuacaoId is { } areaId && areas.TryGetValue(areaId, out var area) ? area : null,
                a.DataEntrega,
                a.ParteConcluidaEm);
        })];
    }

    public Task<DateTime?> ObterPrimeiraConclusaoAsync(Guid responsavelId, CancellationToken ct) =>
        db.Atividades.AsNoTracking()
            .Where(a => a.Status == StatusAtividade.Concluida && a.Responsaveis.Any(r => r.UsuarioId == responsavelId))
            .MinAsync(a => a.ConcluidaEm, ct);

    public async Task<AndamentoDoCliente> ListarAndamentoAsync(
        Guid clienteId, SituacaoDoAndamento? situacao, int pagina, int tamanho, CancellationToken ct)
    {
        // Só as atividades vivas do cliente: a avulsa não tem cliente, e a excluída sai pelo filtro de exclusão lógica.
        var doCliente = db.Atividades.AsNoTracking().Where(a => a.ClienteId == clienteId);

        // Os totais são do cliente, não do filtro.
        var naoEncerradas = doCliente.Where(a => SituacoesDaAtividade.NaoEncerradas.Contains(a.Status));
        var concluidas = await doCliente.CountAsync(a => a.Status == StatusAtividade.Concluida, ct);
        var canceladas = await doCliente.CountAsync(a => a.Status == StatusAtividade.Cancelada, ct);
        var emAndamento = await naoEncerradas.CountAsync(ct);

        var (consulta, total) = situacao switch
        {
            SituacaoDoAndamento.Concluida => (doCliente.Where(a => a.Status == StatusAtividade.Concluida), concluidas),
            SituacaoDoAndamento.Cancelada => (doCliente.Where(a => a.Status == StatusAtividade.Cancelada), canceladas),
            SituacaoDoAndamento.EmAndamento => (naoEncerradas, emAndamento),
            _ => (doCliente, emAndamento + concluidas + canceladas),
        };

        // Em andamento primeiro, depois as concluídas e, por último, as canceladas.
        var linhas = await consulta
            .OrderBy(a => a.Status == StatusAtividade.Concluida ? 1 : a.Status == StatusAtividade.Cancelada ? 2 : 0)
            .ThenByDescending(a => a.Status == StatusAtividade.Concluida ? a.ConcluidaEm : (DateTime?)a.CriadoEm)
            .ThenByDescending(a => a.Id)
            .Skip((pagina - 1) * tamanho).Take(tamanho)
            .Select(a => new { a.Titulo, a.Status, a.ConcluidaEm, a.ProcessoId, a.AreaAtuacaoId })
            .ToListAsync(ct);

        // Área e processo excluídos logicamente continuam identificados, como nas outras listagens.
        var idsDeProcessos = linhas.Where(a => a.ProcessoId != null).Select(a => a.ProcessoId!.Value).Distinct().ToList();
        var idsDeAreas = linhas.Where(a => a.AreaAtuacaoId != null).Select(a => a.AreaAtuacaoId!.Value).Distinct().ToList();

        var areas = await db.AreasAtuacao.IgnoreQueryFilters().AsNoTracking()
            .Where(x => idsDeAreas.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Nome, ct);
        // O número CNJ é objeto de valor: o formato vem depois de materializar.
        var processos = (await db.Processos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => idsDeProcessos.Contains(p.Id)).Select(p => new { p.Id, p.NumeroCnj, p.Titulo }).ToListAsync(ct))
            .ToDictionary(p => p.Id, p => p.NumeroCnj?.Formatado ?? p.Titulo);

        static string? Nome(Dictionary<Guid, string> nomes, Guid? id) =>
            id is { } x && nomes.TryGetValue(x, out var nome) ? nome : null;

        var itens = linhas.Select(a =>
        {
            var situacaoDaLinha = Andamento.SituacaoDe(a.Status);
            return new AtividadeDoAndamento(
                a.Titulo, Nome(areas, a.AreaAtuacaoId), Nome(processos, a.ProcessoId), situacaoDaLinha,
                situacaoDaLinha == SituacaoDoAndamento.Concluida ? a.ConcluidaEm : null);
        }).ToList();

        return new AndamentoDoCliente(
            new Pagina<AtividadeDoAndamento>(itens, total, pagina, tamanho), emAndamento, concluidas, canceladas);
    }

    public void Adicionar(Atividade atividade) => db.Atividades.Add(atividade);

    public void Remover(Atividade atividade) => db.Atividades.Remove(atividade);
}
