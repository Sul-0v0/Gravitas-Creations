param([string]$Baseline=(Join-Path $PSScriptRoot 'tests/reference'))
$ErrorActionPreference='Stop'
$archive=(Resolve-Path -LiteralPath $Baseline).Path
$mod=(Resolve-Path -LiteralPath "$PSScriptRoot/Mod/SolemnCreations.dll").Path
$exe=Join-Path $PSScriptRoot 'tests\Verify.exe'
$source=Join-Path $PSScriptRoot 'Verify.txt'
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /utf8output /optimize+ "/out:$exe" $source
if($LASTEXITCODE){throw 'Could not compile animation verifier'}
& $exe $mod $archive
if($LASTEXITCODE){throw 'Animation mismatch'}
