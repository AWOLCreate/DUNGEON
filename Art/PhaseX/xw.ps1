# Phase X worker tooling for the phase-x worktree (.XWork). Runs Unity in batch mode on the worktree itself,
# which is this worker's own copy: it never touches the main project, .PhaseXTest, .IXWork or .QAMirror.
#   .\Art\PhaseX\xw.ps1 run <Method> <LogName> [-Extra args]   run a static editor method
#   .\Art\PhaseX\xw.ps1 crew <LogName> [players]              scripted standalone rehearsal (needs Art/PhaseX/Test build)
param([Parameter(Mandatory)][ValidateSet('run','crew')]$Action, $A, $B, [string[]]$Extra, [int]$Timeout=1500)

$root  = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe'
$logs  = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Force $logs | Out-Null

if ($Action -eq 'run') {
    if (-not $A -or -not $B) { throw 'run needs <Method> <LogName>' }
    $log = Join-Path $logs "$B.log"
    $unityArgs = @('-batchmode','-projectPath',$root,'-executeMethod',$A,'-logFile',$log)
    if ($Extra) { $unityArgs += $Extra }
    $p = Start-Process $unity -ArgumentList $unityArgs -PassThru
    if (-not $p.WaitForExit($Timeout*1000)) { $p.Kill(); "TIMEOUT after $Timeout s" }
    "exit $($p.ExitCode)  log $log"
    Select-String -Path $log -Pattern '^X ', 'results \d+ checks', 'error CS\d+', 'Exception' | Select-Object -Last 60 | ForEach-Object { $_.Line }
    exit $p.ExitCode
}

$exe = Join-Path $PSScriptRoot 'Test\Dungeon.exe'
if (-not (Test-Path $exe)) { throw 'no build: run PhaseXBuild.Windows first' }
$n = if ($B) { [int]$B } else { 2 }
$procs = 0..($n-1) | ForEach-Object {
    $log = Join-Path $logs "$A-P$_.log"
    Start-Process $exe -ArgumentList (@('-crewTest',"$_","$n",'-crewLatency','30','-logFile',$log,'-screen-fullscreen','0','-screen-width','760','-screen-height','480')+$Extra) -PassThru
    if ($_ -eq 0) { Start-Sleep -Seconds 1 }
}
$procs | ForEach-Object { $_.WaitForExit(300000) | Out-Null; if (-not $_.HasExited) { $_.Kill() } }
0..($n-1) | ForEach-Object {
    $log = Join-Path $logs "$A-P$_.log"
    "== P$_ exit $($procs[$_].ExitCode)"
    Select-String -Path $log -Pattern '^CREW (joined|entered|grew|challenge|returned|guild|sale|timeout|done)', 'rehearsal', 'Exception' | Select-Object -Last 14 | ForEach-Object { $_.Line }
}
