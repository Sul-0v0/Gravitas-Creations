$pose='pose.bin'
$ErrorActionPreference='Stop'
node "$PSScriptRoot/grip.cjs"
if($LASTEXITCODE){throw 'Unexpected hand pose in operator animation'}
$dll='Mod/SolemnCreations.dll'
Set-Location -LiteralPath $PSScriptRoot
$d="E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed"
$refs=@("mscorlib","System","System.Core","Unity.TextMeshPro","Newtonsoft.Json","UnityEngine.TextRenderingModule","netstandard","UnityEngine","UnityEngine.CoreModule","UnityEngine.UI","UnityEngine.ImageConversionModule","0Harmony","FMODUnity","Assembly-CSharp","Assembly-CSharp-firstpass")|ForEach-Object {"/reference:$d/$_.dll"}
$ErrorActionPreference='Stop'
$resources=@(Get-ChildItem *.frames|Where-Object BaseName -notin @("away2","away3","power","printer")|ForEach-Object {"/resource:$($_.Name),$($_.Name)"})
if(!(Test-Path 'printer.packed') -or (Get-Item 'printer.packed').LastWriteTimeUtc -lt (Get-Item 'printer.frames').LastWriteTimeUtc -or (Get-Item 'printer.packed').LastWriteTimeUtc -lt (Get-Item 'repack.cjs').LastWriteTimeUtc){
 node ./repack.cjs
 if($LASTEXITCODE){throw 'Cannot encode machine clip'}
}
$resources+='/resource:printer.packed,printer.frames'
if(!(Test-Path 'reel.bin') -or (Get-Item 'reel.bin').LastWriteTimeUtc -lt (Get-Item 'reel.cjs').LastWriteTimeUtc){
 node ./reel.cjs
 if($LASTEXITCODE){throw 'Cannot bake the reel layers'}
}
$resources+='/resource:reel.bin,reel.bin'
$audio=@(Get-ChildItem -LiteralPath audio -Filter '*.wav' -File)
if($audio.Count -ne 58){throw 'Expected 58 audio clips'}
$resources+=@($audio | ForEach-Object {"/resource:audio/$($_.Name),sfx.$($_.Name)"})
$files=Get-ChildItem *.cs |ForEach-Object {$_.FullName}
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:library /noconfig /nostdlib /utf8output /optimize+ /reference:Mod/PLib.dll @refs /resource:halt.bin,halt.bin /resource:screens.bin,screens.bin "/resource:$pose,pose.bin" /resource:fx.bin,fx.bin @resources "/out:$dll" @files
if($LASTEXITCODE){throw 'Build failed'}


