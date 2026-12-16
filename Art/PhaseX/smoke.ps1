# Launches the main build for a short smoke run without touching the person's save.
# Before: copies Saves to Dungeon-polish\save-backup-<time> and renames it Saves.person-hold.
# After: moves the run's Saves to Dungeon-polish\smoke-saves-<time>, renames the person's back, and checks the hash.
# Usage: .\Art\PhaseX\smoke.ps1 [-Seconds 25] [-Extra '-arg','v']   prints "SMOKE errors N, save intact, settings intact"
param([int]$Seconds=25,[string[]]$Extra=@(),[string]$Build='Test',[string]$DataFolder='')
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
$exe=Join-Path $root "Art\PhaseX\$Build\Dungeon.exe"
# The release build carries the chosen names (RR-003), so its saves and settings live under them; development builds keep the old.
$identity=if($Build -eq 'Release'){'Xero Studios\DUNGEON'}else{'DefaultCompany\Dungeon'}
$data=if($DataFolder){$DataFolder}else{"$env:USERPROFILE\AppData\LocalLow\$identity"}   # -DataFolder: tests of this script only
$saves=Join-Path $data 'Saves';$hold=Join-Path $data 'Saves.person-hold'
$polish=Join-Path (Split-Path $root) 'Dungeon-polish'
$stamp=(Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmss')
# Whoever holds the person's save writes its process id here. A hold whose owner is gone (a crash, a killed shell) is
# restored before anything else: the run's own Saves are kept aside as evidence, never deleted.
$lock=Join-Path $data 'smoke.lock'
if(Test-Path $hold)
{
    $owner=if(Test-Path $lock){[int](Get-Content $lock -ErrorAction SilentlyContinue | Select-Object -First 1)}else{0}
    if($owner -and (Get-Process -Id $owner -ErrorAction SilentlyContinue)){throw "Another smoke run (process $owner) holds the person's save; try again when it ends."}
    if(Get-Process Dungeon -ErrorAction SilentlyContinue){throw "Saves.person-hold exists and a Dungeon.exe is running; not touching it."}
    New-Item -ItemType Directory -Force $polish|Out-Null
    if(Test-Path $saves){Move-Item $saves (Join-Path $polish "orphan-run-saves-$stamp")}
    Rename-Item $hold 'Saves'
    Remove-Item $lock -ErrorAction SilentlyContinue
    "SMOKE recovered the person's save from an earlier run that did not restore it"
}
# A release run copies the old-name save on launch: never while a development run has the person's save set aside.
if($Build -eq 'Release' -and !$DataFolder -and (Test-Path "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\Dungeon\Saves.person-hold")){throw "A development run has the person's save set aside; try the release run when it ends."}
$hadData=Test-Path $data   # a release build's folder does not exist until its first launch: leave it that way afterwards
New-Item -ItemType Directory -Force $data|Out-Null
Set-Content $lock $PID
$before=$null
if(Test-Path $saves)
{
    $backup=Join-Path $polish "save-backup-$stamp";New-Item -ItemType Directory -Force $backup|Out-Null
    Copy-Item "$saves\*" $backup -Recurse
    if(Test-Path "$saves\dungeon.save"){$before=(Get-FileHash "$saves\dungeon.save").Hash}
    Rename-Item $saves 'Saves.person-hold'
}
# The person's settings and progression stores (PlayerPrefs) live in the registry: export the key, remove it for the run,
# keep what the run wrote as evidence, and import the person's copy back.
$regKey="HKCU\Software\$identity";$regPs="HKCU:\Software\$identity"
$regBackup=Join-Path $polish "prefs-backup-$stamp.reg";$hadPrefs=Test-Path $regPs
if($hadPrefs){New-Item -ItemType Directory -Force $polish|Out-Null;& reg.exe export $regKey $regBackup /y|Out-Null;if($LASTEXITCODE -ne 0 -or !(Test-Path $regBackup)){if(Test-Path $hold){Rename-Item $hold 'Saves'};throw "Could not export $regKey; nothing was run."};Remove-Item $regPs -Recurse -Force}
$prefsBefore=if($hadPrefs){(Get-FileHash $regBackup).Hash}else{""}
$note=Join-Path $data 'migrated-from-DefaultCompany.txt';$hadNote=Test-Path $note
$log=Join-Path $env:TEMP "smoke-$stamp.log"
try
{
    $p=Start-Process $exe -ArgumentList (@('-logFile',$log)+$Extra) -PassThru
    Start-Sleep $Seconds
    if(!$p.HasExited){Stop-Process -Id $p.Id}
    $p.WaitForExit(10000)|Out-Null
}
finally
{
    if(Test-Path $saves){$out=Join-Path $polish "smoke-saves-$stamp";Move-Item $saves $out}
    # A release run migrates the old save into its own folder; that note must not stop the person's own first launch from migrating.
    if(!$hadNote -and (Test-Path $note)){New-Item -ItemType Directory -Force $polish|Out-Null;Move-Item $note (Join-Path $polish "smoke-migration-note-$stamp.txt")}
    if(Test-Path $hold){Rename-Item $hold 'Saves'}
    if(Test-Path $regPs){& reg.exe export $regKey (Join-Path $polish "smoke-prefs-$stamp.reg") /y|Out-Null;Remove-Item $regPs -Recurse -Force}
    if($hadPrefs){$null=cmd.exe /c "reg import `"$regBackup`" >nul 2>&1"}
    Remove-Item $lock -ErrorAction SilentlyContinue
}
if(!$hadData -and (Test-Path $data) -and !(Test-Path $hold)){Move-Item $data (Join-Path $polish "smoke-data-folder-$stamp")}
$errors=(Select-String -Path $log -Pattern 'Exception|Error' -ErrorAction SilentlyContinue|Where-Object{$_.Line -notmatch 'without errors|exceptions logged: 0'}|Measure-Object).Count
$intact=$true
if($before){$intact=((Get-FileHash "$saves\dungeon.save").Hash -eq $before)}
$check="$env:TEMP\prefs-check-$stamp.reg"
$prefsIntact=!(Test-Path $regPs)
if($hadPrefs){$prefsIntact=$false;if(Test-Path $regPs){& reg.exe export $regKey $check /y|Out-Null;$prefsIntact=((Get-FileHash $check).Hash -eq $prefsBefore)}}
"SMOKE errors $errors, save intact $intact, settings intact $prefsIntact, log $log"
