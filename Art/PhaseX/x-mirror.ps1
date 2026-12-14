# Phase X tooling. Touches only .PhaseXTest and Art\PhaseX.
#
#   .\Art\PhaseX\x-mirror.ps1 sync                       copy Assets/Packages/ProjectSettings into .PhaseXTest
#   .\Art\PhaseX\x-mirror.ps1 run <Method> <LogName>     run a static editor method in the mirror (batch mode)
#   .\Art\PhaseX\x-mirror.ps1 crew <LogName> [players]   run the standalone build's scripted rehearsal with N local processes
param([Parameter(Mandatory)][ValidateSet('sync','run','crew')]$Action, $A, $B, [string[]]$Extra)

$root   = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$mirror = Join-Path $root '.PhaseXTest'
$unity  = 'C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe'
$logs   = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Force $mirror, $logs | Out-Null

if ($Action -eq 'sync') {
    foreach ($d in 'Assets','Packages','ProjectSettings') {
        robocopy (Join-Path $root $d) (Join-Path $mirror $d) /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy $d failed ($LASTEXITCODE)" }
    }
    "synced $(Get-Date -Format 'HH:mm:ss')"
    exit 0
}

if ($Action -eq 'run') {
    if (-not $A -or -not $B) { throw 'run needs <Method> <LogName>' }
    $log = Join-Path $logs "$B.log"
    $unityArgs = @('-batchmode','-projectPath',$mirror,'-executeMethod',$A,'-logFile',$log)
    if ($Extra) { $unityArgs += $Extra }
    $p = Start-Process $unity -ArgumentList $unityArgs -PassThru
    $p.WaitForExit()
    "exit $($p.ExitCode)  log $log"
    Select-String -Path $log -Pattern '^X ', 'results \d+ checks', 'error CS\d+', 'Exception' | Select-Object -Last 60 | ForEach-Object { $_.Line }
    exit $p.ExitCode
}

# crew
$exe = Join-Path $PSScriptRoot 'Test\Dungeon.exe'
if (-not (Test-Path $exe)) { throw 'no build: run PhaseXBuild.Windows first' }
$n = if ($B) { [int]$B } else { 2 }
$procs = 0..($n-1) | ForEach-Object {
    $log = Join-Path $logs "$A-P$_.log"
    Start-Process $exe -ArgumentList @('-crewTest',"$_","$n",'-crewLatency','30','-logFile',$log,'-screen-fullscreen','0','-screen-width','760','-screen-height','480') -PassThru
    if ($_ -eq 0) { Start-Sleep -Seconds 1 }
}
$procs | ForEach-Object { $_.WaitForExit(240000) | Out-Null; if (-not $_.HasExited) { $_.Kill() } }
0..($n-1) | ForEach-Object {
    $log = Join-Path $logs "$A-P$_.log"
    "== P$_ exit $($procs[$_].ExitCode)"
    Select-String -Path $log -Pattern '^CREW (joined|entered|grew|challenge|returned|guild|sale|timeout|done)', 'rehearsal', 'Exception' | Select-Object -Last 14 | ForEach-Object { $_.Line }
}
