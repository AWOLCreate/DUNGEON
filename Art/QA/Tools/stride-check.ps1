# QA: compares the distance per cycle the game uses for each locomotion clip with the distance
# at which the clip's planted foot would stand still, at three stance thresholds.
# Reads Art\QA\Evidence\Anim\Tracks\<clip>.csv written by QAAnimation.Sheets.
$tracks = Join-Path (Split-Path $PSScriptRoot -Parent) 'Evidence\Anim\Tracks'
$clips = [ordered]@{
  Walk=@(1.09,'z',1); Jog=@(2.10,'z',1); Run=@(2.86,'z',1); Back=@(1.63,'z',-1)
  StrafeLeft=@(1.48,'x',-1); StrafeRight=@(1.48,'x',1)
  LowForward=@(.85,'z',1); LowBack=@(.85,'z',-1); LowLeft=@(.85,'x',-1); LowRight=@(.85,'x',1)
}
foreach ($clip in $clips.Keys) {
  $used = $clips[$clip][0]; $ax = $clips[$clip][1]; $dir = $clips[$clip][2]
  $rows = Import-Csv (Join-Path $tracks "$clip.csv")
  foreach ($foot in 'L','R') {
    $p = @{}; $frames = 0; $minY = 1e9
    foreach ($r in $rows) {
      if ($r.foot -ne $foot) { continue }
      $f = [int]$r.frame; if ($f -gt $frames) { $frames = $f }
      $y = [double]$r.y; if ($y -lt $minY) { $minY = $y }
      $p["$f|$($r.probe)"] = @([double]$r.x, $y, [double]$r.z)
    }
    $clear = 0.0; $lo = 1e9; $hi = -1e9
    for ($f = 0; $f -le $frames; $f++) {
      $low = 1e9; foreach ($k in 0,1,2) { if ($p["$f|$k"][1] -lt $low) { $low = $p["$f|$k"][1] } }
      if ($low - $minY -gt $clear) { $clear = $low - $minY }
      $v = if ($ax -eq 'z') { $p["$f|0"][2] } else { $p["$f|0"][0] }
      if ($v -lt $lo) { $lo = $v }; if ($v -gt $hi) { $hi = $v }
    }
    $line = '{0,-12} {1} used {2:F2} m  clearance {3,4:F1} cm  heel range on travel axis {4:F2} m |' -f $clip,$foot,$used,($clear*100),($hi-$lo)
    foreach ($th in 0.003,0.01,0.02) {
      $sum = 0.0; $n = 0
      for ($f = 0; $f -lt $frames; $f++) {
        $k = 0; foreach ($j in 1,2) { if ($p["$f|$j"][1] -lt $p["$f|$k"][1]) { $k = $j } }
        $a = $p["$f|$k"]; $b = $p["$($f+1)|$k"]
        if ($a[1] -gt $minY + $th -or $b[1] -gt $minY + $th) { continue }
        $d = if ($ax -eq 'z') { $b[2] - $a[2] } else { $b[0] - $a[0] }
        $sum += -$d * $dir; $n++
      }
      $implied = if ($n) { $sum / $n * $frames } else { 0 }
      $line += ' {0,2}mm: stance {1,3:F0}% implied {2,5:F2} m |' -f ($th*1000),($n/$frames*100),$implied
    }
    $line
  }
}
