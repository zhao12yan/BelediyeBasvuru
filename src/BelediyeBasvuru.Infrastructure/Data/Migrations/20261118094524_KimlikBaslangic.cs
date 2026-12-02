
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    public partial class KimlikBaslangic : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Birimler tablosunu oluştur.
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

            // Mevcut AspNetUsers tablosuna BirimId ekle.
            migrationBuilder.AddColumn<int>(
                name: "BirimId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            // BirimId indeksi.
            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_BirimId",
                table: "AspNetUsers",
                column: "BirimId");

            // Kullanıcı ile birim ilişkisi.
            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Birimler_BirimId",
                table: "AspNetUsers",
                column: "BirimId",
                principalTable: "Birimler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Sistemin üç rolünü ekle.
            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    {
                        "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e01",
                        "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e01",
                        "Vatandas",
                        "VATANDAS"
                    },
                    {
                        "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e02",
                        "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e02",
                        "BirimPersoneli",
                        "BIRIMPERSONELI"
                    },
                    {
                        "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e03",
                        "6f1c2a52-5b0e-4f4e-9a0e-0c5a1d6b7e03",
                        "Yonetici",
                        "YONETICI"
                    }
                });
        }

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

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Birimler_BirimId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_BirimId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "BirimId",
                table: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Birimler");
        }
    }
}
