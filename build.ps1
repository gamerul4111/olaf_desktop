$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$outExe = Join-Path $dir "PisicaDesktop.exe"
$sources = Get-ChildItem -Path (Join-Path $dir "src") -Filter "*.cs" -Recurse | Select-Object -ExpandProperty FullName

Write-Host "Compilare PisicaDesktop.exe ($($sources.Count) fisiere sursa)..."
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /r:System.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    /out:$outExe `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Compilarea a esuat cu codul $LASTEXITCODE"
}

$sizeKb = [math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Succes! $outExe ($sizeKb KB)"
