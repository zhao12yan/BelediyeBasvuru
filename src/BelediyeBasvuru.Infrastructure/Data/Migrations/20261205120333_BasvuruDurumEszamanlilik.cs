using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    /// <summary>
    /// H3-K4 (#38): Basvurular.Durum eşzamanlılık belirteci yapıldı. Şema değişmez (sütun zaten var);
    /// yalnız EF modeli değişir, UPDATE komutlarına "WHERE Durum = @eski" eklenir. Bu yüzden Up/Down boştur.
    /// </summary>
    public partial class BasvuruDurumEszamanlilik : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
