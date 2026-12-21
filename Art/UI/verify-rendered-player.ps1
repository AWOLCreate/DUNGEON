param(
    [int]$Width=1600,
    [int]$Height=1000,
    [ValidateSet('title','sheets','phases','hud','inventory','pack2','hudperf','combatperf','advanced')]
    [string]$Mode='sheets',
    [string]$Exe='',
    [switch]$D3D11
)
$ErrorActionPreference='Stop'
$project=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(!$Exe){$Exe=Join-Path $project 'Dungeon-polish/GuildPreview/Dungeon.exe'}
Add-Type -AssemblyName System.Windows.Forms
if(!('DungeonCaptureWindow' -as [type])){
    Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class DungeonCaptureWindow {
    public struct Rect { public int left,top,right,bottom; }
    public delegate bool Each(IntPtr window,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Each callback,IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Rect rect);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
    public static IntPtr Find(int pid) {
        IntPtr found=IntPtr.Zero; long largest=0;
        EnumWindows((window,data)=>{
            uint owner; GetWindowThreadProcessId(window,out owner); Rect rect;
            if(owner==pid && GetClientRect(window,out rect)){
                long size=(long)(rect.right-rect.left)*(rect.bottom-rect.top);
                if(size>largest){largest=size;found=window;}
            }
            return true;
        },IntPtr.Zero);
        return found;
    }
}
'@
}
$display=[System.Windows.Forms.Screen]::AllScreens | Where-Object {!$_.Primary} | Select-Object -First 1
if(!$display){throw 'A secondary display is required for this rendered capture runner.'}
$prefix=if($D3D11){'D3D11'}else{''}
$folder=Join-Path $project ("Dungeon-polish/"+$prefix+"Rendered"+$Mode+$Width+"x"+$Height)
$log=$folder+'.log'
$arguments=@('-mute','-popupwindow','-screen-fullscreen','0','-screen-width',"$Width",'-screen-height',"$Height",
    '-uiWaitForWindow','-uishots',('"{0}"' -f $folder),'-uiScript',$Mode,'-logFile',('"{0}"' -f $log))
if($D3D11){$arguments+='-force-d3d11'}
$player=$null
try {
    $player=Start-Process -WindowStyle Hidden -PassThru -FilePath $Exe -ArgumentList $arguments
    $until=[DateTime]::UtcNow.AddSeconds(20)
    $window=[DungeonCaptureWindow]::Find($player.Id)
    while($window -eq [IntPtr]::Zero -and !$player.HasExited -and [DateTime]::UtcNow -lt $until){
        Start-Sleep -Milliseconds 100
        $player.Refresh()
        $window=[DungeonCaptureWindow]::Find($player.Id)
    }
    if($window -eq [IntPtr]::Zero){throw 'The test player did not create a render window.'}
    # Keep its right edge on the secondary screen, with no activation or z-order change.
    $x=if($Width -gt $display.Bounds.Width){$display.Bounds.Right-$Width}else{$display.Bounds.X+[int](($display.Bounds.Width-$Width)/2)}
    $y=$display.Bounds.Y+[int](($display.Bounds.Height-$Height)/2)
    if(![DungeonCaptureWindow]::SetWindowPos($window,[IntPtr]::Zero,$x,$y,$Width,$Height,0x0054)){
        throw 'Could not position the test render window.'
    }
    if(!$player.WaitForExit(180000)){throw 'The capture player exceeded its deadline.'}
    Get-Content -LiteralPath (Join-Path $folder ("UiShots-"+$Mode+".txt")) -Tail 4
    if($player.ExitCode -ne 0){throw "Capture failed with exit code $($player.ExitCode). See $log"}
}
finally {
    if($player -and !$player.HasExited){$player.Kill();$player.WaitForExit()}
}
