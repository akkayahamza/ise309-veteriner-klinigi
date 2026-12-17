using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
namespace VeterinerKlinigi.Controllers;

public class HesapController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn) : Controller
{
    [HttpGet] public IActionResult Giris() => View("Form",new GirisFormu());
    [HttpPost] public async Task<IActionResult> Giris(GirisFormu form)
    {
        if (ModelState.IsValid && (await signIn.PasswordSignInAsync(form.Email,form.Parola,false,true)).Succeeded)
            return RedirectToAction("Index","Home");
        if (ModelState.IsValid) ModelState.AddModelError("","Giriş yapılamadı. E-posta ve parolayı kontrol edin.");
        return View("Form",form);
    }

    [HttpGet] public IActionResult Kayit() => View("Form",new GirisFormu());
    [HttpPost] public Task<IActionResult> Kayit(GirisFormu form) => Olustur(form,"Uye");
    [HttpGet, Authorize(Roles="Admin")] public IActionResult VeterinerEkle() => View("Form",new GirisFormu());
    [HttpPost, Authorize(Roles="Admin")] public Task<IActionResult> VeterinerEkle(GirisFormu form) => Olustur(form,"Veteriner");

    private async Task<IActionResult> Olustur(GirisFormu form,string rol)
    {
        if (!ModelState.IsValid) return View("Form",form);
        var user = new IdentityUser { UserName=form.Email, Email=form.Email };
        var result = await users.CreateAsync(user,form.Parola);
        if (result.Succeeded)
        {
            var role = await users.AddToRoleAsync(user,rol);
            if (role.Succeeded)
            {
                if (rol == "Uye") await signIn.SignInAsync(user,false);
                TempData["Mesaj"] = "Hesap oluşturuldu.";
                return RedirectToAction("Index","Home");
            }
            await users.DeleteAsync(user);
            result = role;
        }
        foreach (var e in result.Errors) ModelState.AddModelError("",e.Description);
        return View("Form",form);
    }
    [HttpPost,Authorize] public async Task<IActionResult> Cikis()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index","Home");
    }
    [HttpGet] public IActionResult Yasak() => StatusCode(403,"Bu sayfaya erişim yetkiniz yok.");
}
