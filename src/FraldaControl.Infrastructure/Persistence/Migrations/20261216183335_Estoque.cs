using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FraldaControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Estoque : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracoesGlobais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    EstoqueMinimoPadrao = table.Column<int>(type: "INTEGER", nullable: false),
                    EstoqueIdealPadrao = table.Column<int>(type: "INTEGER", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracoesGlobais", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracoesGlobais_EstoqueIdealPadrao", "\"EstoqueIdealPadrao\" >= \"EstoqueMinimoPadrao\"");
                    table.CheckConstraint("CK_ConfiguracoesGlobais_EstoqueMinimoPadrao", "\"EstoqueMinimoPadrao\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "MovimentacoesEstoque",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdutoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Embalagem = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Quantidade = table.Column<int>(type: "INTEGER", nullable: false),
                    QuantidadeUnidades = table.Column<int>(type: "INTEGER", nullable: false),
                    DataHora = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ValorCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    Motivo = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    RegistradoPorUsuarioId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimentacoesEstoque", x => x.Id);
                    table.CheckConstraint("CK_MovimentacoesEstoque_Quantidade", "\"Quantidade\" > 0");
                    table.CheckConstraint("CK_MovimentacoesEstoque_QuantidadeUnidades", "\"QuantidadeUnidades\" > 0");
                    table.CheckConstraint("CK_MovimentacoesEstoque_ValorCentavos", "\"ValorCentavos\" IS NULL OR \"ValorCentavos\" >= 0");
                    table.ForeignKey(
                        name: "FK_MovimentacoesEstoque_AspNetUsers_RegistradoPorUsuarioId",
                        column: x => x.RegistradoPorUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimentacoesEstoque_Produtos_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "Produtos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoque_DataHora",
                table: "MovimentacoesEstoque",
                column: "DataHora");

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoque_ProdutoId_DataHora",
                table: "MovimentacoesEstoque",
                columns: new[] { "ProdutoId", "DataHora" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoque_RegistradoPorUsuarioId",
                table: "MovimentacoesEstoque",
                column: "RegistradoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoque_Tipo",
                table: "MovimentacoesEstoque",
                column: "Tipo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracoesGlobais");

            migrationBuilder.DropTable(
                name: "MovimentacoesEstoque");
        }
    }
}