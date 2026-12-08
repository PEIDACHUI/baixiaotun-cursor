param(
  [string]$Dir = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\_recon\gen\tjb',
  [string]$Out = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\_recon\gen_frames.png',
  [int]$Zoom = 4,
  [string[]]$States = @('Arrow','Help','AppStarting','Wait','Crosshair','IBeam','NWPen','No','SizeNS','SizeWE','SizeNWSE','SizeNESW','SizeAll','UpArrow','Hand')
)

Add-Type -AssemblyName System.Drawing
if ($States.Count -eq 1 -and $States[0] -like '*,*') { $States = $States[0].Split(',') }
Add-Type @'
using System;
using System.Runtime.InteropServices;
public class JJ {
  [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] public static extern IntPtr LoadImage(IntPtr h, string n, uint t, int cx, int cy, uint ld);
  [DllImport("user32.dll")] public static extern bool DestroyCursor(IntPtr h);
}
'@

$cell = 64 * $Zoom
$labelW = 96
$framesPerState = 12
$bmp = New-Object System.Drawing.Bitmap ($labelW + $cell * $framesPerState + 12), ($cell * $States.Count + 12)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::FromArgb(48, 50, 54))
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
$font = New-Object System.Drawing.Font 'Microsoft YaHei UI', 10, ([System.Drawing.FontStyle]::Bold)

function Get-Frames([string]$ani) {
  $b = [System.IO.File]::ReadAllBytes($ani)
  $res = @()
  $off = 12
  while ($off + 8 -le $b.Length) {
    $id = [System.Text.Encoding]::ASCII.GetString($b, $off, 4)
    $sz = [BitConverter]::ToUInt32($b, $off + 4)
    if ($id -eq 'LIST' -and [System.Text.Encoding]::ASCII.GetString($b, $off + 8, 4) -eq 'fram') {
      $p = $off + 12
      $end = [int]([math]::Min($b.Length, $off + 8 + $sz))
      while ($p + 8 -le $end) {
        $sid = [System.Text.Encoding]::ASCII.GetString($b, $p, 4)
        $ssz = [BitConverter]::ToUInt32($b, $p + 4)
        if ($sid -eq 'icon' -and $ssz -gt 0) {
          $chunk = New-Object byte[] $ssz
          [Array]::Copy($b, $p + 8, $chunk, 0, [int]$ssz)
          $res += , $chunk
        }
        if ($ssz -le 0) { break }
        $p += 8 + [int]$ssz + ([int]$ssz % 2)
      }
    }
    if ($sz -le 0 -or $sz -gt $b.Length) { break }
    $off += 8 + [int]$sz + ([int]$sz % 2)
  }
  return $res
}

$row = 0
foreach ($s in $States) {
  $frames = Get-Frames (Join-Path $Dir "$s.ani")
  $g.DrawString($s, $font, [System.Drawing.Brushes]::White, 4, ($row * $cell + 6))
  for ($i = 0; $i -lt $frames.Count; $i++) {
    $tmp = Join-Path $env:TEMP "g_$($s)_$i.cur"
    [System.IO.File]::WriteAllBytes($tmp, $frames[$i])
    $h = [JJ]::LoadImage([IntPtr]::Zero, $tmp, 2, 0, 0, 0x10)
    if ($h -ne [IntPtr]::Zero) {
      $ico = [System.Drawing.Icon]::FromHandle($h)
      $fb = $ico.ToBitmap()
      $g.DrawImage($fb, ($labelW + $i * $cell), ($row * $cell), $cell, $cell)
      $fb.Dispose()
      [JJ]::DestroyCursor($h) | Out-Null
    }
  }
  $row++
}
$g.Dispose()
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"已生成 $Out"