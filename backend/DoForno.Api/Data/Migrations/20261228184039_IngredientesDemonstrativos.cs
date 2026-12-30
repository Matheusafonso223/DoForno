using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DoForno.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class IngredientesDemonstrativos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ingredientes",
                columns: new[] { "Id", "ContemCarne", "ContemLactose", "Nome", "Picante" },
                values: new object[,]
                {
                    { 1, false, false, "Molho de tomate", false },
                    { 2, false, true, "Mussarela", false },
                    { 3, true, false, "Calabresa", false },
                    { 4, false, false, "Cebola", false },
                    { 5, false, false, "Orégano", false },
                    { 6, false, false, "Tomate", false },
                    { 7, false, false, "Manjericão", false },
                    { 8, false, true, "Parmesão", false },
                    { 9, false, true, "Provolone", false },
                    { 10, false, true, "Gorgonzola", false },
                    { 11, true, false, "Frango desfiado", false },
                    { 12, false, true, "Catupiry", false }
                });

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 1,
                column: "Descricao",
                value: "Calabresa com cebola e orégano, sobre molho de tomate e mussarela.");

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 2,
                column: "Descricao",
                value: "Tomate e manjericão, sobre molho de tomate e mussarela.");

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 3,
                column: "Descricao",
                value: "Mussarela, parmesão, provolone e gorgonzola.");

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 4,
                column: "Descricao",
                value: "Frango desfiado com catupiry, sobre molho de tomate e mussarela.");

            migrationBuilder.InsertData(
                table: "produto_ingredientes",
                columns: new[] { "IngredienteId", "ProdutoId" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 2, 1 },
                    { 3, 1 },
                    { 4, 1 },
                    { 5, 1 },
                    { 1, 2 },
                    { 2, 2 },
                    { 6, 2 },
                    { 7, 2 },
                    { 2, 3 },
                    { 8, 3 },
                    { 9, 3 },
                    { 10, 3 },
                    { 1, 4 },
                    { 2, 4 },
                    { 11, 4 },
                    { 12, 4 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 1, 1 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 2, 1 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 3, 1 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 4, 1 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 5, 1 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 1, 2 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 2, 2 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 6, 2 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 7, 2 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 2, 3 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 8, 3 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 9, 3 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 10, 3 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 1, 4 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 2, 4 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 11, 4 });

            migrationBuilder.DeleteData(
                table: "produto_ingredientes",
                keyColumns: new[] { "IngredienteId", "ProdutoId" },
                keyValues: new object[] { 12, 4 });

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "ingredientes",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 1,
                column: "Descricao",
                value: null);

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 2,
                column: "Descricao",
                value: null);

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 3,
                column: "Descricao",
                value: null);

            migrationBuilder.UpdateData(
                table: "produtos",
                keyColumn: "Id",
                keyValue: 4,
                column: "Descricao",
                value: null);
        }
    }
}
