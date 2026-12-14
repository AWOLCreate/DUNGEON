# QA agent tooling. Owned by the QA session. Touches only .QAMirror and Art\QA.
#
#   .\Art\QA\qa-mirror.ps1 sync            snapshot Assets/Packages/ProjectSettings into .QAMirror and add the QA editor scripts
#   .\Art\QA\qa-mirror.ps1 run <Method> <LogName> [extra unity args]
#                                          run a static editor method in the QA mirror, batch mode, below-normal priority
#
# The main project and .MotionTest (owned by the Phase IX session) are only ever read.
param([Parameter(Mandatory)][ValidateSet('sync','run')]$Action, $Method, $LogName, [string[]]$Extra)

$root   = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$mirror = Join-Path $root '.QAMirror'
$unity  = 'C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe'
$logs   = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Force $mirror, $logs | Out-Null

if ($Action -eq 'sync') {
    foreach ($d in 'Assets','Packages','ProjectSettings') {
        # /MIR inside the mirror only; /XD keeps the QA scripts folder from being purged
        robocopy (Join-Path $root $d) (Join-Path $mirror $d) /MIR /XD QA /R:1 /W:1 /NFL /NDL /NJH /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy $d failed ($LASTEXITCODE)" }
    }
    $qa = Join-Path $mirror 'Assets\Editor\QA'
    New-Item -ItemType Directory -Force $qa | Out-Null
    robocopy (Join-Path $PSScriptRoot 'Editor') $qa *.cs /MIR /R:1 /W:1 /NFL /NDL /NJH /NP | Out-Null
    $stamp = Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
    Set-Content (Join-Path $mirror 'QA_SNAPSHOT.txt') "Snapshot of main project taken $stamp" -Encoding utf8
    "synced $stamp"
    exit 0
}

if (-not $Method -or -not $LogName) { throw 'run needs <Method> <LogName>' }
$log = Join-Path $logs "$LogName.log"
$unityArgs = @('-batchmode','-projectPath',$mirror,'-executeMethod',$Method,'-logFile',$log)
if ($Extra) { $unityArgs += $Extra }
$p = Start-Process $unity -ArgumentList $unityArgs -PassThru
try { $p.PriorityClass = 'BelowNormal' } catch {}
$p.WaitForExit()
"exit $($p.ExitCode)  log $log"
Select-String -Path $log -Pattern '^QA (PASS|FAIL|INFO|RESULT)', 'error CS\d+', 'Exception' | Select-Object -Last 60 | ForEach-Object { $_.Line }
exit $p.ExitCode
