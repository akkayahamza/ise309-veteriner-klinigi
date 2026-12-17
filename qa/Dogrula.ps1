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
    Kontrol ((Post $u '/Hayvanlar/Duzenle' '/Hayvanlar/Duzenle' @{Id=0;Ad='Misket';Tur='Kedi'}).Content.Contains('Misket')) 'Üye hayvan kaydetti'
    $null=Post $x '/Hayvanlar/Duzenle' '/Hayvanlar/Duzenle' @{Id=0;Ad='Boncuk';Tur='Köpek'}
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
    Kontrol ((Post $v '/Randevular/Muayene' '/Randevular/Muayene/1' @{RandevuId=1;Tani='Rutin kontrol';Notlar='Genel durumu iyi.'}).Content.Contains('Rutin kontrol')) 'Veteriner muayene kaydetti'
    Kontrol ((Sayfa $u '/Hayvanlar').Content.Contains('Rutin kontrol')) 'Üye muayene geçmişini gördü'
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
