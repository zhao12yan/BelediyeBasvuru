using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SemaV1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "AdSoyad",
                table: "AspNetUsers",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "Basvurular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TakipNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AdSoyad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Baslik = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Kategori = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Konum = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FotografYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Enlem = table.Column<double>(type: "float", nullable: true),
                    Boylam = table.Column<double>(type: "float", nullable: true),
                    Durum = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Beklemede"),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KullaniciId = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Basvurular", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Birimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Birimler", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Birimler",
                columns: new[] { "Id", "Aciklama", "Ad", "AktifMi" },
                values: new object[] { 1, null, "Fen İşleri Müdürlüğü", true });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_AdSoyad",
                table: "AspNetUsers",
                column: "AdSoyad");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_BirimId",
                table: "AspNetUsers",
                column: "BirimId");

            migrationBuilder.CreateIndex(
                name: "IX_Basvurular_TakipNo",
                table: "Basvurular",
                column: "TakipNo",
                unique: true);

            // Elle eklendi: SemaV1'den önce açılmış veritabanlarında, var olmayan bir birime bağlı personel
            // kaydı FK eklenmesini engellemesin (birim 1 yukarıda eklendi; diğerleri boşa çekilir).
            migrationBuilder.Sql(
                "UPDATE AspNetUsers SET BirimId = NULL " +
                "WHERE BirimId IS NOT NULL AND BirimId NOT IN (SELECT Id FROM Birimler);");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Birimler_BirimId",
                table: "AspNetUsers",
                column: "BirimId",
                principalTable: "Birimler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Birimler_BirimId",
                table: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Basvurular");

            migrationBuilder.DropTable(
                name: "Birimler");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_AdSoyad",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_BirimId",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "AdSoyad",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);
        }
    }
}
