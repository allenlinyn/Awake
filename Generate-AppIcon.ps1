$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$assetDirectory = Join-Path $PSScriptRoot 'Awake.WinUI\Assets'
New-Item -ItemType Directory -Path $assetDirectory -Force | Out-Null

function New-AwakeIconFrame([int] $Size) {
    $bitmap = [Drawing.Bitmap]::new($Size, $Size, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    try {
        $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.ScaleTransform($Size / 32.0, $Size / 32.0)
        $path.AddArc(1, 1, 9, 9, 180, 90)
        $path.AddArc(22, 1, 9, 9, 270, 90)
        $path.AddArc(22, 22, 9, 9, 0, 90)
        $path.AddArc(1, 22, 9, 9, 90, 90)
        $path.CloseFigure()
        $gradient = [Drawing.Drawing2D.LinearGradientBrush]::new(
            [Drawing.RectangleF]::new(1, 1, 30, 30),
            [Drawing.Color]::FromArgb(39, 153, 239), [Drawing.Color]::FromArgb(27, 75, 163), 45)
        $pen = [Drawing.Pen]::new([Drawing.Color]::White, 2.2)
        try {
            $graphics.FillPath($gradient, $path)
            $pen.StartCap = [Drawing.Drawing2D.LineCap]::Round
            $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
            $graphics.DrawEllipse($pen, 11, 11, 10, 10)
            for ($i = 0; $i -lt 8; $i++) {
                $angle = $i * [Math]::PI / 4
                $graphics.DrawLine($pen,
                    [single](16 + 8 * [Math]::Cos($angle)), [single](16 + 8 * [Math]::Sin($angle)),
                    [single](16 + 11 * [Math]::Cos($angle)), [single](16 + 11 * [Math]::Sin($angle)))
            }
        } finally { $pen.Dispose(); $gradient.Dispose() }
        $stream = [IO.MemoryStream]::new()
        try {
            $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
            return ,$stream.ToArray()
        } finally { $stream.Dispose() }
    } finally { $path.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = @($sizes | ForEach-Object { ,(New-AwakeIconFrame $_) })
$file = [IO.File]::Create((Join-Path $assetDirectory 'Awake.ico'))
$writer = [IO.BinaryWriter]::new($file)
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
        $writer.Write([byte]$dimension)
        $writer.Write([byte]$dimension)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$frames[$i].Length)
        $writer.Write([uint32]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
} finally { $writer.Dispose(); $file.Dispose() }
