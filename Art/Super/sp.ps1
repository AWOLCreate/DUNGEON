# Super-prompt pass tooling: run one static editor method for a worker.
#   powershell -ExecutionPolicy Bypass -File Art\Super\sp.ps1 -Tree <worktree> -Mirror <unity copy> -Method Class.Method -Log Name [-Extra '-a','b'] [-Timeout 1500]
# Copies the worker's Assets/Packages/ProjectSettings into its own Unity copy (never the main project), runs Unity in batch
# mode there, and prints the result lines. Logs go to C:\Users\Titan\Documents\Dungeon-logs\<Log>.log (outside the repo).
# Refuses to start if a Unity process already has that copy open.
# -AudioMuted: for trials that need a live audio device (mixer levels, sound cues). The copy keeps audio ON
# (m_DisableAudio 0) but Unity gets -mute: QuietLaunch (player) and QuietPlay (editor) hold AudioListener.volume at 0 and
# the editor's master mute on, and log "QUIET AudioListener.volume == 0" at the start of play. Nothing is audible.
param([Parameter(Mandatory)][string]$Tree, [Parameter(Mandatory)][string]$Mirror, [Parameter(Mandatory)][string]$Method,
      [Parameter(Mandatory)][string]$Log, [string[]]$Extra, [int]$Timeout = 1500, [switch]$NoSync, [switch]$AudioMuted, [switch]$SharedPrefs)

$unity = 'C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe'
$main  = 'C:\Users\Titan\Documents\Dungeon'
$logs  = 'C:\Users\Titan\Documents\Dungeon-logs'
New-Item -ItemType Directory -Force $logs | Out-Null
$Tree = (Resolve-Path $Tree).Path.TrimEnd('\'); $Mirror = (Resolve-Path $Mirror).Path.TrimEnd('\')
if ($Mirror -ieq $main) { throw 'never run Unity on the main project (the person keeps an editor on it)' }

$busy = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -and $_.CommandLine -like "*$Mirror*" }
if ($busy) { throw "Unity already has $Mirror open (pid $($busy.ProcessId)); wait for it" }
Remove-Item (Join-Path $Mirror 'Temp\UnityLockfile') -ErrorAction SilentlyContinue

if (-not $NoSync -and $Tree -ine $Mirror) {
    foreach ($d in 'Assets','Packages','ProjectSettings') {
        robocopy (Join-Path $Tree $d) (Join-Path $Mirror $d) /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy $d failed ($LASTEXITCODE)" }
    }
}
# Silent and off-screen: the person uses the monitor for other work. Audio is disabled in the test copy only (never in the
# worktree or the main project), Unity runs in batch mode (no window), and nothing here starts a player build or game window.
$am = Join-Path $Mirror 'ProjectSettings\AudioManager.asset'
if (Test-Path $am) {
    if ($AudioMuted) { (Get-Content $am -Raw) -replace 'm_DisableAudio: 1','m_DisableAudio: 0' | Set-Content $am -NoNewline }
    else { (Get-Content $am -Raw) -replace 'm_DisableAudio: 0','m_DisableAudio: 1' | Set-Content $am -NoNewline }
}
# Each Unity copy keeps its own PlayerPrefs. The editor files them in the registry under company\product, so every copy
# of this project shared one set and parallel trials wrote over each other's stores (Dungeon.Creatures, Dungeon.Traps).
# The copy (never the worktree or the main project) gets a product name of its own: "Dungeon-<copy folder>".
# -SharedPrefs keeps the project's own product name (for a run that makes a player build meant to carry it).
$ps = Join-Path $Mirror 'ProjectSettings\ProjectSettings.asset'
if ((Test-Path $ps) -and -not $SharedPrefs) {
    $own = 'Dungeon-' + ((Split-Path $Mirror -Leaf) -replace '[^A-Za-z0-9]', '')
    (Get-Content $ps -Raw) -replace '(?m)^(\s*productName:) .*$', "`$1 $own" | Set-Content $ps -NoNewline
}
$file = Join-Path $logs "$Log.log"
# -Method compile only compiles and imports, then quits.
$args2 = if ($Method -eq 'compile') { @('-batchmode','-quit','-projectPath',$Mirror,'-logFile',$file) } else { @('-batchmode','-projectPath',$Mirror,'-executeMethod',$Method,'-logFile',$file) }
if ($AudioMuted) { $args2 += '-mute' }
if ($Extra) { $args2 += $Extra }
$p = Start-Process $unity -ArgumentList $args2 -PassThru -WindowStyle Hidden
if (-not $p.WaitForExit($Timeout * 1000)) { $p.Kill(); "TIMEOUT after $Timeout s" }
"exit $($p.ExitCode)  log $file"
if ($AudioMuted -and $Method -ne 'compile' -and -not (Select-String -Path $file -Pattern 'QUIET AudioListener.volume == 0' -Quiet)) {
    'WARNING: -AudioMuted run logged no "QUIET AudioListener.volume == 0" line' }
Select-String -Path $file -Pattern 'results \d+ checks', ' FAIL', 'error CS\d+', 'Exception', 'executeMethod', 'QUIET ' |
    Select-Object -Last 60 | ForEach-Object { $_.Line }
exit $p.ExitCode
