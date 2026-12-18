using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace VeterinerKlinigi.Data;

[DbContext(typeof(KlinikDb))]
[Migration("20261218000100_RandevuTamamlama")]
public sealed class RandevuTamamlama : Migration
{
    protected override void Up(MigrationBuilder b) => b.Sql("""
        UPDATE Randevular SET Durum = 3
        WHERE Durum = 1
          AND datetime(RandevuTarihi, '+' || SureDakika || ' minutes') <= datetime('now', 'localtime')
          AND EXISTS (SELECT 1 FROM Muayeneler WHERE Muayeneler.RandevuId = Randevular.Id);
        """);

    protected override void Down(MigrationBuilder b) =>
        b.Sql("UPDATE Randevular SET Durum = 1 WHERE Durum = 3;");
}
