using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AtividadesJuridicas.Infrastructure.Persistencia.Configuracoes;

public sealed class LembreteVistoConfiguracao : IEntityTypeConfiguration<LembreteVisto>
{
    public void Configure(EntityTypeBuilder<LembreteVisto> b)
    {
        b.ToTable("lembretes_vistos");

        // Usuário e dia primeiro: a chave também serve à consulta dos lembretes do dia.
        b.HasKey(l => new { l.UsuarioId, l.Dia, l.AtividadeId, l.DataEntrega, l.OrdemSituacao });

        b.HasOne<Usuario>().WithMany().HasForeignKey(l => l.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Atividade>().WithMany().HasForeignKey(l => l.AtividadeId).OnDelete(DeleteBehavior.Restrict);
    }
}
