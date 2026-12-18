using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
namespace VeterinerKlinigi.Controllers;

[Authorize(Roles="Uye")]
public class HayvanlarController(KlinikDb db) : Controller
{
    private string Uye => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<EvcilHayvan> Kendi => db.EvcilHayvanlar.Where(h => h.SahipId == Uye);
    public async Task<IActionResult> Index() =>
        View(await Kendi.Include(h => h.Randevular).ThenInclude(r => r.Muayene).OrderBy(h=>h.Ad).ToListAsync());

    [HttpGet] public async Task<IActionResult> Duzenle(int id = 0)
    {
        if (id == 0) return View(new HayvanFormu());
        var h = await Kendi.SingleOrDefaultAsync(x=>x.Id==id);
        return h is null ? NotFound() : View(new HayvanFormu { Id=h.Id, Ad=h.Ad, Tur=h.Tur, Irk=h.Irk, Kilo=h.Kilo, DogumTarihi=h.DogumTarihi });
    }
    [HttpPost] public async Task<IActionResult> Duzenle(HayvanFormu f)
    {
        if (f.DogumTarihi > DateOnly.FromDateTime(DateTime.Today)) ModelState.AddModelError(nameof(f.DogumTarihi),"Doğum tarihi gelecekte olamaz.");
        if (!ModelState.IsValid) return View(f);
        var h = f.Id == 0 ? new EvcilHayvan { SahipId=Uye } : await Kendi.SingleOrDefaultAsync(x=>x.Id==f.Id);
        if (h is null) return NotFound();
        (h.Ad,h.Tur,h.Irk,h.Kilo,h.DogumTarihi)=(f.Ad.Trim(),f.Tur.Trim(),f.Irk?.Trim(),f.Kilo,f.DogumTarihi);
        if (f.Id==0) db.EvcilHayvanlar.Add(h);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> Sil(int id)
    {
        var h = await Kendi.Include(x=>x.Randevular).SingleOrDefaultAsync(x=>x.Id==id);
        if (h is null) return NotFound();
        if (h.Randevular.Count != 0) TempData["Mesaj"]="Randevu geçmişi olan evcil hayvan silinemez.";
        else
        {
            db.Remove(h);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { TempData["Mesaj"]="Randevu geçmişi olan evcil hayvan silinemez."; }
        }
        return RedirectToAction(nameof(Index));
    }
}
