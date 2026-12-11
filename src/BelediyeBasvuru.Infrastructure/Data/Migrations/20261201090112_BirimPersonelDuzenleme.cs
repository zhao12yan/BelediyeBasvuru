using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class BirimPersonelDuzenleme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {migrationBuilder.AlterColumn<string>(
        name: "Telefon",
        table: "Basvurular",
        type: "nvarchar(20)",
        maxLength: 20,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "TakipNo",
        table: "Basvurular",
        type: "nvarchar(30)",
        maxLength: 30,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "Konum",
        table: "Basvurular",
        type: "nvarchar(500)",
        maxLength: 500,
        nullable: true,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)",
        oldNullable: true);

    migrationBuilder.AlterColumn<string>(
        name: "Kategori",
        table: "Basvurular",
        type: "nvarchar(100)",
        maxLength: 100,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "FotografYolu",
        table: "Basvurular",
        type: "nvarchar(500)",
        maxLength: 500,
        nullable: true,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)",
        oldNullable: true);

    migrationBuilder.AlterColumn<string>(
        name: "Email",
        table: "Basvurular",
        type: "nvarchar(256)",
        maxLength: 256,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "Durum",
        table: "Basvurular",
        type: "nvarchar(30)",
        maxLength: 30,
        nullable: false,
        defaultValue: "Beklemede",
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "Baslik",
        table: "Basvurular",
        type: "nvarchar(120)",
        maxLength: 120,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "AdSoyad",
        table: "Basvurular",
        type: "nvarchar(150)",
        maxLength: 150,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "Aciklama",
        table: "Basvurular",
        type: "nvarchar(2000)",
        maxLength: 2000,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.AlterColumn<string>(
        name: "AdSoyad",
        table: "AspNetUsers",
        type: "nvarchar(150)",
        maxLength: 150,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(max)");

    migrationBuilder.CreateIndex(
        name: "IX_Basvurular_TakipNo",
        table: "Basvurular",
        column: "TakipNo",
        unique: true);

    migrationBuilder.CreateIndex(
        name: "IX_AspNetUsers_AdSoyad",
        table: "AspNetUsers",
        column: "AdSoyad");
        }
       protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropIndex(
        name: "IX_Basvurular_TakipNo",
        table: "Basvurular");

    migrationBuilder.DropIndex(
        name: "IX_AspNetUsers_AdSoyad",
        table: "AspNetUsers");

    migrationBuilder.AlterColumn<string>(
        name: "Telefon",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(20)",
        oldMaxLength: 20);

    migrationBuilder.AlterColumn<string>(
        name: "TakipNo",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(30)",
        oldMaxLength: 30);

    migrationBuilder.AlterColumn<string>(
        name: "Konum",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: true,
        oldClrType: typeof(string),
        oldType: "nvarchar(500)",
        oldMaxLength: 500,
        oldNullable: true);

    migrationBuilder.AlterColumn<string>(
        name: "Kategori",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(100)",
        oldMaxLength: 100);

    migrationBuilder.AlterColumn<string>(
        name: "FotografYolu",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: true,
        oldClrType: typeof(string),
        oldType: "nvarchar(500)",
        oldMaxLength: 500,
        oldNullable: true);

    migrationBuilder.AlterColumn<string>(
        name: "Email",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(256)",
        oldMaxLength: 256);

    migrationBuilder.AlterColumn<string>(
        name: "Durum",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(30)",
        oldMaxLength: 30,
        oldDefaultValue: "Beklemede");

    migrationBuilder.AlterColumn<string>(
        name: "Baslik",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(120)",
        oldMaxLength: 120);

    migrationBuilder.AlterColumn<string>(
        name: "AdSoyad",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(150)",
        oldMaxLength: 150);

    migrationBuilder.AlterColumn<string>(
        name: "Aciklama",
        table: "Basvurular",
        type: "nvarchar(max)",
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(2000)",
        oldMaxLength: 2000);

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
