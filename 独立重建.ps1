#requires -Version 7.0
# 在新目录重建作者自己的模组。只使用本机游戏引用，不启动或安装。
[CmdletBinding()]
param(
 [string]$GameData='E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data',
 [string]$OutputDirectory='',
 [string]$ResvgModule='',
 [string]$MoonoPlayer='',
 [string]$ReleaseDirectory=(Join-Path $PSScriptRoot 'release'),
 [switch]$Full
)
$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$source="$base\outputs\V115"
if(!$OutputDirectory){$OutputDirectory=Join-Path (Split-Path $base -Parent) ('V118_重建_'+(Get-Date -Format yyyyMMdd-HHmmss))}
$work=[IO.Path]::GetFullPath($OutputDirectory,$PWD.ProviderPath)
if(Test-Path -LiteralPath $work){throw '为防止覆盖，请给出一个全新的输出目录。'}
if($work.StartsWith($base+'\',[StringComparison]::OrdinalIgnoreCase)){throw '输出目录应位于归档目录之外。'}
if(!(Get-Command node -ErrorAction Ignore)){throw '需要 Node.js'}
$GameData=(Resolve-Path -LiteralPath $GameData).Path
if(!(Test-Path -LiteralPath "$GameData\Managed\Assembly-CSharp.dll")){throw '请提供本机 OxygenNotIncluded_Data 目录'}
if($ResvgModule){
 $ResvgModule=(Resolve-Path -LiteralPath $ResvgModule).Path
 $expect=(Get-Content -Raw -LiteralPath "$base\材料盘复验.json"|ConvertFrom-Json).externalSha256
 if((Get-FileHash -LiteralPath $ResvgModule).Hash -ne $expect){throw '请使用经验证的 resvg-js 2.6.2 Windows x64 模块或省略该参数，沿用已烘焙文件。'}
}
function Copy-InputFile([string]$relative,[string]$destination="$work\$relative"){
 $f=$destination
 $null=[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($f))
 [IO.File]::Copy("$base\$relative",$f,$false)
}
function Compare-RebuiltFile([string]$rel){
 if((Get-FileHash -LiteralPath "$source\$rel").Hash -ne (Get-FileHash -LiteralPath "$w\$rel").Hash){throw "重建内容不一致 $rel"}
}
function Edit-BuildSetting([string]$name,[string]$from,[string]$to){
 $f=Join-Path $w $name
 $txt=[IO.File]::ReadAllText($f)
 if(!$txt.Contains($from)){throw "脚本入口不匹配 $name"}
 [IO.File]::WriteAllText($f,$txt.Replace($from,$to))
}
if($Full){
 $releaseRoot=(Resolve-Path -LiteralPath $ReleaseDirectory).Path
 $manifest=Get-Content -Raw -LiteralPath "$source/tests/v115-integrity.json"|ConvertFrom-Json
 $player="$releaseRoot/SolemnCreations-V115.zip"
 $studio="$releaseRoot/V115-Studio.zip"
 if((Get-FileHash -LiteralPath $player).Hash -ne $manifest.zip){throw '请下载原版 V115 玩家包'}
 if((Get-FileHash -LiteralPath $studio).Hash -ne '717864CE7B8EBFACE2851AAAAC9F0CB7BDF97DC4740F3C641E8391D85249ADD5'){throw '请核对 V115-Studio.zip'}
 $refDir=Join-Path $work 'baseline'
 [IO.Compression.ZipFile]::ExtractToDirectory($studio,$refDir)
 [IO.Compression.ZipFile]::ExtractToDirectory($player,"$refDir/player")
 $releaseDll="$refDir/player/SolemnCreations/SolemnCreations.dll"
 if((Get-FileHash -LiteralPath $releaseDll).Hash -ne $manifest.dll){throw 'V115 DLL 不匹配'}
}
$w=Join-Path $work 'outputs\V118'
$null=[IO.Directory]::CreateDirectory("$work\work\release115")
foreach($f in Get-ChildItem -LiteralPath $source -Recurse -File){
 $rel=[IO.Path]::GetRelativePath($source,$f.FullName)
 if($rel -match '^(Mod\\SolemnCreations\.dll$|printer\.packed$|tests\\(?:Driver|Lifecycle|LockDriver|Panel)\.cs$)'){continue}
 if($rel -match '^tests\\' -and $f.Extension -notin '.cs','.txt','.stub','.ps1','.cjs','.json','.score','.csv','.cue','.bin'){continue}
 if($rel -notmatch '^(tests|Mod|audio)\\' -and $f.Extension -notin '.cs','.ps1','.cjs','.frames','.bin','.txt'){continue}
 if($rel -eq 'reel.bin' -and $ResvgModule){continue}
 Copy-InputFile "outputs\V115\$rel" "$w\$rel"
}
if($ResvgModule){
 $deps=Get-Content -LiteralPath "$base\材料盘复验.json" -Raw|ConvertFrom-Json
 foreach($f in $deps.dependencies){
  if($f -eq $deps.externalPath -or $f -eq 'outputs/V115/tests/machine.cjs'){continue}
  Copy-InputFile $f
 }
 $null=[IO.Directory]::CreateDirectory("$work\work\package")
 [IO.File]::Copy($ResvgModule,"$work\$($deps.externalPath)",$false)
}else{
 Compare-RebuiltFile 'reel.bin'
 (Get-Item -LiteralPath "$w\reel.bin").LastWriteTimeUtc=(Get-Item -LiteralPath "$w\reel.cjs").LastWriteTimeUtc.AddSeconds(2)
}
# 路径经变量传入，仅改变重建副本中的工具设置。
$localManagedPath=Join-Path $GameData 'Managed'
Edit-BuildSetting 'build.ps1' '$d="E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed"' '$d=$localManagedPath'
Edit-BuildSetting 'tests\mixer\render.ps1' '[string]$GameData = "E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data"' '[string]$GameData = $localGameDataPath'
$localGameDataPath=$GameData
$rootDir=$base
Push-Location -LiteralPath $w
try {
 & "$w\build.ps1"
 if((Get-FileHash -LiteralPath "$w\printer.packed").Hash -ne (Get-Content "$source/tests/v115-integrity.json" -Raw|ConvertFrom-Json).files.'printer.packed'){throw 'printer.packed 不匹配'}
 Compare-RebuiltFile 'reel.bin'
 Compare-RebuiltFile 'pose.bin'
 & "$w\test-orders.ps1"
 & "$w\tests\cadence.ps1"
 & "$w\test-reel.ps1"
 & "$w\audit.ps1" -Baseline $source
 # 条件测试取自本次重建的源码。只打印摘要，逐项记录位于本次重建的 tests 目录。
 $gate = & "$w\tests\gate-tests\Test-DlcGate.ps1" -Source "$w\Registry.cs" -SaveReport
 ($gate -join [Environment]::NewLine) -split '\r?\n' | Select-Object -First 4
 if($Full){
  & "$w\tests\compat\check.ps1" -GameData $GameData -Baseline $w -ReferenceDll $releaseDll
  & "$w\verify.ps1" -Baseline "$refDir/outputs/V115/tests/reference"
  & "$w\tests\perf\run.ps1" -Baseline $releaseDll -Candidate "$w\Mod\SolemnCreations.dll" -Rounds 3
  & "$w\sound-test.ps1"
  foreach($speed in 1..3){
   $ref=Join-Path $refDir ("宣传片素材/03_声音/{0}x/00_Mix.wav" -f $speed)
   $mix=Join-Path $w ("tests/mixer/mix{0}-normal.wav" -f $speed)
   if((Get-FileHash -LiteralPath $mix).Hash -ne (Get-FileHash -LiteralPath $ref).Hash){throw "Mix mismatch $speed"}
  }
  "All three stereo mixes are byte-identical to the V115 masters."
 }
 if($MoonoPlayer){
  & "$w\moono.ps1" -PlayerRoot $MoonoPlayer -Managed $localManagedPath
  if(Test-Path -LiteralPath "$MoonoPlayer/Mono.Cecil.dll"){
   & "$w\tests\gate-tests\Test-GameContent.ps1" -GameData $GameData -Cecil "$MoonoPlayer/Mono.Cecil.dll" -Mod "$w/Mod"
  }
 }
 & "$w\package.ps1"
 "完成。新编译的包位于 $w\SolemnCreations-v1.2.1.zip。"
}finally{Pop-Location}
