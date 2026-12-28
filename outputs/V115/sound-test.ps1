param(
 [string]$Root=$PSScriptRoot,
 [string]$OutputDirectory=(Join-Path $PSScriptRoot 'tests/mixer'),
 [switch]$SkipStems
)
$ErrorActionPreference='Stop'
$Root=(Resolve-Path -LiteralPath $Root).Path
$out=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$render=Join-Path $PSScriptRoot 'tests/mixer/render.ps1'
$params=@{Root=$Root;OutputDirectory=$out}
& $render @params -Speeds 3 -Modes lifecycle
& $render @params
& $render @params -Modes normal,busy -Isolated
if(!$SkipStems){& $render @params -Speeds 3 -Modes normal -Stems}

$rows=foreach($speed in 1,2,3){
 $score=@(Get-Content -LiteralPath "$Root/tests/mix$speed.score" | Where-Object { $_.Trim() -match '\S\s+\S' })
 $clips=@($score | ForEach-Object { ($_.Trim() -split '\s+')[1] } | Sort-Object -CaseSensitive -Unique)
 $tracks=@([Mixer104]::Tracks($Root,$speed))
 if(!$SkipStems -and $speed -eq 3){
  $size=(Get-Item -LiteralPath "$out/mix3-normal.wav").Length
  foreach($track in $tracks){
   $stem=Get-Item -LiteralPath "$out/mix3-normal-stem-$track.wav"
   if($stem.Length -ne $size){throw "Stem $track and full mix have different lengths"}
  }
 }
 foreach($mode in 'normal','busy'){
  $base="$out/mix$speed-$mode"
  $metered=@(Get-Content -LiteralPath "$base.log" | ForEach-Object {
   if($_ -match '\bPCM\s+(\S+)\s+voicePeak='){$Matches[1]}
  })
  $missing=@($clips | Where-Object {$_ -cnotin $metered})
  if($missing.Count){throw "No channel DSP reading in mix$speed-$mode for $missing"}
  $cues=@(Import-Csv -Delimiter ([char]9) -LiteralPath "$base-isolated.tsv")
  if($cues.Count -ne $score.Count){throw "Wrong number of cues in mix$speed-$mode"}
  for($i=0;$i -lt $cues.Count;$i++){
    $f=$score[$i].Trim() -split '\s+'
    $c=$cues[$i]
    if($c.clip -cne $f[1] -or $c.track -cne $f[5] -or [math]::Abs([double]$c.pan-[double]$f[4]) -gt 0.00001){
      throw "Incorrect clip, track or pan at cue $i in mix$speed-$mode"
    }
  }
  $bad=@($cues|Where-Object {
    ([double]$_.onset_ms -lt 0) -or ([double]$_.rms80_dBFS -lt -60) -or ([double]$_.peak -ge .995) -or
    ([math]::Abs([double]$_.pan) -ge .12 -and ([double]$_.right_minus_left_dB*[double]$_.pan) -le 0)
  })
  if($bad.Count){throw "Missing, clipped, extremely quiet or reversed cue in mix$speed-$mode ($($bad.clip))"}
  $presses=@($cues | Where-Object { $_.clip -cmatch '^tap[0-4]$' })
  if($presses.Count -ne 17){throw 'Expected 17 light fingertip contacts'}
  foreach($press in $presses){
   if([double]$press.rms80_dBFS -gt -34 -or [double]$press.rms80_dBFS -lt -40){
    throw "Check light hit level in mix$speed-$mode at $($press.time_s) s"
   }
  }
  $pop=@($cues|Where-Object track -ceq 'Reveal')
  if($pop.Count -ne 1 -or $pop[0].clip -cne 'pop' -or [double]$pop[0].rms80_dBFS -lt -35 -or [double]$pop[0].rms80_dBFS -gt -28){
    throw "Check spring sound mix$speed-$mode"
  }
  $flight=@($cues|Where-Object track -ceq 'Launch')
  if($flight.Count -ne 7){throw 'Unexpected rocket cue count'}
  foreach($hit in $flight){
   if([double]$hit.rms80_dBFS -lt -26 -or [double]$hit.rms80_dBFS -gt -17 -or [double]$hit.peak -gt .55){
    throw "Review rocket detail $($hit.clip) in mix$speed-$mode"
   }
  }
  # Allow intentional soft or delayed layers, but flag them for listening.
  $soft=@($cues|Where-Object {[double]$_.rms80_dBFS -lt -42 -or [double]$_.onset_ms -gt 60})
  if($soft.Count){Write-Warning "Review quiet or delayed layers in mix$speed-$mode ($($soft.clip | Sort-Object -Unique))"}
  [pscustomobject]@{speed=$speed;mode=$mode;cues=$cues.Count;clips=$clips.Count;tracks=$tracks.Count;review=$soft.Count}
 }
}
$rows | Export-Csv -LiteralPath "$out/verification.tsv" -Delimiter ([char]9) -NoTypeInformation -Encoding utf8
$rows | Format-Table -AutoSize
Copy-Item -LiteralPath "$out/mix3-normal.wav" -Destination "$Root/Printer-V118-3x.wav" -Force
'FMOD checks passed for all scores, channel meters, stereo orientation, isolated events, mute and pause.'
