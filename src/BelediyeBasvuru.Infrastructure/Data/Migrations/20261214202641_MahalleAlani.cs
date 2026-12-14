using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BelediyeBasvuru.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MahalleAlani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MahalleId",
                table: "Basvurular",
                type: "int",
                nullable: true);
            migrationBuilder.Sql("""
                UPDATE Basvurular
                SET MahalleId = TRY_CONVERT(int, SUBSTRING(Konum,3,PATINDEX('%[;|]%',Konum+'|')-3)),
                    Konum = CASE WHEN CHARINDEX('|',Konum)>0 THEN SUBSTRING(Konum, CHARINDEX('|',Konum)+1,500) END
                WHERE Konum LIKE 'M:[0-9]%' AND TRY_CONVERT(int,SUBSTRING(Konum,3,PATINDEX('%[;|]%',Konum+'|')-3)) IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE Basvurular SET Konum = CONCAT('M:',MahalleId,
                    CASE WHEN BirimId IS NOT NULL THEN CONCAT(';B:',BirimId) ELSE '' END,'|',Konum)
                WHERE MahalleId IS NOT NULL;
                """);
            migrationBuilder.DropColumn(
                name: "MahalleId",
                table: "Basvurular");
        }
    }
}
