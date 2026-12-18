using System.ComponentModel;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using ModelContextProtocol.Server;
namespace VeterinerKlinigi.Services;

[McpServerToolType]
public sealed class KlinikAraclari
{
    [McpServerTool(Name = "veterinerleri_listele", ReadOnly = true), Description("Klinikte randevu alınabilen veterinerlerin kimliklerini listeler.")]
    public static async Task<object> Veterinerler(RandevuServisi servis, int hizmetId=1) =>
        (await servis.Hekimler(hizmetId)).Select(x => new { x.Id, ad = x.UserName }).ToArray();

    [McpServerTool(Name = "musait_saatleri_getir", ReadOnly = true), Description("Belirtilen veterinerin seçilen gündeki boş saatlerini getirir.")]
    public static Task<DateTime[]> Musait(RandevuServisi servis, string veterinerId,
        [Description("Klinik yerel tarihi (YYYY-AA-GG).")] DateOnly gun, int hizmetId=1) => servis.Musait(veterinerId,gun,hizmetId);

    [McpServerTool(Name = "randevu_talebi_olustur"), Description("Üyenin kendi evcil hayvanı için bekleyen randevu oluşturur.")]
    public static async Task<object> Talep(IHttpContextAccessor http, RandevuServisi servis, int evcilHayvanId,
        string veterinerId, [Description("Klinik yerel tarih ve saati; saat dilimi eki kullanmayın.")] DateTime tarihSaat, int hizmetId=1)
    {
        var uye = http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (uye is null) return new { basarili=false, hata="Oturum gerekli." };
        var (id,hata) = await servis.Kaydet(uye,evcilHayvanId,veterinerId,tarihSaat,hizmetId:hizmetId);
        return new { basarili=id.HasValue, randevuId=id, hata };
    }
}
