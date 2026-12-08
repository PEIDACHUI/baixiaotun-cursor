param([string]$GenRoot = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\_recon\gen')

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public class PP { [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr LoadImage(IntPtr h, string n, uint t, int cx, int cy, uint ld); }
'@
function Decode([string]$ani) {
  $b = [System.IO.File]::ReadAllBytes($ani); $res=@(); $off=12
  while ($off+8 -le $b.Length) {
    $id=[Text.Encoding]::ASCII.GetString($b,$off,4); $sz=[BitConverter]::ToUInt32($b,$off+4)
    if ($id -eq 'LIST') { $p=$off+12; $end=[int][math]::Min($b.Length,$off+8+$sz)
      while ($p+8 -le $end) { $sid=[Text.Encoding]::ASCII.GetString($b,$p,4); $ssz=[BitConverter]::ToUInt32($b,$p+4)
        if ($sid -eq 'icon' -and $ssz -gt 0) { $c=New-Object byte[] $ssz; [Array]::Copy($b,$p+8,$c,0,[int]$ssz); $res+=,$c }
        if ($ssz -le 0){break}; $p += 8+[int]$ssz+([int]$ssz%2) } }
    if ($sz -le 0 -or $sz -gt $b.Length){break}; $off += 8+[int]$sz+([int]$sz%2) }
  return $res
}
$states = 'Arrow','Help','AppStarting','Wait','Crosshair','IBeam','NWPen','No','SizeNS','SizeWE','SizeNWSE','SizeNESW','SizeAll','UpArrow','Hand'
foreach ($skin in 'tjb','blue') {
  $bad = @()
  foreach ($s in $states) {
    $fr = Decode (Join-Path $GenRoot "$skin\$s.ani")
    for ($i=0; $i -lt $fr.Count; $i++) {
      $tmp = Join-Path $env:TEMP "q_$($skin)_$($s)_$i.cur"; [IO.File]::WriteAllBytes($tmp, $fr[$i])
      $h = [PP]::LoadImage([IntPtr]::Zero,$tmp,2,0,0,0x10)
      $bmp = [System.Drawing.Icon]::FromHandle($h).ToBitmap()
      $hit = $false
      for ($y=0; $y -lt 64; $y++) { if ($bmp.GetPixel(63,$y).A -gt 20) { $hit=$true; break } }   # 只看右边缘
      if (-not $hit) { for ($x=0; $x -lt 64; $x++) { if ($bmp.GetPixel($x,0).A -gt 20) { $hit=$true; break } } }   # 以及上边缘
      if ($hit) { $bad += "$s/#$i" }
      $bmp.Dispose()
    }
  }
  "$skin : 触边帧 $($bad.Count)  $(if ($bad.Count) { ($bad | Select-Object -First 8) -join ', ' })"
}