param([int]$X, [int]$Y, [string]$Out = 'shot.png', [string]$ProcName = '白小豚指针')

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public class M {
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  public struct RECT { public int L, T, R, B; }
}
'@

$p = Get-Process -Name $ProcName | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
$h = $p.MainWindowHandle
[void][M]::SetForegroundWindow($h)
$r = New-Object M+RECT
[void][M]::GetWindowRect($h, [ref]$r)
[void][M]::SetCursorPos(($r.L + $X), ($r.T + $Y))
Start-Sleep -Milliseconds 250
[M]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)   # left down
Start-Sleep -Milliseconds 60
[M]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)   # left up
Start-Sleep -Milliseconds 900
[void][M]::SetCursorPos(($r.L + 520), ($r.T + 700))  # 移开鼠标，避免 hover
Start-Sleep -Milliseconds 500

$rr = New-Object M+RECT
[void][M]::GetWindowRect($h, [ref]$rr)
$w = $rr.R - $rr.L; $hh = $rr.B - $rr.T
$bmp = New-Object System.Drawing.Bitmap $w, $hh
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($rr.L, $rr.T, 0, 0, (New-Object System.Drawing.Size $w, $hh))
$g.Dispose()
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"已点击($X,$Y) 并截图: $Out"