using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AtividadesJuridicas.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class ConsultasDoProcesso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "processos_consultas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    processo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    autor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    registrada_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    consultada_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ultima_movimentacao_em = table.Column<DateOnly>(type: "date", nullable: true),
                    texto = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    numero_da_versao = table.Column<int>(type: "integer", nullable: false),
                    versao_escrita_por = table.Column<Guid>(type: "uuid", nullable: false),
                    versao_escrita_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    criado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    atualizado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    excluido_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    excluido_por = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_processos_consultas", x => x.id);
                    table.ForeignKey(
                        name: "fk_processos_consultas_processos_processo_id",
                        column: x => x.processo_id,
                        principalTable: "processos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_processos_consultas_usuarios_autor_id",
                        column: x => x.autor_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_processos_consultas_usuarios_versao_escrita_por",
                        column: x => x.versao_escrita_por,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "processos_consultas_versoes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    consulta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    consultada_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ultima_movimentacao_em = table.Column<DateOnly>(type: "date", nullable: true),
                    texto = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    escrita_por = table.Column<Guid>(type: "uuid", nullable: false),
                    escrita_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    criado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    atualizado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    excluido_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    excluido_por = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_processos_consultas_versoes", x => x.id);
                    table.ForeignKey(
                        name: "fk_processos_consultas_versoes_processos_consultas_consulta_id",
                        column: x => x.consulta_id,
                        principalTable: "processos_consultas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_processos_consultas_versoes_usuarios_escrita_por",
                        column: x => x.escrita_por,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_processos_consultas_autor_id",
                table: "processos_consultas",
                column: "autor_id");

            migrationBuilder.CreateIndex(
                name: "ix_processos_consultas_processo_id_consultada_em",
                table: "processos_consultas",
                columns: new[] { "processo_id", "consultada_em" });

            migrationBuilder.CreateIndex(
                name: "ix_processos_consultas_versao_escrita_por",
                table: "processos_consultas",
                column: "versao_escrita_por");

            migrationBuilder.CreateIndex(
                name: "ix_processos_consultas_versoes_consulta_id_numero",
                table: "processos_consultas_versoes",
                columns: new[] { "consulta_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_processos_consultas_versoes_escrita_por",
                table: "processos_consultas_versoes",
                column: "escrita_por");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "processos_consultas_versoes");

            migrationBuilder.DropTable(
                name: "processos_consultas");
        }
    }
}
