# Launches the main build for a short smoke run without touching the person's save.
# Before: copies Saves to Dungeon-polish\save-backup-<time> and renames it Saves.person-hold.
# After: moves the run's Saves to Dungeon-polish\smoke-saves-<time>, renames the person's back, and checks the hash.
# Usage: .\Art\PhaseX\smoke.ps1 [-Seconds 25] [-Extra '-arg','v']   prints "SMOKE errors N, save intact True/False"
param([int]$Seconds=25,[string[]]$Extra=@())
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
$exe=Join-Path $root 'Art\PhaseX\Test\Dungeon.exe'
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
}
$errors=(Select-String -Path $log -Pattern 'Exception|Error' -ErrorAction SilentlyContinue|Where-Object{$_.Line -notmatch 'without errors'}|Measure-Object).Count
$intact=$true
if($before){$intact=((Get-FileHash "$saves\dungeon.save").Hash -eq $before)}
"SMOKE errors $errors, save intact $intact, log $log"
