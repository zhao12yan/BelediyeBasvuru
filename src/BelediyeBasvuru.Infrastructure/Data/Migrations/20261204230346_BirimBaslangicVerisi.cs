using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class BirimBaslangicVerisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Birimler",
                columns: new[] { "Id", "Aciklama", "Ad", "AktifMi" },
                values: new object[,]
                {
                    { 2, null, "Park ve Bahçeler Müdürlüğü", true },
                    { 3, null, "Temizlik İşleri Müdürlüğü", true },
                    { 4, null, "Su ve Kanalizasyon (BATUSKİ)", true },
                    { 5, null, "Zabıta Müdürlüğü", true }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Birimler",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Birimler",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Birimler",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Birimler",
                keyColumn: "Id",
                keyValue: 5);
        }
    }
}
