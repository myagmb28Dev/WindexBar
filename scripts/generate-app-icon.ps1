param(
    [string]$OutputPath = (Join-Path $PSScriptRoot "..\src\WindexBar.Windows\Assets\AppIcon.ico")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing.Common

function New-RoundedRectanglePath {
    param(
        [float]$X,
        [float]$Y,
        [float]$Width,
        [float]$Height,
        [float]$Radius
    )

    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $diameter = $Radius * 2
    $path.AddArc($X, $Y, $diameter, $diameter, 180, 90)
    $path.AddArc($X + $Width - $diameter, $Y, $diameter, $diameter, 270, 90)
    $path.AddArc($X + $Width - $diameter, $Y + $Height - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($X, $Y + $Height - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconPng {
    param([int]$Size)

    $scale = 4
    $canvasSize = $Size * $scale
    $unit = [float]$canvasSize / 512
    $bitmap = [System.Drawing.Bitmap]::new($canvasSize, $canvasSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)

    try {
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.Clear([System.Drawing.Color]::Transparent)

        $background = [System.Drawing.Color]::FromArgb(255, 31, 28, 36)
        $gauge = [System.Drawing.Color]::FromArgb(255, 185, 167, 232)
        $needle = [System.Drawing.Color]::FromArgb(255, 111, 213, 218)
        $hub = [System.Drawing.Color]::FromArgb(255, 237, 231, 255)

        $inset = 22 * $unit
        $side = $canvasSize - (2 * $inset)
        $backgroundPath = New-RoundedRectanglePath $inset $inset $side $side (102 * $unit)
        $backgroundBrush = [System.Drawing.SolidBrush]::new($background)

        $gaugePen = [System.Drawing.Pen]::new($gauge, 38 * $unit)
        $gaugePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $gaugePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

        $needlePen = [System.Drawing.Pen]::new($needle, 34 * $unit)
        $needlePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $needlePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

        $hubBrush = [System.Drawing.SolidBrush]::new($hub)

        try {
            $graphics.FillPath($backgroundBrush, $backgroundPath)
            $graphics.DrawArc($gaugePen, 126 * $unit, 138 * $unit, 260 * $unit, 260 * $unit, 200, 140)
            $graphics.DrawLine($needlePen, 256 * $unit, 310 * $unit, 341 * $unit, 205 * $unit)
            $graphics.FillEllipse($hubBrush, 232 * $unit, 286 * $unit, 48 * $unit, 48 * $unit)
        }
        finally {
            $backgroundPath.Dispose()
            $backgroundBrush.Dispose()
            $gaugePen.Dispose()
            $needlePen.Dispose()
            $hubBrush.Dispose()
        }

        $finalBitmap = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $finalGraphics = [System.Drawing.Graphics]::FromImage($finalBitmap)
        try {
            $finalGraphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
            $finalGraphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $finalGraphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $finalGraphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $finalGraphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $finalGraphics.DrawImage($bitmap, 0, 0, $Size, $Size)

            $stream = [System.IO.MemoryStream]::new()
            $finalBitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
            Write-Output -NoEnumerate $stream.ToArray()
        }
        finally {
            $finalGraphics.Dispose()
            $finalBitmap.Dispose()
        }
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$images = foreach ($size in $sizes) {
    [pscustomobject]@{
        Size = $size
        Data = [byte[]](New-IconPng $size)
    }
}

$outputDirectory = Split-Path -Parent $OutputPath
[System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null
$stream = [System.IO.File]::Create($OutputPath)
$writer = [System.IO.BinaryWriter]::new($stream)

try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$images.Count)

    $offset = 6 + (16 * $images.Count)
    foreach ($image in $images) {
        $dimension = if ($image.Size -eq 256) { 0 } else { $image.Size }
        $writer.Write([byte]$dimension)
        $writer.Write([byte]$dimension)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$image.Data.Length)
        $writer.Write([uint32]$offset)
        $offset += $image.Data.Length
    }

    foreach ($image in $images) {
        $writer.Write([byte[]]$image.Data)
    }
}
finally {
    $writer.Dispose()
    $stream.Dispose()
}

Write-Host "Generated $OutputPath with $($sizes.Count) image sizes."
