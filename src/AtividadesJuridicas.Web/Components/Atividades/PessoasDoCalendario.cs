using AtividadesJuridicas.Web.Infra;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>
/// O filtro de pessoas do calendário, em edição ou aplicado (imutável). <paramref name="Todas"/> é um estado próprio:
/// não filtra por pessoa e inclui as sem responsável e as pessoas criadas depois; nele, as caixas aparecem todas
/// marcadas. Fora dele, <paramref name="Marcadas"/> e <paramref name="SemResponsavel"/> são a seleção explícita.
/// </summary>
public sealed record PessoasDoCalendario(bool Todas, IReadOnlySet<Guid> Marcadas, bool SemResponsavel)
{
    /// <summary>Só o próprio usuário, sem "Sem responsável".</summary>
    public static PessoasDoCalendario Minhas(Guid eu) => new(false, new HashSet<Guid> { eu }, false);

    public static PessoasDoCalendario TodasAsPessoas { get; } = new(true, new HashSet<Guid>(), false);

    /// <summary>A caixa da pessoa aparece marcada: em "Todas", sempre.</summary>
    public bool EstaMarcada(Guid id) => Todas || Marcadas.Contains(id);

    /// <summary>A caixa "Sem responsável" aparece marcada: em "Todas", sempre.</summary>
    public bool SemResponsavelMarcado => Todas || SemResponsavel;

    /// <summary>É exatamente "Minhas": só o próprio usuário, sem "Sem responsável".</summary>
    public bool EhMinhas(Guid eu) => !Todas && !SemResponsavel && Marcadas.Count == 1 && Marcadas.Contains(eu);

    /// <summary>Nenhuma caixa marcada: não é um filtro válido.</summary>
    public bool Vazia => !Todas && Marcadas.Count == 0 && !SemResponsavel;

    /// <summary>
    /// Marca ou desmarca uma pessoa. Desmarcar em "Todas" sai de "Todas" e fica com as outras pessoas de
    /// <paramref name="todas"/> e com "Sem responsável".
    /// </summary>
    public PessoasDoCalendario Marcar(Guid id, bool marcada, IReadOnlyCollection<Guid> todas)
    {
        if (Todas)
            return marcada ? this : new(false, todas.Where(p => p != id).ToHashSet(), true);

        var marcadas = Marcadas.ToHashSet();
        if (marcada) marcadas.Add(id);
        else marcadas.Remove(id);
        return this with { Marcadas = marcadas };
    }

    /// <summary>Marca ou desmarca "Sem responsável". Desmarcar em "Todas" sai de "Todas" com todas as pessoas.</summary>
    public PessoasDoCalendario MarcarSemResponsavel(bool marcada, IReadOnlyCollection<Guid> todas)
    {
        if (Todas)
            return marcada ? this : new(false, todas.ToHashSet(), false);
        return this with { SemResponsavel = marcada };
    }

    /// <summary>O que vai na consulta: nulo em "Todas"; senão as pessoas marcadas (pode ser vazia).</summary>
    public IReadOnlyList<Guid>? ParaConsulta => Todas ? null : [.. Marcadas];

    /// <summary>
    /// A parte de pessoas do resumo do filtro: "Todas", "Minhas", o nome da pessoa, "Sem responsável", "Todas menos
    /// &lt;nome&gt;" ou "N pessoas" (com " e sem responsável"). <paramref name="nomes"/>: as pessoas da lista do painel.
    /// </summary>
    public string Resumo(Guid eu, IReadOnlyDictionary<Guid, string> nomes)
    {
        if (Todas) return "Todas";
        if (EhMinhas(eu)) return "Minhas";
        if (!SemResponsavel && Marcadas.Count == 1 && nomes.TryGetValue(Marcadas.First(), out var nome)) return nome;
        if (Marcadas.Count == 0 && SemResponsavel) return "Sem responsável";

        var deFora = nomes.Keys.Where(id => !Marcadas.Contains(id)).ToList();
        if (SemResponsavel && nomes.Count > 1 && deFora.Count == 1 && Marcadas.All(nomes.ContainsKey))
            return $"Todas menos {nomes[deFora[0]]}";

        var quantas = Contagem.De(Marcadas.Count, "pessoa", "pessoas");
        return SemResponsavel ? $"{quantas} e sem responsável" : quantas;
    }
}
