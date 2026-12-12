$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$outExe = Join-Path $dir "PisicaDesktop.exe"

Write-Host "Compilare PisicaDesktop.exe..."
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /r:System.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    /out:$outExe `
    (Join-Path $dir "Program.cs") `
    (Join-Path $dir "CatSprites.cs")

if ($LASTEXITCODE -ne 0) {
    throw "Compilarea a esuat cu codul $LASTEXITCODE"
}

$sizeKb = [math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Succes! $outExe ($sizeKb KB)"
