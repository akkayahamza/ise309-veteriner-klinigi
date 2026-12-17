using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Data;

public static class KlinikKurulum
{
    public static async Task Hazirla(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<KlinikDb>().Database.EnsureCreatedAsync();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var ad in new[] { "Admin", "Veteriner", "Uye" })
            if (!await roles.RoleExistsAsync(ad)) Kontrol(await roles.CreateAsync(new IdentityRole(ad)));
        var users = sp.GetRequiredService<UserManager<IdentityUser>>();
        var email = config["Clinic:AdminEmail"];
        var password = config["Clinic:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) ||
            (await users.GetUsersInRoleAsync("Admin")).Count != 0) return;
        if (await users.FindByEmailAsync(email) is not null)
            throw new InvalidOperationException("İlk yönetici için kullanılmamış bir e-posta seçin.");
        var admin = new IdentityUser { UserName = email, Email = email };
        Kontrol(await users.CreateAsync(admin, password));
        Kontrol(await users.AddToRoleAsync(admin, "Admin"));
    }
    private static void Kontrol(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
