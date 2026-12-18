param([switch]$Gorsel, [string]$Sdk = 'D:\ISE309-Tools\dotnet\dotnet.exe', [int]$Port = 5193, [string]$AppPath)
$ErrorActionPreference='Stop'
if (-not (Test-Path -LiteralPath $Sdk)) { $Sdk = (Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source }
$root=Split-Path $PSScriptRoot
$qa=Join-Path $root ('.local\qa-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $qa -Force | Out-Null
$env:TEMP=$qa; $env:TMP=$qa
$base="http://127.0.0.1:$Port"
$suffix=[Guid]::NewGuid().ToString('N').Substring(0,16)
$admin="admin-$suffix@example.test"
$vet="veteriner@example.test"
$uye="uye-$suffix@example.test"
$ikinci="diger-$suffix@example.test"
$parola="Test!8-$([Guid]::NewGuid().ToString('N'))"
$env:Clinic__DataPath=Join-Path $qa 'data'
$env:Clinic__AdminEmail=$admin
$env:Clinic__AdminPassword=$parola
$app=if ($AppPath) { (Resolve-Path $AppPath).Path } else { Join-Path $root 'bin\Debug\net10.0\VeterinerKlinigi.dll' }
$p=Start-Process -FilePath $Sdk -ArgumentList @($app,'--urls',$base) -WorkingDirectory $root -WindowStyle Hidden -PassThru -RedirectStandardOutput "$qa\app.log" -RedirectStandardError "$qa\error.log"
function Kontrol($kosul,$mesaj) { if (-not $kosul) {throw $mesaj}; Write-Output "OK: $mesaj" }
function Sayfa($s,$path) { Invoke-WebRequest "$base$path" -WebSession $s -SkipHttpErrorCheck -TimeoutSec 8 }
function Post($s,$path,$sayfa,$form) {
    $html=(Sayfa $s $sayfa).Content
    $token=[regex]::Match($html,'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
    if(-not $token){throw "Doğrulama alanı bulunamadı: $sayfa"}
    $form['__RequestVerificationToken']=[System.Net.WebUtility]::HtmlDecode($token)
    Invoke-WebRequest "$base$path" -WebSession $s -Method Post -Body $form -SkipHttpErrorCheck -TimeoutSec 8
}
function Mcp($s,$method,$id,$params,$version='2025-11-25') {
    $b=@{jsonrpc='2.0';method=$method;params=$params}; if($null -ne $id){$b['id']=$id}
    $res=Invoke-WebRequest "$base/mcp" -WebSession $s -Method Post -ContentType 'application/json' -Headers @{Accept='application/json, text/event-stream';'MCP-Protocol-Version'=$version} -Body ($b|ConvertTo-Json -Depth 12 -Compress) -SkipHttpErrorCheck -TimeoutSec 8
    $raw=$res.Content
    if ($raw -match '(?m)^data: (\{.*\})\r?$') {$raw=$Matches[1]}
    if ([string]::IsNullOrWhiteSpace($raw)){return $null}
    return $raw | ConvertFrom-Json
}
try {
    for ($i=0; $i -lt 30; $i++) {
        try { if ((Invoke-WebRequest $base -TimeoutSec 1).StatusCode -eq 200) {break} } catch {Start-Sleep -Milliseconds 500}
    }
    $a=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $v=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $u=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $x=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $anon=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    Kontrol ((Sayfa $anon '/api/randevular').StatusCode -eq 401) 'Oturumsuz REST isteği reddedildi'
    Kontrol ((Post $a '/Hesap/Giris' '/Hesap/Giris' @{Email=$admin;Parola=$parola}).Content.Contains('Veteriner ekle')) 'Admin oturumu'
    Kontrol ((Post $a '/Hesap/VeterinerEkle' '/Hesap/VeterinerEkle' @{Email=$vet;Parola=$parola}).Content.Contains('Hesap olu')) 'Admin veteriner oluşturdu'
    Kontrol ((Post $v '/Hesap/Giris' '/Hesap/Giris' @{Email=$vet;Parola=$parola}).Content.Contains($vet)) 'Veteriner oturumu'
    Kontrol ((Post $u '/Hesap/Kayit' '/Hesap/Kayit' @{Email=$uye;Parola=$parola}).Content.Contains('Evcil hayvanlarım')) 'Üye kaydı ve oturumu'
    $null=Post $x '/Hesap/Kayit' '/Hesap/Kayit' @{Email=$ikinci;Parola=$parola}
    Kontrol ((Sayfa $u '/Hesap/VeterinerEkle').StatusCode -eq 403) 'Üye admin ekranına erişemedi'
    $eksik=Post $u '/Hayvanlar/Duzenle' '/Hayvanlar/Duzenle' @{Id=0;Ad='Eksik';Tur='Kedi'}
    Kontrol ($eksik.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Hayvanlar/Duzenle' -and -not (Sayfa $u '/Hayvanlar').Content.Contains('Eksik')) 'Zorunlu hayvan alanları sunucuda doğrulandı'
    $hayvan=Post $u '/Hayvanlar/Duzenle' '/Hayvanlar/Duzenle' @{Id=0;Ad='Misket';Tur='Kedi';Irk='Tekir';Kilo='4';DogumTarihi='2024-01-01'}
    Kontrol ($hayvan.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Hayvanlar' -and $hayvan.Content.Contains('Misket')) 'Üye hayvan kaydetti'
    $null=Post $x '/Hayvanlar/Duzenle' '/Hayvanlar/Duzenle' @{Id=0;Ad='Boncuk';Tur='Köpek';Irk='Terrier';Kilo='7';DogumTarihi='2023-01-01'}
    $sel=(Sayfa $u '/Randevular/Duzenle').Content
    $vetId=[regex]::Match($sel,'value="([^"]+)">'+[regex]::Escape($vet)+'</option>').Groups[1].Value
    Kontrol ($vetId.Length -gt 0) 'Veteriner randevu formunda görünüyor'
    $gun=(Get-Date).Date.AddDays(1).ToString('yyyy-MM-dd')
    $zaman=$gun+'T10:00'; $ikinciZaman=$gun+'T11:00'
    $talep=(Post $u '/Randevular/Duzenle' '/Randevular/Duzenle' @{Id=0;EvcilHayvanId=1;VeterinerId=$vetId;RandevuTarihi=$zaman}).Content
    Kontrol ($talep.Contains('Bekliyor')) 'Üye bekleyen randevu oluşturdu'
    $cakisma=(Post $x '/Randevular/Duzenle' '/Randevular/Duzenle' @{Id=0;EvcilHayvanId=2;VeterinerId=$vetId;RandevuTarihi=$zaman}).Content
    Kontrol ([Net.WebUtility]::HtmlDecode($cakisma).Contains('çakışan randevu')) 'Aynı veteriner ve saat ikinci talebe kapalı'
    Kontrol ((Sayfa $x '/Hayvanlar/Duzenle/1').StatusCode -eq 404) 'Başka üyenin hayvan kaydı ayrı'
    $once=(Sayfa $v "/api/randevular?durum=Bekliyor&gun=$gun").Content | ConvertFrom-Json -NoEnumerate
    Kontrol ($once.Count -eq 1) 'LINQ durum ve tarih filtresi bir kayıt buldu'
    Kontrol (((Sayfa $x '/api/randevular').Content -eq '[]')) 'REST başka üyenin randevusunu göstermedi'
    Kontrol ((Post $v '/Randevular/Karar/1' '/Randevular' @{onay='true'}).Content -match 'Onayland') 'Veteriner randevuyu onayladı'
    Kontrol ((Sayfa $v '/Randevular/Muayene/1').StatusCode -eq 404 -and
        (Post $v '/Randevular/Muayene' '/Randevular' @{RandevuId=1;Tani='Erken'}).StatusCode -eq 404 -and
        (Post $v '/Randevular/Tamamla/1' '/Randevular' @{}).StatusCode -eq 400) 'Saatinden önce randevu tamamlanamadı ve muayene kaydedilemedi'
    Kontrol ((Post $u '/Randevular/Tamamla/1' '/Randevular' @{}).StatusCode -eq 403) 'Üye randevuyu tamamlayamadı'
    Kontrol ((Sayfa $u '/api/randevular?durum=999').StatusCode -eq 400) 'REST geçersiz durum filtresini reddetti'
    $init=Mcp $u 'initialize' 1 @{protocolVersion='2025-11-25';capabilities=@{};clientInfo=@{name='ise309-qa';version='1.0'}}
    Kontrol ($null -ne $init.result.serverInfo) 'MCP initialize başarılı'
    $ver=$init.result.protocolVersion
    $null=Mcp $u 'notifications/initialized' $null @{} $ver
    $list=Mcp $u 'tools/list' 2 @{} $ver
    Kontrol ($list.result.tools.Count -eq 3) 'Üç MCP aracı listelendi'
    $rv=Mcp $u 'tools/call' 3 @{name='veterinerleri_listele';arguments=@{}} $ver
    Kontrol ($null -eq $rv.error -and -not $rv.result.isError -and (($rv.result|ConvertTo-Json -Depth 10) -match [regex]::Escape($vetId))) 'Veteriner MCP aracı veri döndürdü'
    $musait=Mcp $u 'tools/call' 4 @{name='musait_saatleri_getir';arguments=@{veterinerId=$vetId;gun=$gun}} $ver
    Kontrol ($null -eq $musait.error -and -not $musait.result.isError -and (($musait.result|ConvertTo-Json -Depth 10) -match '11:00')) 'Müsait saat MCP aracı boş saat döndürdü'
    $yaz=Mcp $u 'tools/call' 5 @{name='randevu_talebi_olustur';arguments=@{evcilHayvanId=1;veterinerId=$vetId;tarihSaat=$ikinciZaman}} $ver
    Kontrol ($null -eq $yaz.error -and -not $yaz.result.isError -and ((Sayfa $u '/api/randevular?durum=Bekliyor').Content -match '11:00')) 'Yazan MCP aracı kalıcı talep oluşturdu'
    $url="/Randevular/Saatler?veteriner=$vetId&gun=$gun&hayvan=1"
    $saat=(Sayfa $u $url).Content | ConvertFrom-Json -NoEnumerate
    Kontrol ($saat.Count -eq 16 -and ($saat | Where-Object saat -eq '10:00').dolu -eq $true -and ($saat | Where-Object saat -eq '11:00').dolu -eq $true -and ($saat | Where-Object saat -eq '11:30').dolu -eq $false) 'Randevu listesi dolu ve boş saatleri doğru işaretledi'
    $duzenle=(Sayfa $u "$url&id=2").Content | ConvertFrom-Json -NoEnumerate
    Kontrol (($duzenle | Where-Object saat -eq '11:00').dolu -eq $false) 'Bekleyen randevunun kendi saati düzenlemede seçilebilir'
    Kontrol ((Sayfa $x $url).StatusCode -eq 404) 'Başka üyenin hayvanı için saat sorgulanamaz'
    Kontrol ([Net.WebUtility]::HtmlDecode((Sayfa $u '/').Content).Contains('SIRADAKİ RANDEVU')) 'Üye paneli yaklaşan onaylı randevuyu gösterir'
    Kontrol ((Post $u '/Randevular/Iptal/2' '/Randevular' @{}).StatusCode -eq 200 -and (Sayfa $u '/api/randevular?durum=Bekliyor').Content -eq '[]') 'Üye bekleyen talebi sildi'
    Kontrol ((Sayfa $u '/Klinik').StatusCode -eq 403) 'Üye klinik yönetimine erişemedi'
    Kontrol ((Post $a '/Klinik/Hizmet' '/Klinik/Hizmet' @{Id=0;Ad='Dis bakimi';Sure=45;Ucret='150.50'}).Content.Contains('Dis bakimi')) 'Admin fiyatlı 45 dakikalık hizmet oluşturdu'
    $hekim=(Sayfa $a "/Klinik/Hekim/$vetId")
    Kontrol ($hekim.StatusCode -eq 200 -and $hekim.Content.Contains('Hizmetler')) 'Hekim profili formu açıldı'
    $ayar=@{VeterinerId=$vetId;Ad='Vet Deneme';Uzmanlik='Dis';'Hizmetler[0]'='1';'Hizmetler[1]'='2'}
    for($d=0;$d -lt 7;$d++){
        $ayar["Gunler[$d].Acik"] = if ($d -eq [int](Get-Date).Date.AddDays(1).DayOfWeek) {'true'} else {'false'}
        $ayar["Gunler[$d].Baslangic"]='09:00'; $ayar["Gunler[$d].Bitis"]='16:30'
    }
    $hesap=Post $a '/Klinik/Hekim' "/Klinik/Hekim/$vetId" $ayar
    Kontrol ($hesap.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Klinik') 'Hekime hizmet, uzmanlık ve güne özel müsaitlik atandı'
    $uygun=(Sayfa $u '/Randevular/Hekimler?hizmetId=2').Content | ConvertFrom-Json -NoEnumerate
    Kontrol ($uygun.Count -eq 1 -and $uygun[0].id -eq $vetId) 'Hizmet için yalnızca yetkili hekim listelendi'
    $kapali=(Get-Date).Date.AddDays(2).ToString('yyyy-MM-dd')
    $bos=(Sayfa $u "/Randevular/Saatler?veteriner=$vetId&gun=$kapali&hayvan=1&hizmetId=2").Content
    Kontrol ($bos -eq '[]') 'Hekimin kapalı gününde saat dönmedi'
    $uzun=Post $u '/Randevular/Duzenle' '/Randevular/Duzenle' @{Id=0;EvcilHayvanId=1;VeterinerId=$vetId;HizmetId=2;RandevuTarihi=($gun+'T13:00')}
    Kontrol ($uzun.Content.Contains('Dis bakimi') -and $uzun.Content.Contains('45 dk')) '45 dakikalık randevu kaydedildi ve detayları gösterildi'
    $dilim=(Sayfa $u "/Randevular/Saatler?veteriner=$vetId&gun=$gun&hayvan=1&hizmetId=2").Content | ConvertFrom-Json -NoEnumerate
    Kontrol (($dilim | Where-Object saat -eq '13:30').dolu -and -not ($dilim | Where-Object saat -eq '13:45').dolu) '13.30 dolu, 13.45 bitiş sınırı seçilebilir'
    $ret=Post $x '/Randevular/Duzenle' '/Randevular/Duzenle' @{Id=0;EvcilHayvanId=2;VeterinerId=$vetId;HizmetId=2;RandevuTarihi=($gun+'T13:30')}
    Kontrol ([Net.WebUtility]::HtmlDecode($ret.Content).Contains('çakışan randevu')) 'MVC 45 dakikalık aralıkta çakışmayı engelledi'
    $mret=Mcp $u 'tools/call' 6 @{name='randevu_talebi_olustur';arguments=@{evcilHayvanId=1;veterinerId=$vetId;tarihSaat=($gun+'T13:30');hizmetId=2}} $ver
    Kontrol ((($mret.result.content[0].text | ConvertFrom-Json).basarili) -eq $false) 'MCP aynı çakışmayı engelledi'
    $null=Post $a '/Klinik/Hizmet' '/Klinik/Hizmet/2' @{Id=2;Ad='Dis bakimi';Sure=60;Ucret=200}
    $snap=((Sayfa $u '/api/randevular?durum=Bekliyor').Content|ConvertFrom-Json -NoEnumerate)[0]
    Kontrol ($snap.hizmetAdi -eq 'Dis bakimi' -and $snap.sureDakika -eq 45 -and $snap.ucret -eq 150.50) 'Hizmet değişince kayıtlı fiyat ve süre değişmedi'
    $null=Post $a '/Randevular/Karar/3' '/Randevular' @{onay='true'}
    Kontrol ((Sayfa $u '/api/randevular?durum=Bekliyor').Content -eq '[]') 'Admin atanan talebi onayladı'
    $bugun=(Get-Date).Date.ToString('yyyy-MM-dd')
    $eksikAsi=Post $v '/Asilar/Duzenle' '/Asilar/Duzenle?hayvan=1' @{Id=0;EvcilHayvanId=1;Ad='Eksik doz';YapildigiTarih=$bugun}
    Kontrol ($eksikAsi.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Asilar/Duzenle' -and -not (Sayfa $v '/Asilar?hayvan=1').Content.Contains('Eksik doz')) 'Sonraki aşı dozu tarihi zorunlu'
    $asi=Post $v '/Asilar/Duzenle' '/Asilar/Duzenle?hayvan=1' @{Id=0;EvcilHayvanId=1;Ad='Kuduz';YapildigiTarih=$bugun;SonrakiDoz=$gun}
    Kontrol ($asi.Content.Contains('Kuduz') -and (Sayfa $u '/Asilar?hayvan=1').Content.Contains('Kuduz')) 'Veteriner aşı ekledi; sahibi gördü'
    Kontrol ((Sayfa $x '/Asilar?hayvan=1').StatusCode -eq 404 -and (Sayfa $u '/Asilar/Duzenle?hayvan=1&id=1').StatusCode -eq 403) 'Aşı kaydı sahipliği ve yazma yetkisi korundu'
    $yeni=Post $v '/Asilar/Duzenle' '/Asilar/Duzenle?hayvan=1&id=1' @{Id=1;EvcilHayvanId=1;Ad='Kuduz rapel';YapildigiTarih=$bugun;SonrakiDoz=$gun}
    Kontrol ($yeni.Content.Contains('Kuduz rapel')) 'Aşı kaydı düzenlendi'
    $sil=Post $v '/Asilar/Sil/1' '/Asilar?hayvan=1' @{}
    Kontrol (-not $sil.Content.Contains('Kuduz rapel')) 'Aşı kaydı silindi'
    $null=Post $a '/Klinik/HizmetSil/2' '/Klinik' @{}
    $arsiv=((Sayfa $u "/api/randevular?gun=$gun").Content|ConvertFrom-Json | Where-Object id -eq 3)
    Kontrol ($arsiv.hizmetAdi -eq 'Dis bakimi' -and $arsiv.ucret -eq 150.50) 'Hizmet silinince eski randevu detayı korundu'
    # Yalnızca bu testin izole veritabanında bir randevunun süresinin geçmesini simüle et.
    $gecmis=(Get-Date).Date.AddDays(-1).AddHours(10).ToString('yyyy-MM-dd HH:mm:ss')
    & node --no-warnings -e 'const {DatabaseSync}=require("node:sqlite"); const db=new DatabaseSync(process.argv[1]); const result=db.prepare("UPDATE Randevular SET RandevuTarihi=? WHERE Id=1").run(process.argv[2]); db.close(); if(result.changes!==1) process.exitCode=1;' (Join-Path $qa 'data/klinik.db') $gecmis
    if ($LASTEXITCODE) {throw 'Geçmiş randevu test verisi hazırlanamadı.'}
    Kontrol ((Post $v '/Randevular/Tamamla/1' '/Randevular' @{}).StatusCode -eq 200) 'Atanan veteriner süresi biten randevuyu tamamladı'
    Kontrol ((Post $v '/Randevular/Tamamla/1' '/Randevular' @{}).StatusCode -eq 400) 'Tamamlanan randevu ikinci kez tamamlanamadı'
    $tam=((Sayfa $u '/api/randevular?durum=Tamamlandi').Content|ConvertFrom-Json -NoEnumerate)
    Kontrol ($tam.Count -eq 1 -and $tam[0].id -eq 1 -and $tam[0].durum -eq 'Tamamlandi' -and $tam[0].hayvan -eq 'Misket' -and $tam[0].PSObject.Properties.Name.Count -eq 7) 'REST tamamlanan randevuya ait DTO döndürdü'
    Kontrol ((Post $v '/Randevular/Muayene' '/Randevular/Muayene/1' @{RandevuId=1;Tani='Rutin kontrol';Notlar='Genel durumu iyi.'}).Content.Contains('Rutin kontrol')) 'Veteriner tamamlanan randevuya muayene kaydetti'
    Kontrol ((Sayfa $u '/Hayvanlar').Content.Contains('Rutin kontrol')) 'Üye muayene geçmişini gördü'
    if ($Gorsel) {
        $env:ISE309_QA_GUN=$gun
        $env:ISE309_URL=$base
        $env:ISE309_QA_UYE=$uye
        $env:ISE309_QA_PAROLA=$parola
        $env:ISE309_PLAYWRIGHT='D:\ISE309-Tools\browser\node_modules\playwright-core'
        $env:ISE309_EDGE='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
        & node (Join-Path $PSScriptRoot 'EkranGoruntusu.cjs')
        if ($LASTEXITCODE) {throw 'Görsel test başarısız.'}
    }
    Write-Output "Test günlüğü: $qa"
}
finally {
    if (-not $p.HasExited) {Stop-Process -Id $p.Id}
    Remove-Item Env:Clinic__AdminPassword -ErrorAction SilentlyContinue
}
