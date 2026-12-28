param([int]$Rounds=5)
$ErrorActionPreference='Stop'
if($Rounds -lt 1 -or $Rounds%2 -eq 0){throw 'Use an odd number of rounds'}
# Exercise the same DLL resources with modern .NET DeflateStream. Visiting
# ready first also tests the shared scratch cache with a different first image.
$code=[IO.File]::ReadAllText("$PSScriptRoot/Compare.cs")
$code=$code.Replace('static class Compare {','public static class ModernCompare {').Replace('static int Main(string[] args)','public static int CompareClips(string[] args)')
$code=$code.Replace('Offline .NET Framework x64','Offline .NET '+[Environment]::Version.ToString()+' x64')
$code=$code.Replace('"printer","load","ready","idle"','"ready","idle","load","printer"')
if(!('ModernCompare' -as [type])){Add-Type -TypeDefinition $code -CompilerOptions '/optimize+'}
$base=(Resolve-Path "$PSScriptRoot/../../Mod/SolemnCreations.dll").Path
$new=(Resolve-Path "$PSScriptRoot/../../Mod/SolemnCreations.dll").Path
$stdout=[Console]::Out
$lines=[IO.StringWriter]::new()
try{
 [Console]::SetOut($lines)
 $status=[ModernCompare]::CompareClips([string[]]@($Rounds,$base,$new))
}finally{[Console]::SetOut($stdout)}
$lines.ToString() | Tee-Object -FilePath "$PSScriptRoot/comparison-modern.txt"
if($status){throw 'Modern .NET decoder mismatch'}