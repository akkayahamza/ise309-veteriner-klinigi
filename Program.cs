using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);
var data = Path.GetFullPath(builder.Configuration["Clinic:DataPath"] ??
    Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
Directory.CreateDirectory(data);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(data, "keys")));
builder.Services.AddControllersWithViews(o => o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddDbContext<KlinikDb>(o => o.UseSqlite(
    new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = Path.Combine(data, "klinik.db"), ForeignKeys = true }.ToString()));
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<KlinikDb>();
var dersDemosu=builder.Configuration.GetValue<bool>("Clinic:LocalCourseDemo");
if(dersDemosu)
{
    if(!builder.Environment.IsDevelopment() || !string.Equals(builder.Configuration["Clinic:AdminEmail"],
        "b211200036@sakarya.edu.tr",StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Ders demosu için Development ve ders yönetici e-postası gereklidir.");
    builder.WebHost.ConfigureKestrel(o=>o.Listen(IPAddress.Loopback,builder.Configuration.GetValue<int>("Clinic:DemoPort",5093)));
    builder.Services.RemoveAll<IPasswordValidator<IdentityUser>>();
    builder.Services.AddScoped<IPasswordValidator<IdentityUser>,DersDemoParola>();
}
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.AccessDeniedPath = "/Hesap/Yasak";
    o.Events.OnRedirectToLogin = c =>
    {
        if (c.Request.Path.StartsWithSegments("/mcp") || c.Request.Path.StartsWithSegments("/api"))
            c.Response.StatusCode = 401;
        else c.Response.Redirect(c.RedirectUri);
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = c =>
    {
        if (c.Request.Path.StartsWithSegments("/mcp") || c.Request.Path.StartsWithSegments("/api"))
            c.Response.StatusCode = 403;
        else c.Response.Redirect(c.RedirectUri);
        return Task.CompletedTask;
    };
});
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddMcpServer().WithHttpTransport(o => o.Stateless = true).WithTools<KlinikAraclari>();

var app = builder.Build();
await KlinikKurulum.Hazirla(app.Services, app.Configuration);
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapMcp("/mcp").RequireAuthorization(p => p.RequireRole("Uye"));
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
