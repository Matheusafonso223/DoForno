using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace DoForno.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CriarPedidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pedidos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Identificacao = table.Column<string>(type: "varchar(35)", maxLength: 35, nullable: false),
                    Observacao = table.Column<string>(type: "varchar(90)", maxLength: 90, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    ValorTotal = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    EntregueEmUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ChaveIdempotencia = table.Column<Guid>(type: "char(36)", nullable: false),
                    HashConteudo = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pedidos", x => x.Id);
                    table.CheckConstraint("CK_pedidos_Status", "`Status` IN ('NaFila', 'EmPreparo', 'Pronto', 'Entregue', 'Cancelado')");
                    table.CheckConstraint("CK_pedidos_ValorTotal", "`ValorTotal` > 0");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "historico_status",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PedidoId = table.Column<int>(type: "int", nullable: false),
                    StatusAnterior = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    StatusNovo = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    AlteradoEmUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historico_status", x => x.Id);
                    table.ForeignKey(
                        name: "FK_historico_status_pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "itens_pedido",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PedidoId = table.Column<int>(type: "int", nullable: false),
                    ProdutoId = table.Column<int>(type: "int", nullable: false),
                    TamanhoId = table.Column<int>(type: "int", nullable: false),
                    NomeProduto = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    NomeTamanho = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Quantidade = table.Column<int>(type: "int", nullable: false),
                    PrecoUnitario = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_itens_pedido", x => x.Id);
                    table.CheckConstraint("CK_itens_pedido_PrecoUnitario", "`PrecoUnitario` > 0");
                    table.CheckConstraint("CK_itens_pedido_Quantidade", "`Quantidade` BETWEEN 1 AND 20");
                    table.ForeignKey(
                        name: "FK_itens_pedido_pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_itens_pedido_produtos_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "produtos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_itens_pedido_tamanhos_TamanhoId",
                        column: x => x.TamanhoId,
                        principalTable: "tamanhos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_historico_status_PedidoId",
                table: "historico_status",
                column: "PedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_itens_pedido_PedidoId_ProdutoId_TamanhoId",
                table: "itens_pedido",
                columns: new[] { "PedidoId", "ProdutoId", "TamanhoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_itens_pedido_ProdutoId",
                table: "itens_pedido",
                column: "ProdutoId");

            migrationBuilder.CreateIndex(
                name: "IX_itens_pedido_TamanhoId",
                table: "itens_pedido",
                column: "TamanhoId");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_ChaveIdempotencia",
                table: "pedidos",
                column: "ChaveIdempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_EntregueEmUtc",
                table: "pedidos",
                column: "EntregueEmUtc");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_Status",
                table: "pedidos",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "historico_status");

            migrationBuilder.DropTable(
                name: "itens_pedido");

            migrationBuilder.DropTable(
                name: "pedidos");
        }
    }
}
