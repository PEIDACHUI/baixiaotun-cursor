param(
  [string]$Dir = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\_recon\gen\tjb',
  [string]$OutDir = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\_recon\preview_frames'
)
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public class KK {
  [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] public static extern IntPtr LoadImage(IntPtr h, string n, uint t, int cx, int cy, uint ld);
  [DllImport("user32.dll")] public static extern bool DestroyCursor(IntPtr h);
}
'@

$states = @('Arrow','Help','AppStarting','Wait','Crosshair','IBeam','NWPen','No','SizeNS','SizeWE','SizeNWSE','SizeNESW','SizeAll','UpArrow','Hand')
$names  = @('普通选择','帮助选择','后台处理中','忙碌','精确选择','文本选择','手写','不可用','垂直调整','水平调整','左上/右下','右上/左下','四向移动','备用选择','链接选择')

# 解码所有帧到 128×128 位图
$all = @{}
foreach ($s in $states) {
  $b = [System.IO.File]::ReadAllBytes((Join-Path $Dir "$s.ani"))
  $chunks = @()
  $off = 12
  while ($off + 8 -le $b.Length) {
    $id = [System.Text.Encoding]::ASCII.GetString($b, $off, 4)
    $sz = [BitConverter]::ToUInt32($b, $off + 4)
    if ($id -eq 'LIST') {
      $p = $off + 12
      $end = [int]([math]::Min($b.Length, $off + 8 + $sz))
      while ($p + 8 -le $end) {
        $sid = [System.Text.Encoding]::ASCII.GetString($b, $p, 4)
        $ssz = [BitConverter]::ToUInt32($b, $p + 4)
        if ($sid -eq 'icon' -and $ssz -gt 0) {
          $c = New-Object byte[] $ssz
          [Array]::Copy($b, $p + 8, $c, 0, [int]$ssz)
          $chunks += , $c
        }
        if ($ssz -le 0) { break }
        $p += 8 + [int]$ssz + ([int]$ssz % 2)
      }
    }
    if ($sz -le 0 -or $sz -gt $b.Length) { break }
    $off += 8 + [int]$sz + ([int]$sz % 2)
  }
  $imgs = @()
  for ($i = 0; $i -lt $chunks.Count; $i++) {
    $tmp = Join-Path $env:TEMP "p_$($s)_$i.cur"
    [System.IO.File]::WriteAllBytes($tmp, $chunks[$i])
    $h = [KK]::LoadImage([IntPtr]::Zero, $tmp, 2, 0, 0, 0x10)
    if ($h -ne [IntPtr]::Zero) {
      $ico = [System.Drawing.Icon]::FromHandle($h)
      $fb = $ico.ToBitmap()
      $big = New-Object System.Drawing.Bitmap 128, 128, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
      $gg = [System.Drawing.Graphics]::FromImage($big)
      $gg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
      $gg.DrawImage($fb, 0, 0, 128, 128)
      $gg.Dispose(); $fb.Dispose()
      $imgs += , $big
      [KK]::DestroyCursor($h) | Out-Null
    }
  }
  $all[$s] = $imgs
}

if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# 画布：5 列 × 3 行
$cols = 5; $rows = 3
$cellW = 160; $cellH = 176
$W = $cols * $cellW + 40
$H = $rows * $cellH + 108
$font = New-Object System.Drawing.Font 'Microsoft YaHei UI', 15, ([System.Drawing.FontStyle]::Bold)
$fontT = New-Object System.Drawing.Font 'Microsoft YaHei UI', 26, ([System.Drawing.FontStyle]::Bold)
$fontS = New-Object System.Drawing.Font 'Microsoft YaHei UI', 14

$steps = 12
$loops = 4
$total = $steps * $loops
for ($f = 0; $f -lt $total; $f++) {
  $t = $f % $steps
  $canvas = New-Object System.Drawing.Bitmap $W, $H, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($canvas)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.Clear([System.Drawing.Color]::FromArgb(255, 246, 236))
  $g.DrawString('白小豚指针 · 15 种状态动作', $fontT, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(122,74,34))), 24, 18)
  $g.DrawString('状态符号固定不动，动作由形象完成（12 帧 / 循环）', $fontS, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(169,133,106))), 28, 62)

  for ($i = 0; $i -lt $states.Count; $i++) {
    $c = $i % $cols; $r = [math]::Floor($i / $cols)
    $x = 20 + $c * $cellW; $y = 104 + $r * $cellH
    $card = New-Object System.Drawing.Rectangle $x, $y, ($cellW - 12), ($cellH - 14)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $rad = 14
    $path.AddArc($card.X, $card.Y, $rad*2, $rad*2, 180, 90)
    $path.AddArc($card.Right - $rad*2, $card.Y, $rad*2, $rad*2, 270, 90)
    $path.AddArc($card.Right - $rad*2, $card.Bottom - $rad*2, $rad*2, $rad*2, 0, 90)
    $path.AddArc($card.X, $card.Bottom - $rad*2, $rad*2, $rad*2, 90, 90)
    $path.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)), $path)
    $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(241,223,201))), $path)

    $imgs = $all[$states[$i]]
    if ($imgs.Count -gt 0) {
      $img = $imgs[$t % $imgs.Count]
      $g.DrawImage($img, ($card.X + ($card.Width - 128) / 2), ($card.Y + 6), 128, 128)
    }
    $g.DrawString($names[$i], $font, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(122,74,34))), ($card.X + 10), ($card.Y + 138))
  }

  $g.Dispose()
  $canvas.Save((Join-Path $OutDir ("f{0:d4}.png" -f $f)), [System.Drawing.Imaging.ImageFormat]::Png)
  $canvas.Dispose()
}
"完成 $total 帧: $OutDir"