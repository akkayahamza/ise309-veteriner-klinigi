using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
namespace VeterinerKlinigi.Controllers;

[Authorize(Roles="Admin")]
public sealed class KlinikController(KlinikDb db,UserManager<IdentityUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Hekimler=(await users.GetUsersInRoleAsync("Veteriner")).OrderBy(x=>x.Email).ToList();
        ViewBag.Profiller=await db.HekimProfilleri.AsNoTracking().ToDictionaryAsync(x=>x.VeterinerId);
        ViewBag.Saat=await db.KlinikSaatleri.FindAsync(1);
        return View(await db.Hizmetler.AsNoTracking().OrderBy(x=>x.Ad).ToListAsync());
    }
    [HttpGet] public async Task<IActionResult> Hizmet(int id=0)
    {
        var h=id==0 ? new Hizmet() : await db.Hizmetler.FindAsync(id);
        return h is null ? NotFound() : View(h);
    }
    [HttpPost] public async Task<IActionResult> Hizmet(Hizmet f)
    {
        if (!ModelState.IsValid) return View(f);
        var h=f.Id==0 ? new Hizmet() : await db.Hizmetler.FindAsync(f.Id);
        if(h is null) return NotFound();
        (h.Ad,h.Sure,h.Ucret)=(f.Ad.Trim(),f.Sure,f.Ucret);
        if(f.Id==0) db.Hizmetler.Add(h);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> HizmetSil(int id)
    {
        var h=await db.Hizmetler.FindAsync(id);
        if(h is null) return NotFound();
        db.Remove(h);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> Saat(TimeOnly? baslangic,TimeOnly? bitis)
    {
        if (!ModelState.IsValid || baslangic is null || bitis is null || baslangic>=bitis)
            TempData["Mesaj"]="Kapanış saati açılıştan sonra olmalıdır.";
        else
        {
            var saat=(await db.KlinikSaatleri.FindAsync(1))!;
            (saat.Baslangic,saat.Bitis)=(Dakika(baslangic.Value),Dakika(bitis.Value));
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
    private static int Dakika(TimeOnly t)=>t.Hour*60+t.Minute;
    [HttpGet] public async Task<IActionResult> Hekim(string id)
    {
        var u=await users.FindByIdAsync(id);
        if(u is null || !await users.IsInRoleAsync(u,"Veteriner")) return NotFound();
        var p=await db.HekimProfilleri.FindAsync(id);
        var saatler=await db.HekimSaatleri.Where(x=>x.VeterinerId==id).ToDictionaryAsync(x=>x.Gun);
        var hizmetler=await db.HekimHizmetleri.Where(x=>x.VeterinerId==id).Select(x=>x.HizmetId).ToListAsync();
        if(p is null && await db.Hizmetler.AnyAsync(x=>x.Id==1)) hizmetler.Add(1);
        return View(new HekimFormu {VeterinerId=id,Email=u.Email??"",Ad=p?.Ad??"",Uzmanlik=p?.Uzmanlik??"",
            Hizmetler=hizmetler,Katalog=await db.Hizmetler.OrderBy(x=>x.Ad).ToListAsync(),
            Gunler=Enumerable.Range(0,7).Select(g=>saatler.TryGetValue(g,out var s) ?
                new HekimGunFormu {Baslangic=TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(s.Baslangic)),Bitis=TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(s.Bitis))}
                : new HekimGunFormu {Acik=p is null}).ToList()});
    }
    [HttpPost] public async Task<IActionResult> Hekim(HekimFormu f)
    {
        if (string.IsNullOrWhiteSpace(f.VeterinerId)) return BadRequest();
        var u=await users.FindByIdAsync(f.VeterinerId);
        if(u is null || !await users.IsInRoleAsync(u,"Veteriner")) return NotFound();
        f.Email=u.Email??"";
        f.Katalog=await db.Hizmetler.OrderBy(h=>h.Ad).ToListAsync();
        if(f.Hizmetler.Except(f.Katalog.Select(h=>h.Id)).Any()) ModelState.AddModelError("", "Listeden geçerli hizmet seçin.");
        if(f.Gunler.Count!=7) return BadRequest();
        if(f.Gunler.Any(g=>g.Acik && g.Baslangic>=g.Bitis)) ModelState.AddModelError("", "Açık günlerde bitiş başlangıçtan sonra olmalıdır.");
        if(!ModelState.IsValid) return View(f);
        await using var tx=await db.Database.BeginTransactionAsync();
        var p=await db.HekimProfilleri.FindAsync(u.Id);
        if(p is null) { p=new HekimProfili {VeterinerId=u.Id}; db.Add(p); }
        (p.Ad,p.Uzmanlik)=(f.Ad.Trim(),f.Uzmanlik.Trim());
        await db.HekimSaatleri.Where(x=>x.VeterinerId==u.Id).ExecuteDeleteAsync();
        await db.HekimHizmetleri.Where(x=>x.VeterinerId==u.Id).ExecuteDeleteAsync();
        db.AddRange(f.Hizmetler.Distinct().Select(i=>new HekimHizmeti {VeterinerId=u.Id,HizmetId=i}));
        db.AddRange(f.Gunler.Select((g,i)=>new {g,i}).Where(x=>x.g.Acik).Select(x=>new HekimSaati {VeterinerId=u.Id,Gun=x.i,Baslangic=Dakika(x.g.Baslangic),Bitis=Dakika(x.g.Bitis)}));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> HekimSil(string id)
    {
        var u=await users.FindByIdAsync(id);
        if(u is null || !await users.IsInRoleAsync(u,"Veteriner")) return NotFound();
        if(await db.Randevular.AnyAsync(x=>x.VeterinerId==id))
            TempData["Mesaj"]="Randevu geçmişi olan hekim silinemez. Yeni randevuları kapatmak için çalışma günlerini kaldırın.";
        else try
        {
            if(!(await users.DeleteAsync(u)).Succeeded) TempData["Mesaj"]="Hekim hesabı silinemedi.";
        }
        catch(DbUpdateException) { TempData["Mesaj"]="Bağlı kayıtları bulunan hekim silinemez."; }
        return RedirectToAction(nameof(Index));
    }
}
