# Optional: rebuild the multi-resolution Windows icon after editing the vector mark.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName WindowsBase, PresentationCore, PresentationFramework
$assets = Join-Path (Split-Path -Parent $PSScriptRoot) 'assets'
$source = [IO.File]::OpenRead((Join-Path $assets 'Mark.xaml'))
try { $mark = [Windows.Markup.XamlReader]::Load($source) } finally { $source.Dispose() }

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$frames = foreach ($size in $sizes) {
    $mark.Measure([Windows.Size]::new($size,$size))
    $mark.Arrange([Windows.Rect]::new(0,0,$size,$size))
    $mark.UpdateLayout()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($mark)
    $png = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $data = [IO.MemoryStream]::new()
    try {
        $png.Save($data)
        [PSCustomObject]@{ Size=$size; Bytes=$data.ToArray() }
    } finally { $data.Dispose() }
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $assets 'app.ico')))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16*$frames.Count
    foreach ($frame in $frames) {
        $writer.Write([byte]($frame.Size%256))
        $writer.Write([byte]($frame.Size%256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$frame.Bytes.Length)
        $writer.Write([int]$offset)
        $offset += $frame.Bytes.Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame.Bytes) }
} finally { $writer.Dispose() }
[IO.File]::WriteAllBytes((Join-Path $assets 'mark.png'), $frames[-1].Bytes)
