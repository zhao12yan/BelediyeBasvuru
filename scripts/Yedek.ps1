param(
    [ValidateSet('Yedekle','GeriYukle')][string]$Islem='Yedekle',
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]{1,48}$')][string]$Veritabani='BB21AralikFinal',
    [string]$Paket,
    [string]$Uygulama=(Join-Path (Split-Path $PSScriptRoot) 'Uygulama')
)
$ErrorActionPreference='Stop'
function Invoke-DemoSql([string]$Metin) {
    $sonuc = & sqlcmd.exe -S '(localdb)\MSSQLLocalDB' -E -C -b -W -h -1 -Q "SET NOCOUNT ON; $Metin"
    if ($LASTEXITCODE -ne 0) { throw ($sonuc -join ' ') }
    return $sonuc
}
function Get-DemoHashes([string]$Kok) {
    if (Test-Path -LiteralPath $Kok) {
        Get-ChildItem -LiteralPath $Kok -Recurse -File | Sort-Object FullName | ForEach-Object {
            (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash+' '+$_.FullName.Substring($Kok.Length)
        }
    }
}
$ana=Join-Path $env:LOCALAPPDATA 'BelediyeBasvuru21'
$etiket=Get-Date -Format 'yyyyMMdd_HHmmss_fff'
if ($Islem -eq 'Yedekle') {
    $Paket=Join-Path $ana "Yedek_$etiket"
    New-Item -ItemType Directory -Path $Paket | Out-Null
    $dosya=(Join-Path $Paket 'veri.bak').Replace("'","''")
    $adlar=@(Invoke-DemoSql "SELECT name FROM [$Veritabani].sys.database_files ORDER BY file_id")
    if ($adlar.Count -ne 2) { throw 'Bu betik tek veri ve tek log dosyasi bekler.' }
    Invoke-DemoSql "BACKUP DATABASE [$Veritabani] TO DISK=N'$dosya' WITH COPY_ONLY,CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'$dosya' WITH CHECKSUM;" | Out-Null
    $adlar | Set-Content (Join-Path $Paket 'adlar.txt')
    $kaynak=Join-Path (Resolve-Path $Uygulama).Path 'App_Data'
    if (Test-Path $kaynak) { Copy-Item -LiteralPath $kaynak -Destination $Paket -Recurse }
    @(Get-DemoHashes $kaynak) | Set-Content (Join-Path $Paket 'sha256.txt')
    Write-Output $Paket
} else {
    $Paket=(Resolve-Path -LiteralPath $Paket).Path
    $dosya=(Join-Path $Paket 'veri.bak').Replace("'","''")
    $adlar=Get-Content (Join-Path $Paket 'adlar.txt')
    if ($adlar.Count -ne 2 -or ($adlar -match '[^A-Za-z0-9_]')) { throw 'Gecersiz dosya adi' }
    $hedef="BB21Kopya_$etiket"
    $yer=Join-Path $ana $hedef
    New-Item -ItemType Directory -Path $yer | Out-Null
    $yol=$yer.Replace("'","''")
    Invoke-DemoSql "RESTORE DATABASE [$hedef] FROM DISK=N'$dosya' WITH CHECKSUM, MOVE N'$($adlar[0])' TO N'$yol\veri.mdf', MOVE N'$($adlar[1])' TO N'$yol\veri.ldf'; DBCC CHECKDB([$hedef]) WITH NO_INFOMSGS;" | Out-Null
    if (Test-Path "$Paket\App_Data") { Copy-Item -LiteralPath "$Paket\App_Data" -Destination $yer -Recurse }
    $liste=@(Get-DemoHashes "$yer\App_Data")
    $beklenen=if(Test-Path "$Paket\sha256.txt"){Get-Content "$Paket\sha256.txt"}
    if (($liste -join '|') -ne ($beklenen -join '|')) { throw 'Fotograf kontrolu basarisiz' }
    Write-Output "$hedef   $yer   SHA256 OK ($($liste.Count))"
    Invoke-DemoSql "SELECT COUNT(*) AS BasvuruSayisi FROM [$hedef].dbo.Basvurular"
}
