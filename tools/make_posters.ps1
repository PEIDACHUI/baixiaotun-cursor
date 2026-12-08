param(
  [string]$Root = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针',
  [string]$OutDir = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\posters'
)
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public class CC3 { [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr LoadImage(IntPtr h, string n, uint t, int cx, int cy, uint ld); }
'@

$skinsDir = 'C:\Users\钉哥\Desktop\白小豚桌宠1.0版\白小豚桌宠1.0版-Windows\app\skins\tjb'
if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Force -Path $OutDir | Out-Null }
$W = 1080; $H = 1440

function RoundedPath([System.Drawing.RectangleF]$r, [float]$rad) {
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath
  $p.AddArc($r.X, $r.Y, $rad*2, $rad*2, 180, 90)
  $p.AddArc($r.Right - $rad*2, $r.Y, $rad*2, $rad*2, 270, 90)
  $p.AddArc($r.Right - $rad*2, $r.Bottom - $rad*2, $rad*2, $rad*2, 0, 90)
  $p.AddArc($r.X, $r.Bottom - $rad*2, $rad*2, $rad*2, 90, 90)
  $p.CloseFigure()
  return $p
}

function LoadSprite([string]$path, [int]$targetH) {
  $src = [System.Drawing.Bitmap]::FromFile($path)
  $minX=$src.Width; $minY=$src.Height; $maxX=-1; $maxY=-1
  for ($y=0; $y -lt $src.Height; $y+=2) {
    for ($x=0; $x -lt $src.Width; $x+=2) {
      if ($src.GetPixel($x,$y).A -gt 12) {
        if ($x -lt $minX){$minX=$x}; if ($x -gt $maxX){$maxX=$x}
        if ($y -lt $minY){$minY=$y}; if ($y -gt $maxY){$maxY=$y}
      }
    }
  }
  $crop = New-Object System.Drawing.Rectangle $minX, $minY, ($maxX-$minX+1), ($maxY-$minY+1)
  $w = [int][math]::Round($crop.Width * $targetH / $crop.Height)
  $cur = New-Object System.Drawing.Bitmap $crop.Width, $crop.Height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g0 = [System.Drawing.Graphics]::FromImage($cur)
  $g0.DrawImage($src, (New-Object System.Drawing.Rectangle 0,0,$crop.Width,$crop.Height), $crop, [System.Drawing.GraphicsUnit]::Pixel)
  $g0.Dispose()
  while (($cur.Width / 2) -ge $w -and ($cur.Height / 2) -ge $targetH) {
    $half = New-Object System.Drawing.Bitmap ([int]($cur.Width/2)), ([int]($cur.Height/2)), ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $gh = [System.Drawing.Graphics]::FromImage($half)
    $gh.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $gh.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $gh.DrawImage($cur, 0, 0, $half.Width, $half.Height)
    $gh.Dispose(); $cur.Dispose(); $cur = $half
  }
  $out = New-Object System.Drawing.Bitmap $w, $targetH, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $go = [System.Drawing.Graphics]::FromImage($out)
  $go.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $go.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
  $go.DrawImage($cur, 0, 0, $w, $targetH)
  $go.Dispose(); $cur.Dispose(); $src.Dispose()
  return $out
}

function LoadStrip([string]$skin) {
  $states = 'Arrow','Help','AppStarting','Wait','Crosshair','IBeam','NWPen','No','SizeNS','SizeWE','SizeNWSE','SizeNESW','SizeAll','UpArrow','Hand'
  $list = @()
  foreach ($s in $states) {
    $ani = Join-Path $Root "src\BaixiaotunCursor\assets\cursors\$skin\$s.ani"
    if (-not (Test-Path $ani)) { continue }
    $b = [IO.File]::ReadAllBytes($ani); $chunk = $null; $off = 12
    while ($off + 8 -le $b.Length) {
      $id = [Text.Encoding]::ASCII.GetString($b, $off, 4); $sz = [BitConverter]::ToUInt32($b, $off+4)
      if ($id -eq 'LIST') {
        $p = $off + 12
        while ($p + 8 -le $b.Length) {
          $sid = [Text.Encoding]::ASCII.GetString($b, $p, 4); $ssz = [BitConverter]::ToUInt32($b, $p+4)
          if ($sid -eq 'icon' -and $ssz -gt 0) { $chunk = New-Object byte[] $ssz; [Array]::Copy($b, $p+8, $chunk, 0, [int]$ssz); break }
          if ($ssz -le 0) { break }
          $p += 8 + [int]$ssz + ([int]$ssz % 2)
        }
      }
      if ($null -ne $chunk) { break }
      if ($sz -le 0 -or $sz -gt $b.Length) { break }
      $off += 8 + [int]$sz + ([int]$sz % 2)
    }
    if ($null -eq $chunk) { continue }
    $tmp = Join-Path $env:TEMP "strip3_$($skin)_$s.cur"
    [IO.File]::WriteAllBytes($tmp, $chunk)
    $hh = [CC3]::LoadImage([IntPtr]::Zero, $tmp, 2, 0, 0, 0x10)
    if ($hh -ne [IntPtr]::Zero) { $list += , ([System.Drawing.Icon]::FromHandle($hh).ToBitmap()) }
  }
  return $list
}

# 右对齐绘制
function DrawRight($g, [string]$text, $font, $brush, [float]$right, [float]$y) {
  $w = $g.MeasureString($text, $font).Width
  $g.DrawString($text, $font, $brush, ($right - $w), $y)
}

function DrawWrapped($g, [string]$text, $font, $brush, [float]$x, [float]$y, [float]$maxW, [float]$lineH) {
  $line = ''; $cy = $y
  foreach ($ch in $text.ToCharArray()) {
    $test = $line + $ch
    if ($g.MeasureString($test, $font).Width -gt $maxW -and $line.Length -gt 0) {
      $g.DrawString($line, $font, $brush, $x, $cy); $cy += $lineH; $line = [string]$ch
    } else { $line = $test }
  }
  if ($line.Length -gt 0) { $g.DrawString($line, $font, $brush, $x, $cy); $cy += $lineH }
  return $cy
}

function MakePoster([hashtable]$P) {
  $bmp = New-Object System.Drawing.Bitmap $W, $H, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
  $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias

  $bgTop = [System.Drawing.ColorTranslator]::FromHtml($P.BgTop)
  $bgBot = [System.Drawing.ColorTranslator]::FromHtml($P.BgBot)
  $accent = [System.Drawing.ColorTranslator]::FromHtml($P.Accent)
  $ink = [System.Drawing.ColorTranslator]::FromHtml($P.Ink)
  $sub = [System.Drawing.ColorTranslator]::FromHtml($P.Sub)

  $rectAll = New-Object System.Drawing.Rectangle 0, 0, $W, $H
  $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rectAll, $bgTop, $bgBot, 90.0
  $g.FillRectangle($brush, $rectAll); $brush.Dispose()

  $soft1 = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(30, $accent))
  $g.FillEllipse($soft1, -200, -240, 760, 760); $soft1.Dispose()
  $soft2 = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(20, $accent))
  $g.FillEllipse($soft2, ($W - 460), ($H - 340), 760, 760); $soft2.Dispose()

  $dot = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(22, $ink))
  for ($yy = 120; $yy -lt $H - 60; $yy += 36) {
    for ($xx = 40; $xx -lt $W - 40; $xx += 36) { $g.FillEllipse($dot, $xx, $yy, 3, 3) }
  }
  $dot.Dispose()

  $fBrand = New-Object System.Drawing.Font 'Microsoft YaHei UI', 28, ([System.Drawing.FontStyle]::Bold)
  $fBadge = New-Object System.Drawing.Font 'Microsoft YaHei UI', 20, ([System.Drawing.FontStyle]::Bold)
  $fBig   = New-Object System.Drawing.Font 'Microsoft YaHei UI', $P.HeadSize, ([System.Drawing.FontStyle]::Bold)
  $fMid   = New-Object System.Drawing.Font 'Microsoft YaHei UI', 42, ([System.Drawing.FontStyle]::Bold)
  $fLead  = New-Object System.Drawing.Font 'Microsoft YaHei UI', $P.LeadSize, ([System.Drawing.FontStyle]::Regular)
  $fSkin  = New-Object System.Drawing.Font 'Microsoft YaHei UI', 36, ([System.Drawing.FontStyle]::Bold)
  $fPoint = New-Object System.Drawing.Font 'Microsoft YaHei UI', 27, ([System.Drawing.FontStyle]::Regular)
  $fSmall = New-Object System.Drawing.Font 'Microsoft YaHei UI', 19, ([System.Drawing.FontStyle]::Regular)
  $fStrip = New-Object System.Drawing.Font 'Microsoft YaHei UI', 21, ([System.Drawing.FontStyle]::Bold)
  $fStatN = New-Object System.Drawing.Font 'Microsoft YaHei UI', 36, ([System.Drawing.FontStyle]::Bold)
  $fStatL = New-Object System.Drawing.Font 'Microsoft YaHei UI', 19, ([System.Drawing.FontStyle]::Regular)

  $inkBrush = New-Object System.Drawing.SolidBrush $ink
  $accBrush = New-Object System.Drawing.SolidBrush $accent
  $subBrush = New-Object System.Drawing.SolidBrush $sub

  $g.DrawString('白小豚指针', $fBrand, $inkBrush, 60, 44)

  $badgeText = '2.0 · 双形象'
  $bSize = $g.MeasureString($badgeText, $fBadge)
  $bRect = New-Object System.Drawing.RectangleF ($W - 60 - $bSize.Width - 40), 46, ($bSize.Width + 40), 44
  $bp = RoundedPath $bRect 22
  $g.FillPath($accBrush, $bp)
  $g.DrawString($badgeText, $fBadge, [System.Drawing.Brushes]::White, ($bRect.X + 20), ($bRect.Y + 8))

  $textX = if ($P.Mirror) { 520 } else { 60 }
  $colW  = if ($P.Mirror) { 500 } else { 580 }

  # 标题：按字体真实行高排
  $adv = $fBig.GetHeight($g) - 6
  $y = 150
  $g.DrawString($P.Line1, $fBig, $inkBrush, $textX, $y); $y += $adv
  $g.DrawString($P.Line2, $fBig, $accBrush, $textX, $y); $y += ($adv + 6)
  $y = DrawWrapped $g $P.Line3 $fMid $inkBrush $textX $y $colW ($fMid.GetHeight($g) - 2)
  $y += 10
  $y = DrawWrapped $g $P.Lead $fLead $subBrush $textX $y $colW ($fLead.GetHeight($g))
  $y += 24

  # 形象名胶囊
  $sSize = $g.MeasureString($P.SkinName, $fSkin)
  $skinRect = New-Object System.Drawing.RectangleF $textX, $y, ($sSize.Width + 40), ($fSkin.GetHeight($g) + 16)
  $sp = RoundedPath $skinRect 18
  $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(235, 255, 255, 255))), $sp)
  $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(70, $accent), 2)), $sp)
  $g.DrawString($P.SkinName, $fSkin, $accBrush, ($skinRect.X + 20), ($skinRect.Y + 6))
  $y = $skinRect.Bottom + 30

  # 卖点
  foreach ($pt in $P.Points) {
    $g.FillEllipse($accBrush, $textX, ($y + 15), 12, 12)
    $g.DrawString($pt, $fPoint, $inkBrush, ($textX + 28), $y)
    $y += 54
  }

  # 数据行
  $y += 18
  $statX = $textX
  foreach ($s in $P.Stats) {
    $g.DrawString($s[0], $fStatN, $accBrush, $statX, $y)
    $g.DrawString($s[1], $fStatL, $subBrush, ($statX + 4), ($y + 50))
    $statX += 190
  }
  $g.DrawLine((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(60, $accent), 2)), $textX, ($y - 16), ($textX + 110), ($y - 16))

  # 角色
  $char = LoadSprite $P.CharPath $P.CharH
  $cx = if ($P.Mirror) { 44 } else { ($W - $char.Width - 18) }
  $cy = 1002 - $char.Height
  $shadow = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(34, $ink))
  $g.FillEllipse($shadow, ($cx + $char.Width * 0.12), ($cy + $char.Height - 20), ($char.Width * 0.76), 38)
  $shadow.Dispose()
  $g.DrawImage($char, $cx, $cy, $char.Width, $char.Height)
  $char.Dispose()

  # 底部状态条
  $stripTop = 1050
  $barRect = New-Object System.Drawing.RectangleF 40, $stripTop, ($W - 80), 216
  $barPath = RoundedPath $barRect 26
  $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(242, 255, 255, 255))), $barPath)
  $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(40, $accent), 2)), $barPath)

  $g.DrawString('15 种状态，全部会动', $fStrip, $inkBrush, 72, ($stripTop + 22))
  DrawRight $g '12 帧循环 · 每帧 83ms' $fSmall $subBrush ($W - 72) ($stripTop + 26)

  $thumbs = LoadStrip $P.SkinKey
  $x = 72
  foreach ($t in $thumbs) {
    $g.DrawImage($t, $x, ($stripTop + 62), 50, 50)
    $t.Dispose()
    $x += 62
  }

  $g.DrawString('Windows 10 / 11 · 免安装单文件 · 一键还原', $fSmall, $subBrush, 72, ($stripTop + 164))
  DrawRight $g 'github.com/PEIDACHUI' $fSmall (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110, $sub))) ($W - 72) ($stripTop + 164)

  $g.Dispose()
  $out = Join-Path $OutDir $P.File
  $bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
  $bmp.Dispose()
  "已出: $out"
}

MakePoster @{
  File = '海报-黑橙TJB.png'
  SkinKey = 'tjb'
  SkinName = '黑橙 TJB 版'
  CharPath = Join-Path $skinsDir 'tjb-happy.png'
  CharH = 560
  Mirror = $false
  BgTop = '#FFFBF4'; BgBot = '#FFE9CE'
  Accent = '#F0862E'; Ink = '#3A2A1E'; Sub = '#A9856A'
  Line1 = '鼠标，'
  Line2 = '换仓鼠。'
  Line3 = '15 种状态全都会动'
  Lead = '普通箭头太无聊，换只抱青菜的仓鼠'
  Points = @('15 种系统指针，装完立刻生效','符号不动，动作全由仓鼠完成','免安装单文件，不需要管理员权限','随时一键还原，退回原指针')
}

MakePoster @{
  File = '海报-蓝色冲锋衣.png'
  SkinKey = 'blue'
  SkinName = '蓝色冲锋衣版'
  CharPath = Join-Path $skinsDir 'blue-happy.png'
  CharH = 560
  Mirror = $true
  BgTop = '#F8FCFF'; BgBot = '#D9E9F8'
  Accent = '#4E86C6'; Ink = '#1F3145'; Sub = '#7A93AC'
  Line1 = '同款仓鼠，'
  Line2 = '换件蓝衣。'
  Line3 = '动作更大，更活泼'
  Lead = '同一套 15 种指针，这套跳得更欢'
  Points = @('动作幅度加强约 1.45 倍','15 种状态同样是 12 帧循环','免安装单文件，不需要管理员权限','两套形象可切换，不用重启')
}
