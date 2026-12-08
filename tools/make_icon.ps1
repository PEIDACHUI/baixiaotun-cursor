Add-Type -AssemblyName System.Drawing

$src = 'C:\Users\钉哥\Desktop\白小豚桌宠1.0版\白小豚桌宠1.0版-Windows\app\skins\tjb\tjb-idle.png'
$out = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\src\BaixiaotunCursor\assets\app.ico'
$preview = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\_recon\app_icon_preview.png'

$big = [System.Drawing.Bitmap]::FromFile($src)
# 算 alpha 包围盒
$minX = $big.Width; $minY = $big.Height; $maxX = -1; $maxY = -1
for ($y = 0; $y -lt $big.Height; $y += 2) {
  for ($x = 0; $x -lt $big.Width; $x += 2) {
    if ($big.GetPixel($x, $y).A -gt 24) {
      if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
      if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
    }
  }
}
$crop = New-Object System.Drawing.Rectangle $minX, $minY, ($maxX - $minX + 1), ($maxY - $minY + 1)
"裁剪区域: $($crop.X),$($crop.Y) $($crop.Width)x$($crop.Height)"

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = @()
foreach ($s in $sizes) {
  $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
  $g.Clear([System.Drawing.Color]::Transparent)
  # 按高度留 6% 边距，等比放进方形画布
  $margin = [math]::Max(1, [int]($s * 0.06))
  $availH = $s - $margin * 2
  $availW = $s - $margin * 2
  $scale = [math]::Min($availW / $crop.Width, $availH / $crop.Height)
  $w = [int]($crop.Width * $scale); $h = [int]($crop.Height * $scale)
  $dx = [int](($s - $w) / 2); $dy = [int](($s - $h) / 2)
  $g.DrawImage($big, (New-Object System.Drawing.Rectangle $dx, $dy, $w, $h), $crop, [System.Drawing.GraphicsUnit]::Pixel)
  $g.Dispose()
  $images += ,$bmp
}

# 打包成 ICO（32bpp DIB 条目）
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
$blobs = @()
foreach ($img in $images) {
  $s = $img.Width
  $dib = New-Object System.IO.MemoryStream
  $dw = New-Object System.IO.BinaryWriter $dib
  $dw.Write([uint32]40); $dw.Write([int32]$s); $dw.Write([int32]($s * 2))
  $dw.Write([uint16]1); $dw.Write([uint16]32); $dw.Write([uint32]0)
  $dw.Write([uint32]($s * $s * 4)); $dw.Write([int32]0); $dw.Write([int32]0)
  $dw.Write([uint32]0); $dw.Write([uint32]0)
  for ($y = $s - 1; $y -ge 0; $y--) {
    for ($x = 0; $x -lt $s; $x++) {
      $c = $img.GetPixel($x, $y)
      $dw.Write([byte]$c.B); $dw.Write([byte]$c.G); $dw.Write([byte]$c.R); $dw.Write([byte]$c.A)
    }
  }
  $maskRow = [int]([math]::Ceiling($s / 32.0) * 4)
  $zero = New-Object byte[] ($maskRow * $s)
  $dw.Write($zero)
  $dw.Flush()
  $blobs += ,$dib.ToArray()
  $dw.Dispose(); $dib.Dispose()
}
foreach ($b in $blobs) {
  $size = $b.Length
  $bw.Write([byte]0); $bw.Write([byte]0)
  $bw.Write([byte]0); $bw.Write([byte]0)
  $bw.Write([uint16]1); $bw.Write([uint16]32)
  $bw.Write([uint32]$size); $bw.Write([uint32]$offset)
  $offset += $size
}
foreach ($b in $blobs) { $bw.Write($b) }
$bw.Flush()
[System.IO.File]::WriteAllBytes($out, $ms.ToArray())
$bw.Dispose(); $ms.Dispose()

# 预览：把 256 的那张铺在深色底上
$p = New-Object System.Drawing.Bitmap 420, 200
$pg = [System.Drawing.Graphics]::FromImage($p)
$pg.Clear([System.Drawing.Color]::FromArgb(58, 58, 62))
$pg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
$x = 20
$idx = 0
foreach ($img in $images) {
  if ($img.Width -le 128) {
    $pg.InterpolationMode = if ($img.Width -le 48) { [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor } else { [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic }
    $pg.DrawImage($img, $x, [int]((200 - $img.Height) / 2), $img.Width, $img.Height)
    $x += $img.Width + 20
  }
  $idx++
}
$pg.Dispose()
$p.Save($preview, [System.Drawing.Imaging.ImageFormat]::Png)
$p.Dispose()
foreach ($i in $images) { $i.Dispose() }
$big.Dispose()
"ICO: $((Get-Item $out).Length) 字节，$($sizes.Count) 个尺寸"