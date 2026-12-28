param(
  [string]$Baseline = (Join-Path $PSScriptRoot '../../Mod/SolemnCreations.dll'),
  [string]$Candidate = (Join-Path $PSScriptRoot '../../Mod/SolemnCreations.dll'),
  [ValidateSet(1,3,5,7,9,11,13,15)][int]$Rounds = 3,
  [switch]$BaselineOnly
)
$ErrorActionPreference='Stop'
$exe=Join-Path $PSScriptRoot 'Compare.exe'
$src=Join-Path $PSScriptRoot 'Compare.cs'
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /utf8output /platform:x64 /optimize+ "/out:$exe" $src
if($LASTEXITCODE){throw 'Could not compile decoder test'}
$inputs=@((Resolve-Path -LiteralPath $Baseline).Path)
$log='baseline.txt'
if(!$BaselineOnly){
 $inputs+=(Resolve-Path -LiteralPath $Candidate).Path
 $log=if($inputs[0] -eq $inputs[1]){'selfcheck.txt'}else{'comparison.txt'}
}
& $exe $Rounds @inputs | Tee-Object -FilePath (Join-Path $PSScriptRoot $log)
if($LASTEXITCODE){throw 'Decoder benchmark or comparison failed'}
