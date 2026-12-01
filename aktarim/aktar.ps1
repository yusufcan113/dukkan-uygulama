param(
    [string]$Mdf = "eski-veri\AKILLI_PROGRAM.mdf",
    [string]$Hedef = "dukkan.db"
)
$ErrorActionPreference = 'Stop'
$kok = Resolve-Path "$PSScriptRoot\.."
if (-not [IO.Path]::IsPathRooted($Mdf)) { $Mdf = Join-Path $kok $Mdf }
if (-not [IO.Path]::IsPathRooted($Hedef)) { $Hedef = Join-Path (Get-Location) $Hedef }
$ldf = [IO.Path]::Combine([IO.Path]::GetDirectoryName($Mdf), [IO.Path]::GetFileNameWithoutExtension($Mdf) + "_Log.ldf")
$gecici = Join-Path $env:TEMP ("dukkan-aktarim-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
$tsv = Join-Path $gecici "urunler.tsv"
$ad = "DUKKAN_AKTARIM"
$server = "(localdb)\MSSQLLocalDB"
$baglandi = $false
try {
    # Orijinale dokunma: attach yalnızca kopyaya yapılır (attach dosyayı kalıcı yükseltir).
    New-Item -ItemType Directory -Path $gecici | Out-Null
    Copy-Item $Mdf (Join-Path $gecici "AKILLI.mdf")
    Copy-Item $ldf (Join-Path $gecici "AKILLI_Log.ldf")
    sqllocaldb start MSSQLLocalDB | Out-Null
    sqlcmd -S $server -Q "IF DB_ID('$ad') IS NOT NULL BEGIN ALTER DATABASE [$ad] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; EXEC sp_detach_db '$ad'; END" -b
    sqlcmd -S $server -b -Q "CREATE DATABASE [$ad] ON (FILENAME='$gecici\AKILLI.mdf'), (FILENAME='$gecici\AKILLI_Log.ldf') FOR ATTACH"
    $baglandi = $true
    $sorgu = @"
SET NOCOUNT ON;
SELECT REPLACE(REPLACE(REPLACE(ISNULL(mlz_kodu,''),CHAR(9),' '),CHAR(10),' '),CHAR(13),' '),
       REPLACE(REPLACE(REPLACE(ISNULL(barkod,''),CHAR(9),' '),CHAR(10),' '),CHAR(13),' '),
       REPLACE(REPLACE(REPLACE(ISNULL(mlz_tanim,''),CHAR(9),' '),CHAR(10),' '),CHAR(13),' '),
       CAST(ISNULL(satis_fiyat1,0) AS decimal(18,2)),
       CAST(ISNULL(alis_fiyat,0) AS decimal(18,2)),
       CAST(ISNULL(mevcut_stok,0) AS bigint),
       ISNULL(pasif_kodu,0)
FROM tbl_mlz_stok;
"@
    sqlcmd -S $server -d $ad -b -f 65001 -h -1 -W -s "`t" -Q $sorgu -o $tsv
    $n = (Get-Content $tsv -Encoding UTF8 | Where-Object { $_.Trim() }).Count
    Write-Host "TSV satir sayisi: $n"
}
finally {
    if ($baglandi) { sqlcmd -S $server -Q "ALTER DATABASE [$ad] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; EXEC sp_detach_db '$ad'" | Out-Null }
    if ($tsv -and (Test-Path $tsv)) { Copy-Item $tsv "$tsv.keep" }
    Get-ChildItem $gecici -Filter *.mdf -ErrorAction SilentlyContinue | Remove-Item -Force
    Get-ChildItem $gecici -Filter *.ldf -ErrorAction SilentlyContinue | Remove-Item -Force
}
# Not: WinExe, dotnet run beklemez; derlenmis exe Start-Process -Wait ile calistirilir.
dotnet build "$kok\src\Dukkan" -v q --nologo | Out-Null
if ($LASTEXITCODE) { throw "build basarisiz" }
$exe = Get-ChildItem "$kok\src\Dukkan\bin" -Recurse -Filter Dukkan.exe | Sort-Object LastWriteTime -Descending | Select-Object -First 1
$p = Start-Process $exe.FullName -ArgumentList "--aktar", "`"$tsv.keep`"", "`"$Hedef`"" -Wait -NoNewWindow -PassThru
Remove-Item $gecici -Recurse -Force
exit $p.ExitCode
