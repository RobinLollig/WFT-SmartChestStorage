param([string]$Output = (Join-Path (Split-Path $PSScriptRoot -Parent) 'icon.png'))
Add-Type -AssemblyName System.Drawing
$bitmap = [Drawing.Bitmap]::new(256, 256)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
$background = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(24, 33, 47))
$wood = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(165, 104, 49))
$lid = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(207, 151, 77))
$metal = [Drawing.Pen]::new([Drawing.Color]::FromArgb(240, 203, 114), 10)
$arrow = [Drawing.Pen]::new([Drawing.Color]::FromArgb(109, 225, 178), 13)
try {
    $graphics.FillRectangle($background, 0, 0, 256, 256)
    $graphics.FillRectangle($wood, 40, 100, 176, 112)
    $graphics.FillRectangle($lid, 40, 76, 176, 44)
    $graphics.DrawRectangle($metal, 40, 76, 176, 136)
    $graphics.DrawLine($metal, 40, 120, 216, 120)
    $graphics.DrawLine($metal, 82, 81, 82, 207)
    $graphics.DrawLine($metal, 174, 81, 174, 207)
    $graphics.DrawLine($arrow, 128, 27, 128, 86)
    $graphics.DrawLine($arrow, 104, 62, 128, 86)
    $graphics.DrawLine($arrow, 152, 62, 128, 86)
    $bitmap.Save($Output, [Drawing.Imaging.ImageFormat]::Png)
} finally { $arrow.Dispose(); $metal.Dispose(); $lid.Dispose(); $wood.Dispose(); $background.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
