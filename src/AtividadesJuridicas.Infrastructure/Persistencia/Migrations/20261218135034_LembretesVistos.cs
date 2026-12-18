using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AtividadesJuridicas.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class LembretesVistos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lembretes_vistos",
                columns: table => new
                {
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dia = table.Column<DateOnly>(type: "date", nullable: false),
                    atividade_id = table.Column<Guid>(type: "uuid", nullable: false),
                    data_entrega = table.Column<DateOnly>(type: "date", nullable: false),
                    ordem_situacao = table.Column<int>(type: "integer", nullable: false),
                    visto_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lembretes_vistos", x => new { x.usuario_id, x.dia, x.atividade_id, x.data_entrega, x.ordem_situacao });
                    table.ForeignKey(
                        name: "fk_lembretes_vistos_atividades_atividade_id",
                        column: x => x.atividade_id,
                        principalTable: "atividades",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lembretes_vistos_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_lembretes_vistos_atividade_id",
                table: "lembretes_vistos",
                column: "atividade_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lembretes_vistos");
        }
    }
}
