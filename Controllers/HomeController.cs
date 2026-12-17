using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

public class HomeController(KlinikDb db) : Controller
{
    public async Task<IActionResult> Index()
    {
        if (!User.IsInRole("Uye") || User.FindFirstValue(ClaimTypes.NameIdentifier) is not string uye)
            return View(new KlinikPaneli(false, null));

        var hayvaniVar = await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uye);
        var simdi = DateTime.Now;
        var siradaki = await db.Randevular.AsNoTracking()
            .Where(r => r.EvcilHayvan!.SahipId == uye && r.RandevuTarihi > simdi &&
                r.Durum == RandevuDurumu.Onaylandi)
            .OrderBy(r => r.RandevuTarihi).ThenBy(r => r.Id)
            .Select(r => new SiradakiRandevu(r.EvcilHayvan!.Ad, r.RandevuTarihi))
            .FirstOrDefaultAsync();
        return View(new KlinikPaneli(hayvaniVar, siradaki));
    }
}
