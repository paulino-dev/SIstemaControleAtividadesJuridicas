using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Documentos;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Comum;
using AtividadesJuridicas.Infrastructure.Armazenamento;
using AtividadesJuridicas.Infrastructure.Comum;
using AtividadesJuridicas.Infrastructure.Persistencia;
using AtividadesJuridicas.Infrastructure.Persistencia.Interceptores;
using AtividadesJuridicas.Infrastructure.Persistencia.Repositorios;
using AtividadesJuridicas.Infrastructure.Relatorios;
using AtividadesJuridicas.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection servicos,
        Func<IServiceProvider, string> obterStringDeConexao,
        Func<IServiceProvider, string> obterPastaDeArquivos,
        bool criarPastaDeArquivos,
        string fusoDoEscritorio = "America/Sao_Paulo",
        DiasUteis? diasUteis = null)
    {
        servicos.AddScoped<CarimbosInterceptor>();
        servicos.AddScoped<AuditoriaInterceptor>();

        servicos.AddDbContext<AppDbContext>((sp, opcoes) => opcoes
            .UseNpgsql(obterStringDeConexao(sp))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(
                sp.GetRequiredService<CarimbosInterceptor>(),
                sp.GetRequiredService<AuditoriaInterceptor>()));

        servicos.AddSingleton<IRelogio, RelogioDoSistema>();
        servicos.AddSingleton<IHasherDeSenha, HasherDeSenhaPbkdf2>();
        servicos.AddSingleton<ICalendarioDoEscritorio>(sp => new CalendarioDoEscritorio(
            TimeZoneInfo.FindSystemTimeZoneById(fusoDoEscritorio), sp.GetRequiredService<IRelogio>()));
        // Sem a lista da configuração, valem só os feriados nacionais.
        servicos.AddSingleton(diasUteis ?? new DiasUteis(null));
        servicos.AddScoped<IAuditoria, RegistradorDeAuditoria>();
        servicos.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
        servicos.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        servicos.AddScoped<IPerfilRepositorio, PerfilRepositorio>();
        servicos.AddScoped<IClientesDaIdentidade, ClientesDaIdentidade>();
        servicos.AddScoped<IAcessoInicialDePerfil, AcessoInicialDePerfil>();
        servicos.AddScoped<IAreaAtuacaoRepositorio, AreaAtuacaoRepositorio>();
        servicos.AddScoped<IClienteRepositorio, ClienteRepositorio>();
        servicos.AddScoped<IProcessoRepositorio, ProcessoRepositorio>();
        servicos.AddScoped<IProcessoConsultaRepositorio, ProcessoConsultaRepositorio>();
        servicos.AddScoped<IDocumentoRepositorio, DocumentoRepositorio>();
        servicos.AddScoped<IAtividadeRepositorio, AtividadeRepositorio>();
        servicos.AddScoped<ISolicitacaoRepositorio, SolicitacaoRepositorio>();
        servicos.AddScoped<IComentarioRepositorio, ComentarioRepositorio>();
        servicos.AddScoped<IEventoRepositorio, EventoRepositorio>();
        servicos.AddScoped<IAtividadesDoProcesso, AtividadesDoProcesso>();
        servicos.AddScoped<IPendenciasDoUsuario, ContadorDePendencias>();
        servicos.AddScoped<IResponsaveisDeAtividade, ResponsaveisDeAtividade>();
        servicos.AddScoped<ILembretesDePrazo, LembretesDePrazo>();
        servicos.AddScoped<IConsultaDeAuditoria, ConsultaDeAuditoria>();
        servicos.AddScoped<Application.Relatorios.Cliente.IDadosDoRelatorioDoCliente, LeituraDoRelatorioDoCliente>();
        servicos.AddScoped<SemeadorInicial>();

        // Os geradores não guardam estado: um só serve todas as requisições.
        servicos.AddSingleton<IGeradorDeRelatorio, GeradorDeRelatorio>();

        // O tipo concreto também é registrado para a aplicação poder conferir a pasta ao iniciar.
        servicos.AddSingleton(sp => new ArmazenamentoEmDisco(
            obterPastaDeArquivos(sp), sp.GetRequiredService<IRelogio>(), criarPastaDeArquivos));
        servicos.AddSingleton<IArmazenamentoDeArquivos>(sp => sp.GetRequiredService<ArmazenamentoEmDisco>());

        return servicos;
    }
}
