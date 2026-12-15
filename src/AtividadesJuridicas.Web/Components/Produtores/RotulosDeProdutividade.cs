using System.Globalization;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Web.Infra;

namespace AtividadesJuridicas.Web.Components.Produtores;

/// <summary>Os textos em português e o cálculo de mês que o painel de produtividade mostra.</summary>
public static class RotulosDeProdutividade
{
    /// <summary>Um mês é representado pelo seu primeiro dia.</summary>
    public static DateOnly MesDe(DateOnly dia) => new(dia.Year, dia.Month, 1);

    /// <summary>O mês em que o instante cai, no fuso do escritório.</summary>
    public static DateOnly MesDe(FusoDoEscritorio fuso, DateTime utc) => MesDe(DateOnly.FromDateTime(fuso.ParaLocal(utc)));

    /// <summary>
    /// Do mês de <paramref name="hoje"/> para trás, mês a mês, até o de <paramref name="maisAntigo"/>. A lista sempre
    /// traz o mês corrente e nunca um mês futuro.
    /// </summary>
    public static IReadOnlyList<DateOnly> Lista(DateOnly hoje, DateOnly maisAntigo)
    {
        var limite = MesDe(maisAntigo);
        var meses = new List<DateOnly>();
        for (var mes = MesDe(hoje); meses.Count == 0 || mes >= limite; mes = mes.AddMonths(-1)) meses.Add(mes);
        return meses;
    }

    /// <summary>O mês inteiro, do primeiro instante dele ao primeiro do mês seguinte, em UTC.</summary>
    public static (DateTime DeUtc, DateTime AteUtc) Intervalo(FusoDoEscritorio fuso, DateOnly mes)
    {
        var primeiroDia = MesDe(mes);
        return (fuso.InicioDoDiaEmUtc(primeiroDia), fuso.InicioDoDiaEmUtc(primeiroDia.AddMonths(1)));
    }

    /// <summary>"outubro/2026", com algarismos e calendário fixos, qualquer que seja a cultura da conexão.</summary>
    public static string Mes(DateOnly mes) => TextosDeProdutividade.Mes(mes);

    /// <summary>"2026-10": o valor da opção no seletor.</summary>
    public static string Chave(DateOnly mes) => mes.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    /// <summary>Lê de volta uma chave escrita por <see cref="Chave"/>.</summary>
    public static bool TentarLer(string? chave, out DateOnly mes) =>
        DateOnly.TryParseExact(chave, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out mes);

    /// <summary>
    /// O mês mais antigo que o endereço aceita: janeiro de 2000, o mesmo piso de ano dos eventos
    /// (<c>Evento.AnoMinimoDeInicio</c>). Abaixo dele, o seletor teria milhares de meses, e o ano 1 nem cabe na lista.
    /// </summary>
    public static readonly DateOnly PrimeiroMesDoEndereco = ProdutividadeOpcoes.PrimeiroMes;

    /// <summary>
    /// Lê o mês de um endereço (<c>?mes=AAAA-MM</c>): o que <see cref="TentarLer"/> aceita, com dois algarismos no mês,
    /// a partir de <see cref="PrimeiroMesDoEndereco"/>. Não olha o mês futuro: isso é com quem usa.
    /// </summary>
    public static bool TentarLerDoEndereco(string? chave, out DateOnly mes)
    {
        if (chave is { Length: 7 } && TentarLer(chave, out var lido) && lido >= PrimeiroMesDoEndereco)
        {
            mes = MesDe(lido);
            return true;
        }

        mes = default;
        return false;
    }

    /// <summary>
    /// O mês do endereço da tela do produtor: vale o que <see cref="TentarLerDoEndereco"/> aceita, até o mês de
    /// <paramref name="hoje"/>. Ausente, estranho, anterior a 2000 ou futuro, vale o mês corrente.
    /// </summary>
    public static DateOnly MesDoEndereco(string? chave, DateOnly hoje)
    {
        var corrente = MesDe(hoje);
        return TentarLerDoEndereco(chave, out var mes) && mes <= corrente ? mes : corrente;
    }

    /// <summary>"Advogados · OAB AL 00001" ou "Produção · sem OAB": o perfil e a OAB do produtor.</summary>
    public static string Identificacao(string perfilNome, string? numeroOab) =>
        string.IsNullOrWhiteSpace(numeroOab) ? $"{perfilNome} · sem OAB" : $"{perfilNome} · OAB {numeroOab.Trim()}";

    /// <summary>A linha de contexto do cabeçalho da tela do produtor: a identificação e a situação.</summary>
    public static string Contexto(string perfilNome, string? numeroOab, bool ativo) =>
        $"{Identificacao(perfilNome, numeroOab)} · {(ativo ? "Ativo" : "Inativo")}";

    /// <summary>A tela do produtor, com o mês no endereço quando houver.</summary>
    public static string EnderecoDoProdutor(Guid produtorId, DateOnly? mes) =>
        mes is { } m ? $"/produtores/{produtorId}?mes={Chave(m)}" : $"/produtores/{produtorId}";

    /// <summary>O download do relatório do mês: <c>/relatorios/produtividade/{id}?mes=2026-11&amp;formato=pdf</c>.</summary>
    public static string EnderecoDeExportacao(Guid produtorId, DateOnly mes, FormatoDeRelatorio formato) =>
        $"{RelatoriosEndpoints.Prefixo}/produtividade/{produtorId}?mes={Chave(mes)}&formato={formato.Chave()}";

    /// <summary>"Complexidade 2": o cabeçalho da coluna de totais.</summary>
    public static string Coluna(int complexidade) => TextosDeProdutividade.Coluna(complexidade);

    /// <summary>"Complexidade 2 (5)": o título do bloco, com a quantidade.</summary>
    public static string Grupo(GrupoDeComplexidade grupo) =>
        $"{Coluna(grupo.Complexidade)} ({grupo.Total.ToString(CultureInfo.InvariantCulture)})";
}
