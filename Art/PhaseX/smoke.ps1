# Launches the main build for a short smoke run without touching the person's save.
# Before: copies Saves to Dungeon-polish\save-backup-<time> and renames it Saves.person-hold.
# After: moves the run's Saves to Dungeon-polish\smoke-saves-<time>, renames the person's back, and checks the hash.
# Usage: .\Art\PhaseX\smoke.ps1 [-Seconds 25] [-Extra '-arg','v']   prints "SMOKE errors N, save intact, settings intact"
param([int]$Seconds=25,[string[]]$Extra=@(),[string]$Build='Test')
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
$exe=Join-Path $root "Art\PhaseX\$Build\Dungeon.exe"
$data="$env:USERPROFILE\AppData\LocalLow\DefaultCompany\Dungeon"
$saves=Join-Path $data 'Saves';$hold=Join-Path $data 'Saves.person-hold'
$polish=Join-Path (Split-Path $root) 'Dungeon-polish'
$stamp=(Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmss')
if(Test-Path $hold){throw "Saves.person-hold already exists: an earlier run did not restore. Restore it by hand first."}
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
$regKey='HKCU\Software\DefaultCompany\Dungeon';$regPs='HKCU:\Software\DefaultCompany\Dungeon'
$regBackup=Join-Path $polish "prefs-backup-$stamp.reg";$hadPrefs=Test-Path $regPs
if($hadPrefs){New-Item -ItemType Directory -Force $polish|Out-Null;& reg.exe export $regKey $regBackup /y|Out-Null;if($LASTEXITCODE -ne 0 -or !(Test-Path $regBackup)){if(Test-Path $hold){Rename-Item $hold 'Saves'};throw "Could not export $regKey; nothing was run."};Remove-Item $regPs -Recurse -Force}
$prefsBefore=if($hadPrefs){(Get-FileHash $regBackup).Hash}else{""}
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
    if(Test-Path $hold){Rename-Item $hold 'Saves'}
    if(Test-Path $regPs){& reg.exe export $regKey (Join-Path $polish "smoke-prefs-$stamp.reg") /y|Out-Null;Remove-Item $regPs -Recurse -Force}
    if($hadPrefs){$null=cmd.exe /c "reg import `"$regBackup`" >nul 2>&1"}
}
$errors=(Select-String -Path $log -Pattern 'Exception|Error' -ErrorAction SilentlyContinue|Where-Object{$_.Line -notmatch 'without errors|exceptions logged: 0'}|Measure-Object).Count
$intact=$true
if($before){$intact=((Get-FileHash "$saves\dungeon.save").Hash -eq $before)}
$check="$env:TEMP\prefs-check-$stamp.reg"
$prefsIntact=!(Test-Path $regPs)
if($hadPrefs){$prefsIntact=$false;if(Test-Path $regPs){& reg.exe export $regKey $check /y|Out-Null;$prefsIntact=((Get-FileHash $check).Hash -eq $prefsBefore)}}
"SMOKE errors $errors, save intact $intact, settings intact $prefsIntact, log $log"
