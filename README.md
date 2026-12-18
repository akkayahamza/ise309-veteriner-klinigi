# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci:** B211200036 · Hamza Akkaya
- **Ders grubu:** ISE309 Web Programlama · 1. Öğretim A Grubu
- **GitHub:** [akkayahamza/ise309-veteriner-klinigi](https://github.com/akkayahamza/ise309-veteriner-klinigi)

ISE309 Web Programlama projesi. Tek bir klinikte hizmet kataloğu, hekim takvimi, evcil hayvan dosyaları, aşı kayıtları, randevular ve muayene geçmişi. ASP.NET Core MVC, .NET 10, EF Core, SQLite, ASP.NET Core Identity, MCP C# SDK, Bootstrap 5 Grid ve jQuery doğrulama kullanır.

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

### Ders sunumu

```powershell
.\Calistir.ps1 -DersDemosu
```

Bu seçenek yalnızca `127.0.0.1` üzerinde dinler ve normal verilerden ayrı `App_Data/ders-demo/` klasörünü kullanır. Yönergedeki parola terminale gizli olarak yazılır; depoda tutulmaz. Yönetici e-postası `b211200036@sakarya.edu.tr`. İlk açılışta EF Core migration’ları uygulanır; normal çalıştırmada mevcut Identity ve klinik kayıtları korunur.

## Roller ve örnek gösterim

1. **Admin** ile gir. **Klinik yönetimi** altında açılış ve kapanışı ayarla. En az bir hizmet için ücret ve süre gir (örneğin 45 dakikalık diş bakımı). **Veteriner ekle** ile hekim hesabı aç; hekim kaydında uzmanlık, verebildiği hizmetler ve haftalık müsaitliği belirle.
2. **Üye ol** ile bir hesap oluştur. **Evcil hayvanlarım** ekranında tür, ırk, doğum tarihi ve kilo bilgilerini kaydet. Bu bilgiler yeni veya düzenlenen kayıtlarda zorunludur. **Randevular** ekranında hayvanı, hizmeti, uygun hekimi ve saati seç. Talep **Bekliyor** olarak oluşur. Üye kendi bekleyen talebini düzenleyebilir veya silebilir.
3. 10.00’da başlayan 45 dakikalık talep varken 10.30’u dene: saat görünür ama seçilemez. 10.45, başka engel yoksa seçilebilir. Hizmetin adı, ücreti ve süresi randevuda saklanır; sonradan katalog değişse de eski kayıt değişmez.
4. **Admin** veya atanmış **Veteriner** ile talebi onayla ya da reddet. Randevu süresi bitince atanmış veteriner **Randevuyu tamamla** der ve ardından muayene ve tanı notu ekleyebilir. **Aşı kayıtları** ekranında aşı adı, uygulama tarihi ve sonraki doz tarihini gir. Yeni ve düzenlenen kayıtlarda bu alanlar zorunlu; eksik eski kayıtlara tahmini bilgi yazılmaz. Üye yalnızca kendi hayvanının aşı ve muayene geçmişini görür.

**Sunum için iki randevu hazırla.** İlkinde yeni talebi, saat çakışmasını ve onayı göster. Muayene için aynı hekime atanmış, önceden onaylanmış ve bitiş saati geçmiş ayrı bir demo randevusunu aç. Veteriner olarak **Randevuyu tamamla**'ya bas, tanı ve notu kaydet. Son olarak üye hesabından sonucu göster. Yeni randevunun bitmesini sunum sırasında bekleme.

Saatler klinik ve hekim mesaisinin kesişimine, hizmetin süresine ve mevcut randevulara göre hesaplanır. Tarih seçimi 90 günle sınırlıdır. Klinik yine 09.00–17.00 ve genel muayene kaydıyla açılır; admin bu ayarları değiştirebilir.

## Veri modeli ve ekranlar

![ER diyagramı](docs/er.svg)

- Bir üye birden fazla evcil hayvan kaydedebilir. `EvcilHayvanlar.SahipId`, hayvanı üyenin `AspNetUsers` kaydına bağlar.
- Bir hayvanın birden fazla randevusu olabilir. Her randevu `EvcilHayvanId` ile hayvana, `VeterinerId` ile görevli hekimin kullanıcı kaydına bağlanır.
- Her randevunun en fazla bir muayenesi vardır. `Muayeneler.RandevuId` benzersizdir; tanı ve notlar bu tabloda tutulur.
- `HekimProfilleri` uzmanlığı, `HekimHizmetleri` hekimin verebildiği hizmetleri, `HekimSaatleri` haftalık çalışma aralıklarını saklar. Klinik saatleri `KlinikSaatleri` tablosundadır.
- `AsiKayitlari` bir evcil hayvana bağlıdır. `Randevular` ise hizmet adı, ücret ve süreyi randevu anındaki değerleriyle saklar.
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
    "durum": "Onaylandi",
    "hizmetAdi": "Genel muayene",
    "sureDakika": 30,
    "ucret": 0
  }
]
```

Sorguya uyan görünür kayıt yoksa `[]` döner. Kendi denemende tarihi oluşturduğun randevunun gününe göre değiştir. `durum` (`Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`) ve `gun` ayrı ayrı isteğe bağlıdır. LINQ filtreleri ortak `RandevuServisi` içinde uygulanır; API, `RandevuDto` listesi döndürür. MVC ve MCP randevu akışı da aynı servisi kullanır. Üye yalnız kendi, veteriner yalnız atanmış kayıtları görür; admin tüm kayıtları görebilir. Geçersiz parametre 400, oturumsuz istek 401 döner.

## MCP

Yerel adres: `http://127.0.0.1:5093/mcp`. Streamable HTTP kullanılır. Araçlar yalnızca oturum açmış **Üye** için erişilebilir. Yerel denemede üye oturumunun çerezini MCP istemcisinin `Cookie` başlığına ekle. Çerezi paylaşma veya Git'e koyma.

Önce `initialize`, ardından `notifications/initialized` ve `tools/list` gönder. İstemcinin `Accept` başlığı `application/json, text/event-stream` içermeli. Örnek `tools/call` mesajları:

```json
{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"veterinerleri_listele","arguments":{}}}
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"musait_saatleri_getir","arguments":{"veterinerId":"<veteriner-id>","gun":"<ileri-tarih>"}}}
{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"randevu_talebi_olustur","arguments":{"evcilHayvanId":1,"veterinerId":"<veteriner-id>","tarihSaat":"<boş-tarih-saat>"}}}
```

Üç araçta da gerektiğinde `hizmetId` verilebilir; örneklerde varsayılan genel muayene kullanılır. `<veteriner-id>` ilk aracın çıktısından, `evcilHayvanId` kendi hayvan kaydından alınır (örnekte `1`). `<ileri-tarih>` yerine `YYYY-MM-DD` biçiminde gelecek bir gün gir. Son çağrıda `<boş-tarih-saat>` yerine ikinci aracın döndürdüğü **boş bir başlangıç saatini** `YYYY-MM-DDTHH:mm` biçiminde kullan. Son araç **SQLite'a yazar** ve MVC formuyla aynı çakışma ve sahiplik kontrollerini kullanır.

PowerShell MCP test istemcisiyle üç araç da ayrı bir SQLite veritabanında çağrıldı. Aşağıdaki kayıt sunucudan gelen yanıtları gösterir. Son çağrının oluşturduğu randevu REST ile de okundu.

![PowerShell MCP istemcisinden üç araç çağrısı ve sunucunun yanıtları](docs/mcp-istemci.png)

## Doğrulama

```powershell
.\Calistir.ps1 -SadeceDerle
.\qa\Dogrula.ps1
```

Testler ayrı bir SQLite veritabanında çalışır. Randevu tamamlama kontrolü için Node.js 22.13 veya üzeri (yerleşik SQLite modülü) gerekir. Roller, kayıt sahipliği, aşı ekleme/düzenleme/silme, 45 dakikalık aralıkta MVC ve MCP çakışması, süre ve ücretin geçmiş randevuda korunması, LINQ filtreli REST ve üç MCP çağrısı kontrol edilir. Çalışan uygulamanın verisine dokunulmaz.
