using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DoForno.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CardapioInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "categorias",
                columns: new[] { "Id", "Ativa", "Nome", "Ordem" },
                values: new object[] { 1, true, "Pizzas", 1 });

            migrationBuilder.InsertData(
                table: "tamanhos",
                columns: new[] { "Id", "Ativo", "Fatias", "Nome", "Ordem" },
                values: new object[] { 1, true, 8, "Grande", 3 });

            migrationBuilder.InsertData(
                table: "produtos",
                columns: new[] { "Id", "Ativo", "CategoriaId", "Descricao", "Nome" },
                values: new object[,]
                {
                    { 1, true, 1, null, "Calabresa" },
                    { 2, true, 1, null, "Marguerita" },
                    { 3, true, 1, null, "Quatro queijos" },
                    { 4, true, 1, null, "Frango com catupiry" }
                });

            migrationBuilder.InsertData(
                table: "produto_precos",
                columns: new[] { "ProdutoId", "TamanhoId", "Valor" },
                values: new object[,]
                {
                    { 1, 1, 40m },
                    { 2, 1, 45m },
                    { 3, 1, 50m },
                    { 4, 1, 48m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "produto_precos",
                keyColumns: new[] { "ProdutoId", "TamanhoId" },
                keyValues: new object[] { 1, 1 });

            migrationBuilder.DeleteData(
                table: "produto_precos",
                keyColumns: new[] { "ProdutoId", "TamanhoId" },
                keyValues: new object[] { 2, 1 });

            migrationBuilder.DeleteData(
                table: "produto_precos",
                keyColumns: new[] { "ProdutoId", "TamanhoId" },
                keyValues: new object[] { 3, 1 });

            migrationBuilder.DeleteData(
                table: "produto_precos",
                keyColumns: new[] { "ProdutoId", "TamanhoId" },
                keyValues: new object[] { 4, 1 });

            migrationBuilder.DeleteData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "tamanhos",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "categorias",
                keyColumn: "Id",
                keyValue: 1);
        }
    }
}
