param([string]$Preview)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /platform:x64 /optimize+ /out:tests\ReelCheck.exe tests\ReelCheck.cs
if($LASTEXITCODE){throw 'compile reel test'}
$files=@('Mod\SolemnCreations.dll')
if($Preview){$files+=$Preview}
& ./tests/ReelCheck.exe @files
if($LASTEXITCODE){throw 'reel motion test failed'}
