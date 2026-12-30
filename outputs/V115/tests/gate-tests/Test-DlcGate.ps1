#Requires -Version 7.0
[CmdletBinding()]
param(
 [string]$Source=(Join-Path $PSScriptRoot '../../Registry.cs'),
 [switch]$SaveReport
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Resolve-Path -LiteralPath $Source).Path
$registry=[IO.File]::ReadAllText("$root/Registry.cs")
$printer=[IO.File]::ReadAllText("$root/Printer.cs")
$recipes=[IO.File]::ReadAllText("$root/Recipes.cs")
$catalog=[IO.File]::ReadAllText("$root/Catalog.cs")
$text=[IO.File]::ReadAllText("$root/ModText.cs")
$sandbox=[IO.File]::ReadAllText("$root/SandboxCollection.cs")
$info=[IO.File]::ReadAllText("$root/Mod/mod_info.yaml")
if($info -match 'requiredDlcIds|forbiddenDlcIds|supportedContent' -or $registry -match 'Get(Required|Forbidden)DlcIds|IsContentOwned|RELEASED_VERSIONS'){
 throw 'The mod or building still requires DLC.'
}
if($registry -notmatch 'def.RequiredSkillPerkID=Registry.OperatorPerk;' -or $printer -notmatch 'requiredSkillPerk=Registry.OperatorPerk;' -or
   $recipes -notmatch 'choreType=Registry.UsesAnalysis\?chores.AnalyzeArtifact:chores.Art;'){
 throw 'Building, operator and work priority must agree.'
}
function Get-Section([string]$text,[string]$first,[string]$last){
 $start=$text.IndexOf($first,[StringComparison]::Ordinal)
 $end=$text.IndexOf($last,[StringComparison]::Ordinal)
 if($start -lt 0 -or $end -le $start){throw "Cannot extract $first through $last"}
 $text.Substring($start,$end-$start)
}
# Compile the production methods with only the game data providers replaced.
$fixture=[IO.File]::ReadAllText("$PSScriptRoot/ContentFixture.cs")
$classes=@(
 (Get-Section $registry 'static class Registry' 'public class SolemnPrinterConfig')
 (Get-Section $recipes 'static class Recipes' '// Keep the native')
 (Get-Section $printer 'internal static bool Eligible' 'protected override void OnPrefabInit')
)
$fixture=$fixture.Replace('// REGISTRY',$classes[0]).Replace('// RECIPES',$classes[1]).Replace('// ELIGIBLE',$classes[2])
$start=$catalog.IndexOf('static class Catalog')
$fixture=$fixture.Replace('// CATALOG',$catalog.Substring($start,$catalog.LastIndexOf('}')-$start))
$start=$text.IndexOf('static class ModText')
$fixture=$fixture.Replace('// MODTEXT',$text.Substring($start,$text.LastIndexOf('}')-$start))
$start=$sandbox.IndexOf('static class SandboxCollection')
$fixture=$fixture.Replace('// SANDBOX',$sandbox.Substring($start,$sandbox.LastIndexOf('}')-$start))
$fixture=$fixture.Replace('// EXCLUSIONS',(Get-Section $recipes 'static class MugExclusions' '// The detail tooltip'))
$fixture=$fixture.Replace('// MUG_GUARD',(Get-Section $recipes 'static bool ProtectedMug' '// Native queue owns'))
$fixture=$fixture.Replace('// FINISH_ORDER',(Get-Section $recipes 'public override void CompleteWorkingOrder' 'internal void Commit'))
$result=@(
 'V118 | Offline content and discovery regression'
 foreach($mode in 'false','true'){
  $code=$fixture.Replace('TEST_NAMESPACE','Test_'+[Guid]::NewGuid().ToString('N')).Replace('EXPANSION_ENABLED',$mode)
  $harness=Add-Type -TypeDefinition $code -PassThru | Where-Object Name -ceq 'ContentFixture'
  $harness::Run('zh_klei',$null,$true)
  $harness::Run('en',$null,$false)
  $harness::Run('zh_klei',$false,$false)
  $harness::Run('en',$true,$true)
  $harness::Run('ru_klei',$null,$false)
 }
)
if($SaveReport){$result | Set-Content -LiteralPath "$PSScriptRoot/V118.results.txt" -Encoding utf8}
$result
