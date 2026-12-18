using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
namespace VeterinerKlinigi.Controllers;

[Authorize(Roles="Admin,Veteriner,Uye")]
public sealed class AsilarController(KlinikDb db) : Controller
{
    private string Kisi=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<EvcilHayvan> Erişim() => User.IsInRole("Admin") ? db.EvcilHayvanlar :
        User.IsInRole("Veteriner")
            ? db.EvcilHayvanlar.Where(h=>h.Randevular.Any(r=>r.VeterinerId==Kisi && (r.Durum==RandevuDurumu.Onaylandi || r.Durum==RandevuDurumu.Tamamlandi)))
            : db.EvcilHayvanlar.Where(h=>h.SahipId==Kisi);
    public async Task<IActionResult> Index(int? hayvan)
    {
        var q=Erişim().AsNoTracking();
        if(hayvan is not null) q=q.Where(h=>h.Id==hayvan);
        var liste=await q.Include(h=>h.Asilar).OrderBy(h=>h.Ad).ToListAsync();
        if(hayvan is not null && liste.Count==0) return NotFound();
        return View(liste);
    }
    [HttpGet,Authorize(Roles="Admin,Veteriner")] public async Task<IActionResult> Duzenle(int hayvan,int id=0)
    {
        var h=await Erişim().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==hayvan);
        if(h is null) return NotFound();
        var a=id==0 ? new AsiKaydi{EvcilHayvanId=hayvan,YapildigiTarih=DateOnly.FromDateTime(DateTime.Today)} :
            await db.AsiKayitlari.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && x.EvcilHayvanId==hayvan);
        if(a is null) return NotFound();
        ViewBag.HayvanAdi=h.Ad;
        return View(a);
    }
    [HttpPost,Authorize(Roles="Admin,Veteriner")] public async Task<IActionResult> Duzenle(AsiKaydi f)
    {
        var h=await Erişim().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==f.EvcilHayvanId);
        if(h is null) return NotFound();
        var a=f.Id==0 ? new AsiKaydi{EvcilHayvanId=h.Id} :
            await db.AsiKayitlari.SingleOrDefaultAsync(x=>x.Id==f.Id && x.EvcilHayvanId==h.Id);
        if(a is null) return NotFound();
        if(f.YapildigiTarih>DateOnly.FromDateTime(DateTime.Today)) ModelState.AddModelError(nameof(f.YapildigiTarih),"Uygulama tarihi gelecekte olamaz.");
        if(f.SonrakiDoz<=f.YapildigiTarih) ModelState.AddModelError(nameof(f.SonrakiDoz),"Sonraki doz uygulama tarihinden sonra olmalıdır.");
        if(!ModelState.IsValid) {ViewBag.HayvanAdi=h.Ad; return View(f);}
        (a.Ad,a.YapildigiTarih,a.SonrakiDoz)=(f.Ad.Trim(),f.YapildigiTarih,f.SonrakiDoz);
        if(f.Id==0) db.AsiKayitlari.Add(a);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index),new {hayvan=h.Id});
    }
    [HttpPost,Authorize(Roles="Admin,Veteriner")] public async Task<IActionResult> Sil(int id)
    {
        var a=await db.AsiKayitlari.SingleOrDefaultAsync(x=>x.Id==id && Erişim().Any(h=>h.Id==x.EvcilHayvanId));
        if(a is null) return NotFound();
        db.Remove(a);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index),new {hayvan=a.EvcilHayvanId});
    }
}
