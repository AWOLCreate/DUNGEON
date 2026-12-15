# Phase IX tooling. Runs a static editor method in batch mode on the project this script sits in
# (the Phase IX worktree, which is its own test copy). Never point it at the main project.
#
#   .\Art\PhaseIX\ix-run.ps1 <Class.Method> <LogName>
param([Parameter(Mandatory)]$Method, [Parameter(Mandatory)]$LogName, [string[]]$Extra)

$root  = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if ((Split-Path $root -Leaf) -ne '.IXWork') { throw "refusing to run outside the .IXWork worktree: $root" }
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe'
$logs  = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Force $logs | Out-Null
$log = Join-Path $logs "$LogName.log"
$unityArgs = @('-batchmode','-projectPath',$root,'-executeMethod',$Method,'-logFile',$log)
if ($Extra) { $unityArgs += $Extra }
$p = Start-Process $unity -ArgumentList $unityArgs -PassThru
$p.WaitForExit()
"exit $($p.ExitCode)  log $log"
Select-String -Path $log -Pattern '^X ', 'results \d+ checks', 'error CS\d+', 'Exception' | Select-Object -Last 60 | ForEach-Object { $_.Line }
exit $p.ExitCode
