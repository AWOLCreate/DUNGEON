# Launch a built DUNGEON player for a visual check: muted, windowed, and moved onto the monitor that holds the Claude window
# (the person's "monitor 2"); never onto the person's working monitor. Save safety is separate: wrap a run of the real game in
# smoke.ps1's save hold, or point the build at a scratch save. Usage:
#   powershell -NoProfile -ExecutionPolicy Bypass -File Art\Super\screen2.ps1 -Exe <path to Dungeon.exe> [-Extra '-flag','v'] [-Width 1600 -Height 900]
param([Parameter(Mandatory)][string]$Exe,[string[]]$Extra=@(),[int]$Width=1600,[int]$Height=900,[int]$Wait=60)
Add-Type -AssemblyName System.Windows.Forms
Add-Type @'
using System; using System.Runtime.InteropServices;
public class Win2 {
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
  public struct R { public int L,T,Rt,B; }
}
'@
$claude = Get-Process | Where-Object { $_.MainWindowHandle -ne 0 -and $_.ProcessName -eq 'claude' } | Select-Object -First 1
if (-not $claude) { Write-Output 'REFUSED: no Claude window found to locate monitor 2'; exit 2 }
$r = New-Object Win2+R; [void][Win2]::GetWindowRect($claude.MainWindowHandle, [ref]$r)
$cx = [int](($r.L + $r.Rt) / 2); $cy = [int](($r.T + $r.B) / 2)
$screen = [System.Windows.Forms.Screen]::AllScreens | Where-Object { $_.Bounds.Contains($cx, $cy) } | Select-Object -First 1
if (-not $screen -or $screen.Primary) { Write-Output "REFUSED: Claude window is not on a secondary monitor ($cx,$cy)"; exit 2 }
$b = $screen.WorkingArea
$args2 = @('-mute', '-screen-fullscreen', '0', '-screen-width', "$Width", '-screen-height', "$Height", '-popupwindow') + $Extra
$p = Start-Process $Exe -ArgumentList $args2 -PassThru -WindowStyle Minimized
$t = 0
while ($t -lt $Wait -and $p.MainWindowHandle -eq 0 -and -not $p.HasExited) { Start-Sleep -Milliseconds 100; $p.Refresh(); $t += 0.1 }
if ($p.MainWindowHandle -ne 0) {
  [void][Win2]::SetWindowPos($p.MainWindowHandle, [IntPtr]::Zero, $b.X + [int](($b.Width - $Width) / 2), $b.Y + [int](($b.Height - $Height) / 2), $Width, $Height, 0x0040)
  Write-Output "player pid $($p.Id) on $($screen.DeviceName) $($b)"
} else { Write-Output "player pid $($p.Id) has no window yet (exited=$($p.HasExited))" }
