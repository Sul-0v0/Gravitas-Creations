param(
    [int[]]$Speeds = @(1,2,3),
    [string[]]$Modes = @("normal","sfx0","master0","busy"),
    [string]$Root = (Join-Path $PSScriptRoot "../.."),
    [string]$GameData = "E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data",
    [switch]$Probe,
    [switch]$Isolated,
    [switch]$Stems,
    [string[]]$Track = @(),
    [string]$OutputDirectory = $PSScriptRoot
)
$ErrorActionPreference="Stop"
$managed=Join-Path $GameData "Managed"
$plugin=Join-Path $GameData "Plugins/x86_64"
$stream=Join-Path $GameData "StreamingAssets"
$wrapper=Join-Path $managed "FMODUnity.dll"
$oldPath=$env:Path
$oldCwd=[Environment]::CurrentDirectory
if($Probe -and ($Track.Count -or $Stems)){throw "Track selection requires a score"}
$Root=(Resolve-Path -LiteralPath $Root).Path
$OutputDirectory=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$null=[IO.Directory]::CreateDirectory($OutputDirectory)
try {
   $env:Path="$plugin;$managed;$env:Path"
   [Environment]::CurrentDirectory=$OutputDirectory
   $null=[Reflection.Assembly]::LoadFrom($wrapper)
   $null=[System.Runtime.InteropServices.NativeLibrary]::Load((Join-Path $plugin "fmodstudio.dll"))
   if (-not ("Mixer104" -as [Type])) {
      Add-Type -ReferencedAssemblies $wrapper,netstandard,System.Collections,System.Console,System.Runtime.InteropServices,System.IO.FileSystem -Path "$PSScriptRoot/Mixer104.cs"
   }
   if ($Probe) {$Speeds=@(3);$Root=''}
   $rows=foreach ($rate in $Speeds) {
     $parts=@('')
     if($Track.Count){$parts=$Track}
     elseif($Stems){$parts=[Mixer104]::Tracks($Root,$rate)}
     foreach ($mode in $Modes) {
        foreach($part in $parts){
          [Mixer104]::Render($stream,$Root,$rate,$mode,$Isolated.IsPresent,$part)
        }
     }
   }
   $name=if ($Probe) {'probe'} else {'mix'}
   if ($Isolated) {$name+='-isolated'}
   if($Stems -or $Track.Count){$name+='-stems'}
   $rows | Set-Content -Encoding utf8 "$OutputDirectory/$name-report.tsv"
   $rows
}finally{
   $env:Path=$oldPath
   [Environment]::CurrentDirectory=$oldCwd
}


