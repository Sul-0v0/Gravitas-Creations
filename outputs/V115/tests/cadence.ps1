$ErrorActionPreference='Stop'
$source=Split-Path -Parent $PSScriptRoot
$run=[IO.File]::ReadAllText("$PSScriptRoot\Landing.cs").Replace(' class Landing {',' partial class Landing {').Replace('static void Main(){','static void Baseline(){')
$code=Join-Path "$source\..\..\work\release115" 'Fixture.cs'
[IO.File]::WriteAllText($code,$run)
$exe=Join-Path (Split-Path $code) 'Cadence.exe'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/out:$exe" "$PSScriptRoot\Printed.cs" $code "$PSScriptRoot\Cadence.cs" "$source\ProductReveal.cs" "$source\FloorDistances.cs" "$source\Catalog.cs"
if($LASTEXITCODE){throw 'Compile landing stress'}
& $exe | Tee-Object -FilePath "$PSScriptRoot\cadence.log"
if($LASTEXITCODE){throw 'Landing stress'}