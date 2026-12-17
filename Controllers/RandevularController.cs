using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
namespace VeterinerKlinigi.Controllers;

[Authorize]
public class RandevularController(KlinikDb db,UserManager<IdentityUser> users,RandevuServisi servis) : Controller
{
    private string Kisi => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<Randevu> Gorunur()
    {
        var q = db.Randevular.AsQueryable();
        if (User.IsInRole("Admin")) return q;
        return User.IsInRole("Veteriner") ? q.Where(r=>r.VeterinerId==Kisi) : q.Where(r=>r.EvcilHayvan!.SahipId==Kisi);
    }
    public async Task<IActionResult> Index() =>
        View(await Gorunur().Include(r=>r.EvcilHayvan).Include(r=>r.Veteriner).Include(r=>r.Muayene).OrderByDescending(r=>r.RandevuTarihi).ToListAsync());

    [HttpGet,Authorize(Roles="Uye")] public async Task<IActionResult> Duzenle(int id = 0)
    {
        if (id==0) return View(await Secenekler(new RandevuFormu()));
        var r=await Gorunur().SingleOrDefaultAsync(x=>x.Id==id && x.Durum==RandevuDurumu.Bekliyor);
        if (r is null) return NotFound();
        return View(await Secenekler(new RandevuFormu { Id=r.Id, EvcilHayvanId=r.EvcilHayvanId, VeterinerId=r.VeterinerId, RandevuTarihi=r.RandevuTarihi }));
    }
    [HttpPost,Authorize(Roles="Uye")] public async Task<IActionResult> Duzenle(RandevuFormu f)
    {
        if (ModelState.IsValid)
        {
            var (_,hata)=await servis.Kaydet(Kisi,f.EvcilHayvanId,f.VeterinerId,f.RandevuTarihi!.Value,f.Id);
            if (hata is null) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("",hata);
        }
        return View(await Secenekler(f));
    }
    [HttpGet, Authorize(Roles = "Uye")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Saatler(int hayvan, string veteriner, DateOnly gun, int id = 0)
    {
        if (!ModelState.IsValid || hayvan <= 0 || id < 0 || string.IsNullOrWhiteSpace(veteriner))
            return BadRequest();
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvan && h.SahipId == Kisi))
            return NotFound();
        if (id != 0 && !await Gorunur().AnyAsync(r => r.Id == id && r.Durum == RandevuDurumu.Bekliyor))
            return NotFound();

        var saatler = await servis.SaatDilimleri(veteriner, gun, hayvan, id);
        return Json(saatler.Select(t => new
        {
            saat = t.Zaman.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture),
            dolu = t.Dolu
        }));
    }

    private async Task<RandevuFormu> Secenekler(RandevuFormu f)
    {
        f.Hayvanlar=new SelectList(await db.EvcilHayvanlar.Where(h=>h.SahipId==Kisi).OrderBy(h=>h.Ad).ToListAsync(),"Id","Ad");
        f.Veterinerler=new SelectList((await users.GetUsersInRoleAsync("Veteriner")).OrderBy(u=>u.UserName),"Id","UserName");
        return f;
    }

    [HttpPost,Authorize(Roles="Uye")] public async Task<IActionResult> Iptal(int id)
    {
        var r=await Gorunur().SingleOrDefaultAsync(x=>x.Id==id && x.Durum==RandevuDurumu.Bekliyor);
        if (r is null) return NotFound();
        db.Remove(r);
        return await KaydiBitir();
    }
    [HttpPost,Authorize(Roles="Veteriner")] public async Task<IActionResult> Karar(int id,bool onay)
    {
        var r=await Gorunur().SingleOrDefaultAsync(x=>x.Id==id);
        if (r is null) return NotFound();
        if (!(onay?r.Onayla():r.Reddet())) TempData["Mesaj"]="Bu talep daha önce sonuçlandırılmış.";
        return await KaydiBitir();
    }

    [HttpGet,Authorize(Roles="Veteriner")] public async Task<IActionResult> Muayene(int id)
    {
        var r=await Onayli(id);
        if (r is null) return NotFound();
        return View(new MuayeneFormu { RandevuId=r.Id, Tani=r.Muayene?.Tani??"", Notlar=r.Muayene?.Notlar });
    }
    [HttpPost,Authorize(Roles="Veteriner")] public async Task<IActionResult> Muayene(MuayeneFormu f)
    {
        var r=await Onayli(f.RandevuId);
        if (r is null) return NotFound();
        if (!ModelState.IsValid) return View(f);
        r.Muayene ??= new Muayene { RandevuId=r.Id };
        (r.Muayene.Tani,r.Muayene.Notlar)=(f.Tani.Trim(),f.Notlar?.Trim());
        return await KaydiBitir();
    }
    [HttpPost,Authorize(Roles="Veteriner")] public async Task<IActionResult> MuayeneSil(int id)
    {
        var r=await Onayli(id);
        if (r?.Muayene is null) return NotFound();
        db.Remove(r.Muayene);
        return await KaydiBitir();
    }
    private Task<Randevu?> Onayli(int id) =>
        Gorunur().Include(x=>x.Muayene).SingleOrDefaultAsync(x=>x.Id==id && x.Durum==RandevuDurumu.Onaylandi);
    private async Task<IActionResult> KaydiBitir()
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { TempData["Mesaj"]="Kayıt bu sırada değişti. Listeyi yenileyin."; }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 })
        { TempData["Mesaj"]="Bu randevuya bir muayene zaten kaydedildi."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/api/randevular")]
    public async Task<IActionResult> Api([FromQuery] RandevuDurumu? durum,[FromQuery] DateOnly? gun)
    {
        if (!ModelState.IsValid || (durum.HasValue && !Enum.IsDefined(durum.Value)) || gun == DateOnly.MaxValue)
            return BadRequest("Geçersiz durum veya tarih.");
        var q=Gorunur().AsNoTracking();
        if (durum.HasValue) q=q.Where(r=>r.Durum==durum.Value);
        if (gun.HasValue)
        {
            var bas=gun.Value.ToDateTime(TimeOnly.MinValue); var son=bas.AddDays(1);
            q=q.Where(r=>r.RandevuTarihi>=bas && r.RandevuTarihi<son);
        }
        var satirlar=await q.OrderBy(r=>r.RandevuTarihi).Take(100)
            .Select(r=>new {r.Id,hayvan=r.EvcilHayvan!.Ad,r.RandevuTarihi,r.Durum}).ToListAsync();
        return Json(satirlar.Select(r=>new {r.Id,r.hayvan,r.RandevuTarihi,durum=r.Durum.ToString()}));
    }
}
