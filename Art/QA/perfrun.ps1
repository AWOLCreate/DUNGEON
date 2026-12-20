# QA performance and probe players, run with the same save protection as Art\PhaseX\smoke.ps1 ("save hold"), but launched
# only through Art\Super\screen2.ps1 (muted, windowed, on the monitor that holds the Claude window).
#
# Before: refuses if another hold is live; recovers an orphaned hold as smoke.ps1 does; copies the person's Saves to
#         Dungeon-qa-scratch\perfrun\save-backup-<time>, renames it Saves.person-hold, exports and removes the person's PlayerPrefs key;
#         moves the player's own identity (its data folder and registry key) aside, so its first launch finds nothing to
#         migrate and starts clean.
# After:  moves what the run wrote to Dungeon-qa-scratch\perfrun\qa-perf-<time>, renames the person's Saves back, imports the person's
#         settings back, and compares the save's hash. Prints "PERFRUN <label> exit, save intact True|False, settings intact".
#
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File Art\QA\perfrun.ps1 -Exe <Dungeon.exe> -Company DungeonQA
#        -Product DungeonSuperPerf [-Extra '-superperf','<folder>',...] [-Timeout 900]
param([Parameter(Mandatory)][string]$Exe,[string]$Company='DungeonQA',[string]$Product='DungeonSuperPerf',[string[]]$Extra=@(),[int]$Timeout=900)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
$screen2=Join-Path $root 'Art\Super\screen2.ps1'
$low="$env:USERPROFILE\AppData\LocalLow"
$data=Join-Path $low 'DefaultCompany\Dungeon'
$saves=Join-Path $data 'Saves';$hold=Join-Path $data 'Saves.person-hold';$lock=Join-Path $data 'smoke.lock'
# Evidence and the person's save copy go outside every checkout (smoke.ps1 run from a worktree would write into the main one).
$polish='C:\Users\Titan\Documents\Dungeon-qa-scratch\perfrun'
$stamp=(Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmss')
$evidence=Join-Path $polish "qa-perf-$stamp"
if($Company -eq 'DefaultCompany' -or $Company -eq 'Xero Studios'){throw "perfrun runs players under a scratch identity only, not $Company."}
New-Item -ItemType Directory -Force $polish|Out-Null
if(Test-Path $hold)
{
    $owner=if(Test-Path $lock){[int](Get-Content $lock -ErrorAction SilentlyContinue | Select-Object -First 1)}else{0}
    if($owner -and (Get-Process -Id $owner -ErrorAction SilentlyContinue)){throw "Another run (process $owner) holds the person's save; try again when it ends."}
    if(Get-Process Dungeon -ErrorAction SilentlyContinue){throw "Saves.person-hold exists and a Dungeon.exe is running; not touching it."}
    if(Test-Path $saves){Move-Item $saves (Join-Path $polish "orphan-run-saves-$stamp")}
    Rename-Item $hold 'Saves'
    Remove-Item $lock -ErrorAction SilentlyContinue
    "PERFRUN recovered the person's save from an earlier run that did not restore it"
}
if(Get-Process Dungeon -ErrorAction SilentlyContinue){throw "A Dungeon.exe is already running; not holding the save under it."}
New-Item -ItemType Directory -Force $evidence|Out-Null
Set-Content $lock $PID
$before=$null
if(Test-Path $saves)
{
    $backup=Join-Path $polish "save-backup-$stamp";New-Item -ItemType Directory -Force $backup|Out-Null
    Copy-Item "$saves\*" $backup -Recurse
    if(Test-Path "$saves\dungeon.save"){$before=(Get-FileHash "$saves\dungeon.save").Hash}
    Rename-Item $saves 'Saves.person-hold'
}
$regKey='HKCU\Software\DefaultCompany\Dungeon';$regPs='HKCU:\Software\DefaultCompany\Dungeon'
$regBackup=Join-Path $polish "prefs-backup-$stamp.reg";$hadPrefs=Test-Path $regPs
if($hadPrefs){& reg.exe export $regKey $regBackup /y|Out-Null;if($LASTEXITCODE -ne 0 -or !(Test-Path $regBackup)){if(Test-Path $hold){Rename-Item $hold 'Saves'};Remove-Item $lock -ErrorAction SilentlyContinue;throw "Could not export $regKey; nothing was run."};Remove-Item $regPs -Recurse -Force}
# The player's own identity: set aside before the run (a copy migrated by an earlier launch is kept as evidence, not deleted).
$mine=Join-Path $low "$Company\$Product";$mineKey="HKCU\Software\$Company\$Product";$minePs="HKCU:\Software\$Company\$Product"
if(Test-Path $mine){Move-Item $mine (Join-Path $evidence 'identity-before')}
if(Test-Path $minePs){& reg.exe export $mineKey (Join-Path $evidence 'identity-before.reg') /y|Out-Null;Remove-Item $minePs -Recurse -Force}
$code='none'
try
{
    $r=& $screen2 -Exe $Exe -Extra $Extra
    "PERFRUN $r"
    $procId=[int]([regex]::Match("$r",'pid (\d+)').Groups[1].Value)
    if(!$procId){throw "screen2.ps1 did not start the player: $r"}
    $t=0;while((Get-Process -Id $procId -ErrorAction SilentlyContinue) -and $t -lt $Timeout){Start-Sleep 5;$t+=5}
    if(Get-Process -Id $procId -ErrorAction SilentlyContinue){Stop-Process -Id $procId;$code="stopped after $Timeout s"}else{$code="exited after $t s"}
}
finally
{
    if(Test-Path $mine){Move-Item $mine (Join-Path $evidence 'identity-after')}
    if(Test-Path $minePs){& reg.exe export $mineKey (Join-Path $evidence 'identity-after.reg') /y|Out-Null;Remove-Item $minePs -Recurse -Force}
    if(Test-Path $saves){Move-Item $saves (Join-Path $evidence 'person-identity-saves-written')}
    if(Test-Path $hold){Rename-Item $hold 'Saves'}
    if(Test-Path $regPs){& reg.exe export $regKey (Join-Path $evidence 'person-identity-prefs-written.reg') /y|Out-Null;Remove-Item $regPs -Recurse -Force}
    if($hadPrefs){$null=cmd.exe /c "reg import `"$regBackup`" >nul 2>&1"}
    Remove-Item $lock -ErrorAction SilentlyContinue
}
$intact=$true;if($before){$intact=((Get-FileHash "$saves\dungeon.save").Hash -eq $before)}
$prefs=if($hadPrefs){Test-Path $regPs}else{-not (Test-Path $regPs)}
"PERFRUN $code, save intact $intact, settings intact $prefs, evidence $evidence"
