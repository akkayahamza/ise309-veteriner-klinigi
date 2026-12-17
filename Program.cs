using Microsoft.AspNetCore.Identity;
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
