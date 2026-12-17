using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
namespace VeterinerKlinigi.Services;

public sealed class RandevuServisi(KlinikDb db, UserManager<IdentityUser> users)
{
    public async Task<(int? Id,string? Hata)> Kaydet(string uye, int hayvan, string vet, DateTime zaman, int id = 0)
    {
        if (zaman <= DateTime.Now || zaman.Date > DateTime.Today.AddDays(90) || zaman.Hour is < 9 or > 16 ||
            zaman.Minute is not (0 or 30) || zaman.TimeOfDay.Ticks % TimeSpan.TicksPerMinute != 0)
            return (null,"Bugünden itibaren 90 gün içinde, 09.00–16.30 arasında yarım saatlik bir saat seçin.");
        if (!await db.EvcilHayvanlar.AnyAsync(x => x.Id == hayvan && x.SahipId == uye))
            return (null,"Seçilen evcil hayvan hesabınıza ait değil.");
        var veteriner = await users.FindByIdAsync(vet);
        if (veteriner is null || !await users.IsInRoleAsync(veteriner,"Veteriner"))
            return (null,"Geçerli bir veteriner seçin.");
        if (await db.Randevular.AnyAsync(x => x.Id != id && x.RandevuTarihi == zaman &&
                (x.VeterinerId == vet || x.EvcilHayvanId == hayvan) && x.Durum != RandevuDurumu.Reddedildi))
            return (null,"Bu saat için çakışan randevu var.");
        var r = id == 0 ? new Randevu() : await db.Randevular.SingleOrDefaultAsync(x => x.Id == id && x.EvcilHayvan!.SahipId == uye);
        if (r is null || r.Durum != RandevuDurumu.Bekliyor) return (null,"Sadece bekleyen kendi randevularınızı değiştirebilirsiniz.");
        (r.EvcilHayvanId,r.VeterinerId,r.RandevuTarihi) = (hayvan,vet,zaman);
        if (id == 0) db.Randevular.Add(r);
        try { await db.SaveChangesAsync(); return (r.Id,null); }
        catch (DbUpdateConcurrencyException) { return (null,"Randevu bu sırada değişti. Listeyi yenileyin."); }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        { return (null,"Bu saat için çakışan randevu var."); }
    }
    public async Task<DateTime[]> Musait(string veteriner, DateOnly gun)
        => (await SaatDilimleri(veteriner, gun)).Where(d => !d.Dolu).Select(d => d.Zaman).ToArray();

    public async Task<(DateTime Zaman, bool Dolu)[]> SaatDilimleri(string veteriner, DateOnly gun, int? hayvan = null, int duzenlenen = 0)
    {
        var bas = gun.ToDateTime(new TimeOnly(9,0));
        if (bas.Date < DateTime.Today || bas.Date > DateTime.Today.AddDays(90)) return [];
        var vet = await users.FindByIdAsync(veteriner);
        if (vet is null || !await users.IsInRoleAsync(vet,"Veteriner")) return [];
        var son = bas.Date.AddDays(1);
        var dolu = (await db.Randevular.Where(r => r.Id != duzenlenen && (r.VeterinerId == veteriner || (hayvan.HasValue && r.EvcilHayvanId == hayvan.Value)) && r.RandevuTarihi >= bas &&
            r.RandevuTarihi < son && r.Durum != RandevuDurumu.Reddedildi).Select(r => r.RandevuTarihi).ToListAsync()).ToHashSet();
        var simdi = DateTime.Now;
        return Enumerable.Range(0,16).Select(i => bas.AddMinutes(i*30))
            .Where(t => t > simdi).Select(t => (t, dolu.Contains(t))).ToArray();
    }
}
