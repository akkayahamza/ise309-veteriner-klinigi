# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci:** B211200036 · Hamza Akkaya
- **Ders grubu:** ISE309 Web Programlama · 1. Öğretim A Grubu
- **GitHub:** [akkayahamza/ise309-veteriner-klinigi](https://github.com/akkayahamza/ise309-veteriner-klinigi)

ISE309 Web Programlama projesi. Tek bir klinikte evcil hayvan kaydı, randevu takibi ve muayene geçmişi. ASP.NET Core MVC, .NET 10, EF Core, SQLite, ASP.NET Core Identity ve MCP C# SDK kullanır.

## Çalıştırma

.NET 10 SDK ve PowerShell 7 gerekir. Proje klasöründe:

```powershell
# İlk yönetici hesabı için, yalnızca ilk çalıştırmada:
$env:Clinic__AdminEmail = Read-Host "Yönetici e-postası"
$env:Clinic__AdminPassword = Read-Host "Yönetici parolası" -MaskInput
.\Calistir.ps1
# Sunucu kapandıktan sonra, aynı terminalde:
Remove-Item Env:Clinic__AdminPassword
```

[Uygulamayı aç](http://127.0.0.1:5093). İlk açılışta SQLite dosyası ve Identity rolleri otomatik oluşur. Yönetici parolası kaynak kodunda tutulmaz; mevcut yöneticiye başlangıç ayarından yeniden parola atanmaz. `Calistir.ps1`, varsa `D:\ISE309-Tools\dotnet\dotnet.exe` kullanır; diğer makinelerde PATH'teki `dotnet` yeterlidir. Paket ve geçici dosyalar `.local/`, veritabanı ve anahtarlar `App_Data/` içindedir. Bu klasörler Git'e dahil değildir. Veritabanı yolu gerekirse `Clinic__DataPath` ile değiştirilebilir.

## Roller ve örnek gösterim

1. **Admin** ile gir, **Veteriner ekle** menüsünden bir veteriner hesabı aç. Yönetici tüm randevuları görebilir.
2. Çıkıp **Üye ol** ile yeni bir üye oluştur. **Evcil hayvanlarım** ekranından bir hayvan ekle. **Randevular** ekranından veteriner ve boş bir saat seç. Talep **Bekliyor** görünür; üye kendi bekleyen talebini düzenleyebilir veya silebilir.
3. Aynı veteriner ve aynı saat için ikinci talebin reddedildiğini göster. Aynı hayvanın aynı saatte başka bir veterinere atanması da engellenir. Reddedilen talebin saati tekrar kullanılabilir.
4. **Veteriner** hesabıyla gir ve kendine atanmış talebi onayla veya reddet. Onaylı kayıt için tanı ve muayene notu ekle. Üye kendi hayvanının muayene geçmişini görür.

Randevular klinik saatine göre 09.00–16.30 arasında, 30 dakikalık dilimlerle ve 90 günlük pencere içinde alınır. Dolu dilimler görünür ancak seçilemez. Çakışma hem uygulama kontrolü hem veritabanındaki benzersiz indekslerle engellenir. Muayene randevuya bire bir bağlıdır; geçmişi olan hayvan yanlışlıkla silinmesin diye silme engellenir.

## Veri modeli ve ekranlar

![ER diyagramı](docs/er.svg)

- Bir üye birden fazla evcil hayvan kaydedebilir. `EvcilHayvanlar.SahipId`, hayvanı üyenin `AspNetUsers` kaydına bağlar.
- Bir hayvanın birden fazla randevusu olabilir. Her randevu `EvcilHayvanId` ile hayvana, `VeterinerId` ile görevli hekimin kullanıcı kaydına bağlanır.
- Her randevunun en fazla bir muayenesi vardır. `Muayeneler.RandevuId` benzersizdir; tanı ve notlar bu tabloda tutulur.
- Identity, kullanıcılarla roller arasındaki ilişkiyi `AspNetUserRoles` tablosunda saklar. Üye ve hekim görünürlüğü bu roller ve ilgili kayıt bağlantılarıyla sınırlandırılır.

| Ana sayfa | Randevu ve muayene |
|---|---|
| ![Ana sayfa](docs/ana-sayfa.png) | ![Onaylı randevu ve muayene](docs/randevu-muayene.png) |

[Randevu formu ve talep rehberi](docs/randevu-formu.png)

## REST API

Oturum gereklidir. Tarayıcıda giriş yaptıktan sonra aynı tarayıcıda aç:

```http
GET /api/randevular?durum=Onaylandi&gun=2026-12-19
```

İzole test veritabanında bu sorgunun döndürdüğü örnek yanıt (`200 OK`):

```json
[
  {
    "id": 1,
    "hayvan": "Misket",
    "randevuTarihi": "2026-12-19T10:00:00",
    "durum": "Onaylandi"
  }
]
```

Sorguya uyan görünür kayıt yoksa `[]` döner. Kendi denemende tarihi oluşturduğun randevunun gününe göre değiştir. `durum` (`Bekliyor`, `Onaylandi`, `Reddedildi`) ve `gun` ayrı ayrı isteğe bağlıdır. LINQ filtreleri sorgu veritabanında çalıştırılmadan önce uygulanır. Üye yalnız kendi, veteriner yalnız atanmış kayıtları görür; admin tüm kayıtları görebilir. Geçersiz parametre 400, oturumsuz istek 401 döner.

## MCP

Yerel adres: `http://127.0.0.1:5093/mcp`. Streamable HTTP kullanılır. Araçlar yalnızca oturum açmış **Üye** için erişilebilir. Yerel denemede üye oturumunun çerezini MCP istemcisinin `Cookie` başlığına ekle. Çerezi paylaşma veya Git'e koyma.

Önce `initialize`, ardından `notifications/initialized` ve `tools/list` gönder. İstemcinin `Accept` başlığı `application/json, text/event-stream` içermeli. Örnek `tools/call` mesajları:

```json
{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"veterinerleri_listele","arguments":{}}}
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"musait_saatleri_getir","arguments":{"veterinerId":"<gerçek-id>","gun":"2026-12-18"}}}
{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"randevu_talebi_olustur","arguments":{"evcilHayvanId":1,"veterinerId":"<gerçek-id>","tarihSaat":"2026-12-18T10:00"}}}
```

Veteriner kimliğini ilk aracın çıktısından, hayvan kimliğini kendi kaydından al. Örnek tarihler yerine boş ve ileri bir saat seç. Son araç **SQLite'a yazar** ve MVC formuyla aynı çakışma ve sahiplik kontrollerini kullanır.

PowerShell MCP test istemcisiyle üç araç da ayrı bir SQLite veritabanında çağrıldı. Aşağıdaki kayıt sunucudan gelen yanıtları gösterir. Son çağrının oluşturduğu randevu REST ile de okundu.

![PowerShell MCP istemcisinden üç araç çağrısı ve sunucunun yanıtları](docs/mcp-istemci.png)

## Doğrulama

```powershell
.\Calistir.ps1 -SadeceDerle
.\qa\Dogrula.ps1
```

Testler ayrı bir SQLite veritabanında çalışır: hesap rolleri, kayıt sahipliği, çakışma, muayene, LINQ filtreli REST, üç MCP aracının çağrılması ve yazılan talebin REST'ten okunması. Çalışan uygulamanın verisine dokunmaz.

## Mevcut kapsam

Bu sürüm, tek klinikte sabit çalışma saatleriyle randevu ve muayene akışını kapsar. Hizmet kataloğu (süre ve ücret), hekime özel müsaitlik ve aşı kaydı yönetimi ayrı modüller olarak uygulanmamıştır.
