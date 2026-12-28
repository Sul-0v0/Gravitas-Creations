param(
 [string]$GameData='E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data',
 [string]$Baseline=(Join-Path $PSScriptRoot '../..'),
 [string]$Source=(Join-Path $PSScriptRoot '../../Append.cs'),
 [string]$ReferenceDll=(Join-Path $Baseline 'Mod/SolemnCreations.dll')
)
$ErrorActionPreference='Stop'
$csc="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
$managed="$GameData/Managed"
$refs='mscorlib','System','System.Core','UnityEngine.CoreModule','Assembly-CSharp-firstpass','0Harmony','netstandard' | ForEach-Object {"/reference:$managed/$_.dll"}
Set-Content -LiteralPath "$PSScriptRoot\entry.stub" -Value 'namespace Solemn { public static class Entry {public static byte[] Data;} }' -Encoding utf8
& $csc /nologo /noconfig /nostdlib /target:library "/out:$PSScriptRoot\api.dll" @refs "$PSScriptRoot\entry.stub" $Source
if($LASTEXITCODE){throw 'Compile against game failed'}
& $csc /nologo /optimize+ "/out:$PSScriptRoot\Check.exe" "$PSScriptRoot\fixture.cs" $Source
if($LASTEXITCODE){throw 'Compile isolated fixture failed'}
& "$PSScriptRoot\Check.exe" $GameData $Baseline $ReferenceDll
if($LASTEXITCODE){throw 'Compatibility checks failed'}
