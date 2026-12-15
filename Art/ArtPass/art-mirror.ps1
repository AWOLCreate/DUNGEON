# Art pass tooling. Works on the art worktree (.ArtWork) and its own Unity test copy (.ArtTest), never the main project.
#
#   .\Art\ArtPass\art-mirror.ps1 sync                     copy Assets/Packages/ProjectSettings into .ArtTest
#   .\Art\ArtPass\art-mirror.ps1 back <folder>            copy Unity-made files (.meta, .mat) under Assets\<folder> back from .ArtTest
#   .\Art\ArtPass\art-mirror.ps1 run <Method> <LogName>   run a static editor method in .ArtTest (batch mode)
param([Parameter(Mandatory)][ValidateSet('sync','back','run')]$Action, $A, $B)

$work   = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$mirror = Join-Path (Split-Path $work -Parent) '.ArtTest'
$unity  = 'C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe'
$logs   = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Force $mirror, $logs | Out-Null

if ($Action -eq 'sync') {
    foreach ($d in 'Assets','Packages','ProjectSettings') {
        robocopy (Join-Path $work $d) (Join-Path $mirror $d) /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy $d failed ($LASTEXITCODE)" }
    }
    "synced $(Get-Date -Format 'HH:mm:ss')"
    exit 0
}

if ($Action -eq 'back') {
    robocopy (Join-Path $mirror "Assets\$A") (Join-Path $work "Assets\$A") *.meta *.mat *.prefab *.asset /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    "copied back Assets\$A ($LASTEXITCODE)"
    exit 0
}

if (-not $A -or -not $B) { throw 'run needs <Method> <LogName>' }
$log = Join-Path $logs "$B.log"
$p = Start-Process $unity -ArgumentList @('-batchmode','-projectPath',$mirror,'-executeMethod',$A,'-logFile',$log) -PassThru
$p.WaitForExit()
"exit $($p.ExitCode)  log $log"
Select-String -Path $log -Pattern '^ART ', '^X ', 'results \d+ checks', 'error CS\d+', 'Exception' | Select-Object -Last 60 | ForEach-Object { $_.Line }
exit $p.ExitCode
