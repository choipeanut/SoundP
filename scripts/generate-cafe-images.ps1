Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$outDir = Join-Path $root "docs\naver-cafe\images"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

function New-Card {
    param(
        [string]$Path,
        [string]$Title,
        [string]$Body
    )

    $bmp = New-Object System.Drawing.Bitmap(1400, 1800)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    $bg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(246, 248, 252))
    $titleBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(22, 40, 70))
    $bodyBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(34, 40, 52))
    $linePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(72, 113, 181), 6)

    $titleFont = New-Object System.Drawing.Font("Malgun Gothic", 46, [System.Drawing.FontStyle]::Bold)
    $bodyFont = New-Object System.Drawing.Font("Malgun Gothic", 31, [System.Drawing.FontStyle]::Regular)
    $smallFont = New-Object System.Drawing.Font("Malgun Gothic", 20, [System.Drawing.FontStyle]::Regular)

    $g.FillRectangle($bg, 0, 0, 1400, 1800)
    $g.DrawString($Title, $titleFont, $titleBrush, (New-Object System.Drawing.PointF(72, 84)))
    $g.DrawLine($linePen, 72, 190, 1328, 190)
    $g.DrawString($Body, $bodyFont, $bodyBrush, (New-Object System.Drawing.RectangleF(72, 240, 1250, 1380)))
    $g.DrawString("Pulseboard Cafe Card", $smallFont, $bodyBrush, (New-Object System.Drawing.PointF(72, 1710)))

    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)

    $titleFont.Dispose()
    $bodyFont.Dispose()
    $smallFont.Dispose()
    $bg.Dispose()
    $titleBrush.Dispose()
    $bodyBrush.Dispose()
    $linePen.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}

$card1 = @'
Install file

Pulseboard-Setup-0.1.0.exe

Path
C:\Users\103so\Desktop\sound\dist\installer\

Steps
1. Run setup
2. Finish install
3. Launch Pulseboard
'@

$card2 = @'
Quick start

1. Open Keymap
2. Load demo.keymap
3. Press Q/W/E/R
4. Escape = Panic stop

Core
- 88 key trigger board
- Drag and drop assign
- Save/load keymap
'@

$card3 = @'
Fade guide

Fade Out (sec)
Use 0.3, 1.0 etc

Press Enter to confirm value

Mode = Fade
Press same key again
to trigger fade-out
'@

$card4 = @'
Troubleshooting

Path error on open
- Use latest run script
- Do not use -SandboxCompat

Build lock error
- Close Pulseboard.exe
- Build again
'@

New-Card -Path (Join-Path $outDir "01_install.png") -Title "Pulseboard Install" -Body $card1
New-Card -Path (Join-Path $outDir "02_quickstart.png") -Title "Quick Start" -Body $card2
New-Card -Path (Join-Path $outDir "03_fade.png") -Title "Fade Use" -Body $card3
New-Card -Path (Join-Path $outDir "04_troubleshoot.png") -Title "Troubleshoot" -Body $card4

Write-Host "Created image cards in: $outDir"
