using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AtividadesJuridicas.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class UrgenciaDaAtividade : Migration
    {
        /// <summary>
        /// Carga da marca: as atividades vivas e não encerradas (nem concluída, 6, nem cancelada, 9) que nasceram de
        /// solicitação de urgência Alta (3) já nascem urgentes. Pública para o teste rodar o mesmo SQL.
        /// </summary>
        public const string SqlDaCarga = """
            UPDATE atividades a SET urgente = true
            FROM solicitacoes_do_cliente s
            WHERE a.solicitacao_id = s.id AND s.urgencia = 3
              AND a.status NOT IN (6, 9) AND a.excluido_em IS NULL
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "urgente",
                table: "atividades",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(SqlDaCarga);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "urgente",
                table: "atividades");
        }
    }
}
