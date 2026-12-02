using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ModelGuncelleme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.DropColumn(
                name: "AktifMi",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "AdSoyad",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e01", "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e01", "Vatandas", "VATANDAS" },
                    { "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e02", "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e02", "BirimPersoneli", "BIRIMPERSONELI" },
                    { "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e03", "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e03", "Yonetici", "YONETICI" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e01");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e02");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e03");

            migrationBuilder.AlterColumn<string>(
                name: "AdSoyad",
                table: "AspNetUsers",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<bool>(
                name: "AktifMi",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Basvurular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Aciklama = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AdSoyad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Baslik = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Boylam = table.Column<double>(type: "float", nullable: true),
                    Durum = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Beklemede"),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Enlem = table.Column<double>(type: "float", nullable: true),
                    FotografYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Kategori = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Konum = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    KullaniciId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TakipNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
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
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Birimler", x => x.Id);
                });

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

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Birimler_BirimId",
                table: "AspNetUsers",
                column: "BirimId",
                principalTable: "Birimler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
