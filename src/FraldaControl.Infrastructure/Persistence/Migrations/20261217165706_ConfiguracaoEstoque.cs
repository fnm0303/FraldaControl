using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FraldaControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfiguracaoEstoque : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracoesEstoque",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdutoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    EstoqueMinimo = table.Column<int>(type: "INTEGER", nullable: false),
                    EstoqueIdeal = table.Column<int>(type: "INTEGER", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracoesEstoque", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracoesEstoque_EstoqueIdeal", "\"EstoqueIdeal\" >= \"EstoqueMinimo\"");
                    table.CheckConstraint("CK_ConfiguracoesEstoque_EstoqueMinimo", "\"EstoqueMinimo\" >= 0");
                    table.ForeignKey(
                        name: "FK_ConfiguracoesEstoque_Produtos_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "Produtos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracoesEstoque_ProdutoId",
                table: "ConfiguracoesEstoque",
                column: "ProdutoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracoesEstoque");
        }
    }
}