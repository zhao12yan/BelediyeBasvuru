using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinalPortal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BirimId",
                table: "Basvurular",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HizmetId",
                table: "Basvurular",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonelId",
                table: "Basvurular",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    BasvuruId = table.Column<int>(type: "int", nullable: false),
                    TarihUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Okundu = table.Column<bool>(type: "bit", nullable: false),
                    Mesaj = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bildirimler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bildirimler_AspNetUsers_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Basvurular_BasvuruId",
                        column: x => x.BasvuruId,
                        principalTable: "Basvurular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Duyurular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Yayinda = table.Column<bool>(type: "bit", nullable: false),
                    TarihUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Duyurular", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Hizmetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BirimId = table.Column<int>(type: "int", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    HedefGun = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hizmetler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Hizmetler_Birimler_BirimId",
                        column: x => x.BirimId,
                        principalTable: "Birimler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Hizmetler",
                columns: new[] { "Id", "Ad", "AktifMi", "BirimId", "HedefGun" },
                values: new object[,]
                {
                    { 1, "Fen İşleri Müdürlüğü (Yol, Kaldırım, Asfalt)", true, 1, 10 },
                    { 2, "Park ve Bahçeler Müdürlüğü (Yeşil Alan, Ağaç, Park Bakımı)", true, 2, 7 },
                    { 3, "Temizlik İşleri Müdürlüğü (Çöp Yığınları, Konteyner, İlaçlama)", true, 3, 2 },
                    { 4, "BATUSKİ (Su Kaçağı, Kanalizasyon Arızaları, Su Kesintisi)", true, 4, 5 },
                    { 5, "Zabıta Müdürlüğü (Kaldırım İşgali, Gürültü, Etiket Kontrolü)", true, 5, 7 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Basvurular_BirimId_Durum_OlusturulmaTarihi",
                table: "Basvurular",
                columns: new[] { "BirimId", "Durum", "OlusturulmaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Basvurular_HizmetId",
                table: "Basvurular",
                column: "HizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_Basvurular_PersonelId",
                table: "Basvurular",
                column: "PersonelId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_BasvuruId",
                table: "Bildirimler",
                column: "BasvuruId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_KullaniciId_Okundu_TarihUtc",
                table: "Bildirimler",
                columns: new[] { "KullaniciId", "Okundu", "TarihUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_Ad",
                table: "Hizmetler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_BirimId",
                table: "Hizmetler",
                column: "BirimId");

            migrationBuilder.AddForeignKey(
                name: "FK_Basvurular_AspNetUsers_PersonelId",
                table: "Basvurular",
                column: "PersonelId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Basvurular_Birimler_BirimId",
                table: "Basvurular",
                column: "BirimId",
                principalTable: "Birimler",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Basvurular_Hizmetler_HizmetId",
                table: "Basvurular",
                column: "HizmetId",
                principalTable: "Hizmetler",
                principalColumn: "Id");
            migrationBuilder.Sql("""
                UPDATE b SET HizmetId=h.Id FROM Basvurular b JOIN Hizmetler h ON b.Kategori=h.Ad;
                UPDATE b SET BirimId=u.Id FROM Basvurular b JOIN Birimler u
                  ON LEFT(b.Konum, CHARINDEX('|', b.Konum+'|')-1) LIKE '%;B:'+CONVERT(varchar(10),u.Id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Basvurular_AspNetUsers_PersonelId",
                table: "Basvurular");

            migrationBuilder.DropForeignKey(
                name: "FK_Basvurular_Birimler_BirimId",
                table: "Basvurular");

            migrationBuilder.DropForeignKey(
                name: "FK_Basvurular_Hizmetler_HizmetId",
                table: "Basvurular");

            migrationBuilder.DropTable(
                name: "Bildirimler");

            migrationBuilder.DropTable(
                name: "Duyurular");

            migrationBuilder.DropTable(
                name: "Hizmetler");

            migrationBuilder.DropIndex(
                name: "IX_Basvurular_BirimId_Durum_OlusturulmaTarihi",
                table: "Basvurular");

            migrationBuilder.DropIndex(
                name: "IX_Basvurular_HizmetId",
                table: "Basvurular");

            migrationBuilder.DropIndex(
                name: "IX_Basvurular_PersonelId",
                table: "Basvurular");

            migrationBuilder.DropColumn(
                name: "BirimId",
                table: "Basvurular");

            migrationBuilder.DropColumn(
                name: "HizmetId",
                table: "Basvurular");

            migrationBuilder.DropColumn(
                name: "PersonelId",
                table: "Basvurular");
        }
    }
}
