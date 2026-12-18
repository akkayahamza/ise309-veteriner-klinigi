using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
namespace VeterinerKlinigi.Services;

public enum RandevuErisimi { Uye, Hekim, Tumu }

public sealed class RandevuServisi(KlinikDb db, UserManager<IdentityUser> users)
{
    public IQueryable<Randevu> Gorunur(string kullaniciId, RandevuErisimi erisim)
    {
        var q = db.Randevular.AsQueryable();
        return erisim switch
        {
            RandevuErisimi.Tumu => q,
            RandevuErisimi.Hekim => q.Where(r => r.VeterinerId == kullaniciId),
            _ => q.Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
        };
    }

    public async Task<IReadOnlyList<RandevuDto>> Rapor(string kullaniciId, RandevuErisimi erisim,
        RandevuDurumu? durum, DateOnly? gun)
    {
        var q = Gorunur(kullaniciId, erisim).AsNoTracking();
        if (durum.HasValue) q = q.Where(r => r.Durum == durum.Value);
        if (gun.HasValue)
        {
            var bas = gun.Value.ToDateTime(TimeOnly.MinValue);
            var son = bas.AddDays(1);
            q = q.Where(r => r.RandevuTarihi >= bas && r.RandevuTarihi < son);
        }
        var satirlar = await q.OrderBy(r => r.RandevuTarihi).ThenBy(r => r.Id).Take(100)
            .Select(r => new { r.Id, Hayvan = r.EvcilHayvan!.Ad, r.RandevuTarihi, r.Durum, r.HizmetAdi, r.SureDakika, r.Ucret })
            .ToListAsync();
        return satirlar.Select(r => new RandevuDto(r.Id, r.Hayvan, r.RandevuTarihi,
            r.Durum.ToString(), r.HizmetAdi, r.SureDakika, r.Ucret)).ToArray();
    }

    public async Task<List<IdentityUser>> Hekimler(int hizmetId)
    {
        if (!await db.Hizmetler.AnyAsync(h=>h.Id==hizmetId)) return [];
        var profiller=(await db.HekimProfilleri.Select(h=>h.VeterinerId).ToListAsync()).ToHashSet();
        var uygun=(await db.HekimHizmetleri.Where(h=>h.HizmetId==hizmetId).Select(h=>h.VeterinerId).ToListAsync()).ToHashSet();
        return (await users.GetUsersInRoleAsync("Veteriner"))
            .Where(h=>uygun.Contains(h.Id) || (hizmetId==1 && !profiller.Contains(h.Id))).OrderBy(h=>h.UserName).ToList();
    }

    public async Task<(int? Id,string? Hata)> Kaydet(string uye,int hayvan,string vet,DateTime zaman,int id=0,int hizmetId=1)
    {
        if (zaman <= DateTime.Now || zaman.Date > DateTime.Today.AddDays(90) ||
            zaman.Minute % 15 != 0 || zaman.TimeOfDay.Ticks % TimeSpan.TicksPerMinute != 0)
            return (null,"90 gün içinde, gelecekteki bir saat seçin.");
        // SQLite yazma işlemini kontrol öncesi kilitler; paralel istekler aynı aralığı alamaz.
        try
        {
            await using var tx=await db.Database.BeginTransactionAsync();
            if (!await db.EvcilHayvanlar.AnyAsync(x=>x.Id==hayvan && x.SahipId==uye))
                return (null,"Seçilen evcil hayvan hesabınıza ait değil.");
            var r=id==0 ? new Randevu() : await Gorunur(uye,RandevuErisimi.Uye).SingleOrDefaultAsync(x=>x.Id==id);
            if(r is null || r.Durum!=RandevuDurumu.Bekliyor)
                return (null,"Sadece bekleyen kendi randevularınızı değiştirebilirsiniz.");
            var hizmet=await db.Hizmetler.FindAsync(hizmetId);
            if(hizmet is null) return (null,"Geçerli bir hizmet seçin.");
            var aralik=await Aralik(vet,DateOnly.FromDateTime(zaman),hizmetId);
            var mevcutHizmet=id!=0 && r.HizmetId==hizmetId;
            var sure=mevcutHizmet ? r.SureDakika : hizmet.Sure;
            if(aralik is null || zaman<aralik.Value.Bas || zaman.AddMinutes(sure)>aralik.Value.Son)
                return (null,"Hekim bu hizmeti seçilen zaman aralığında veremiyor.");
            var dolu=await GunKayitlari(vet,hayvan,DateOnly.FromDateTime(zaman),id);
            if(dolu.Any(d=>Cakisir(zaman,sure,d.RandevuTarihi,d.SureDakika)))
                return (null,"Bu saat için çakışan randevu var.");
            (r.EvcilHayvanId,r.VeterinerId,r.RandevuTarihi)=(hayvan,vet,zaman);
            if(!mevcutHizmet) (r.HizmetId,r.HizmetAdi,r.SureDakika,r.Ucret)=(hizmet.Id,hizmet.Ad,hizmet.Sure,hizmet.Ucret);
            if(id==0) db.Randevular.Add(r);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return (r.Id,null);
        }
        catch (DbUpdateConcurrencyException) { return (null,"Randevu bu sırada değişti. Listeyi yenileyin."); }
        catch (DbUpdateException e) when(e.InnerException is SqliteException {SqliteErrorCode:5 or 6 or 19})
        { return (null,"Saat artık uygun değil. Listeyi yenileyip tekrar deneyin."); }
        catch (SqliteException e) when(e.SqliteErrorCode is 5 or 6)
        { return (null,"Randevu sistemi meşgul. Tekrar deneyin."); }
    }
    public static bool Cakisir(DateTime a,int aSure,DateTime b,int bSure) =>
        a < b.AddMinutes(bSure) && b < a.AddMinutes(aSure);

    private Task<List<Randevu>> GunKayitlari(string vet,int? hayvan,DateOnly gun,int id)
    {
        var bas=gun.ToDateTime(TimeOnly.MinValue);
        var son=bas.AddDays(1);
        return db.Randevular.AsNoTracking().Where(r=>r.Id!=id &&
            (r.VeterinerId==vet || (hayvan.HasValue && r.EvcilHayvanId==hayvan.Value)) &&
            r.RandevuTarihi>=bas && r.RandevuTarihi<son && r.Durum!=RandevuDurumu.Reddedildi).ToListAsync();
    }
    private async Task<(DateTime Bas,DateTime Son)?> Aralik(string vet,DateOnly gun,int hizmetId)
    {
        if (gun<DateOnly.FromDateTime(DateTime.Today) || gun>DateOnly.FromDateTime(DateTime.Today.AddDays(90))) return null;
        if (!(await Hekimler(hizmetId)).Any(x=>x.Id==vet)) return null;
        var klinik=await db.KlinikSaatleri.FindAsync(1);
        if(klinik is null) return null;
        var saat=await db.HekimSaatleri.FindAsync(vet,(int)gun.DayOfWeek);
        if(saat is null && await db.HekimProfilleri.AnyAsync(x=>x.VeterinerId==vet)) return null;
        var bas=Math.Max(klinik.Baslangic,saat?.Baslangic ?? klinik.Baslangic);
        var son=Math.Min(klinik.Bitis,saat?.Bitis ?? klinik.Bitis);
        var tarih=gun.ToDateTime(TimeOnly.MinValue);
        return son>bas ? (tarih.AddMinutes(bas),tarih.AddMinutes(son)) : null;
    }
    public async Task<DateTime[]> Musait(string vet,DateOnly gun,int hizmetId=1) =>
        (await SaatDilimleri(vet,gun,hizmetId:hizmetId)).Where(d=>!d.Dolu).Select(d=>d.Zaman).ToArray();
    public async Task<(DateTime Zaman,bool Dolu)[]> SaatDilimleri(string vet,DateOnly gun,int? hayvan=null,int duzenlenen=0,int hizmetId=1)
    {
        var aralik=await Aralik(vet,gun,hizmetId);
        var hizmet=await db.Hizmetler.FindAsync(hizmetId);
        if(aralik is null || hizmet is null) return [];
        var onceki=duzenlenen==0 ? null : await db.Randevular.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==duzenlenen);
        var sure=onceki?.HizmetId==hizmetId ? onceki.SureDakika : hizmet.Sure;
        var dolu=await GunKayitlari(vet,hayvan,gun,duzenlenen);
        var (bas,son)=aralik.Value;
        var simdi=DateTime.Now;
        var ilk=bas.AddMinutes((15-bas.Minute%15)%15);
        var adim=sure%30==0 ? 30 : 15;
        if(adim==30 && ilk.Minute%30!=0) ilk=ilk.AddMinutes(15);
        return Enumerable.Range(0,Math.Max(0,(int)Math.Floor((son-ilk).TotalMinutes/adim)+1))
            .Select(i=>ilk.AddMinutes(i*adim)).Where(t=>t>simdi && t.AddMinutes(sure)<=son)
            .Select(t=>(t,dolu.Any(d=>Cakisir(t,sure,d.RandevuTarihi,d.SureDakika)))).ToArray();
    }
}
