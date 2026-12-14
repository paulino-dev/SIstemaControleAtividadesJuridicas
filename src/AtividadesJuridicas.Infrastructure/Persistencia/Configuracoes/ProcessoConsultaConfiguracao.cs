using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AtividadesJuridicas.Infrastructure.Persistencia.Configuracoes;

/// <summary>
/// A consulta não é filha do agregado Processo: sem navegação a partir dele, registrar ou corrigir uma consulta não
/// grava a linha do processo.
/// </summary>
public sealed class ProcessoConsultaConfiguracao : IEntityTypeConfiguration<ProcessoConsulta>
{
    public void Configure(EntityTypeBuilder<ProcessoConsulta> b)
    {
        b.ToTable("processos_consultas");
        b.Property(c => c.Texto).HasMaxLength(ProcessoConsulta.TamanhoMaximoTexto).IsRequired();
        // xmin é coluna de sistema do PostgreSQL: não cria coluna, só dá o token de concorrência.
        b.Property(c => c.Versao).HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();

        b.HasOne<Processo>().WithMany().HasForeignKey(c => c.ProcessoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(c => c.AutorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(c => c.VersaoEscritaPor).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(c => new { c.ProcessoId, c.ConsultadaEm });

        // As versões só são acrescentadas pela correção; o banco não as apaga em cascata.
        b.HasMany(c => c.VersoesAnteriores).WithOne().HasForeignKey(v => v.ConsultaId).OnDelete(DeleteBehavior.Restrict);
        b.Navigation(c => c.VersoesAnteriores).HasField("_versoesAnteriores").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class ProcessoConsultaVersaoConfiguracao : IEntityTypeConfiguration<ProcessoConsultaVersao>
{
    public void Configure(EntityTypeBuilder<ProcessoConsultaVersao> b)
    {
        b.ToTable("processos_consultas_versoes");
        b.Property(v => v.Texto).HasMaxLength(ProcessoConsulta.TamanhoMaximoTexto).IsRequired();

        b.HasOne<Usuario>().WithMany().HasForeignKey(v => v.EscritaPor).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(v => new { v.ConsultaId, v.Numero }).IsUnique();
    }
}
