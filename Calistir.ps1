param(
  [string]$Sdk = 'D:\ISE309-Tools\dotnet\dotnet.exe',
  [int]$Port = 5093,
  [switch]$SadeceDerle, [switch]$DersDemosu
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$local = Join-Path $root '.local'
$env:DOTNET_CLI_HOME = Join-Path $local 'dotnet-home'
$env:NUGET_PACKAGES = Join-Path $local 'nuget'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $local 'nuget-http'
$env:NUGET_PLUGINS_CACHE_PATH = Join-Path $local 'nuget-plugins'
$env:NUGET_SCRATCH = Join-Path $local 'nuget-scratch'
$env:TEMP = Join-Path $local 'temp'
$env:TMP = $env:TEMP
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:MSBUILDDISABLENODEREUSE = '1'
New-Item -ItemType Directory -Path $env:TEMP,$env:NUGET_SCRATCH -Force | Out-Null
if (-not (Test-Path -LiteralPath $Sdk)) { $Sdk = 'dotnet' }
$demoEnv = @{}
Push-Location $root
try {
    & $Sdk build --disable-build-servers
    if ($LASTEXITCODE) { throw 'Derleme başarısız.' }
    if (-not $SadeceDerle) {
        if($DersDemosu) {
            foreach ($name in 'ASPNETCORE_ENVIRONMENT','Clinic__LocalCourseDemo','Clinic__DemoPort','Clinic__DataPath','Clinic__AdminEmail','Clinic__AdminPassword') {
                $demoEnv[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
            }
            $env:ASPNETCORE_ENVIRONMENT='Development'
            $env:Clinic__LocalCourseDemo='true'
            $env:Clinic__DemoPort="$Port"
            $env:Clinic__DataPath=Join-Path $root 'App_Data/ders-demo'
            $env:Clinic__AdminEmail='b211200036@sakarya.edu.tr'
            $env:Clinic__AdminPassword=Read-Host "Ders yönergesindeki yerel demo parolası" -MaskInput
        }
        & $Sdk (Join-Path $root 'bin\Debug\net10.0\VeterinerKlinigi.dll') --urls "http://127.0.0.1:$Port"
        if ($LASTEXITCODE) { throw 'Uygulama başlatılamadı.' }
    }
}
finally {
    foreach ($name in $demoEnv.Keys) {
        [Environment]::SetEnvironmentVariable($name, $demoEnv[$name], 'Process')
    }
    Pop-Location
}
