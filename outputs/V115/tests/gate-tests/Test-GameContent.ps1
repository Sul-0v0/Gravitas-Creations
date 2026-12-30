#Requires -Version 7.0
# Optional read-only check against the installed ONI assets and the finished mod.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][string]$GameData,
 [Parameter(Mandatory)][string]$Cecil,
 [string]$Mod=(Join-Path $PSScriptRoot '../../Mod')
)
$ErrorActionPreference='Stop'
Add-Type -Path (Resolve-Path -LiteralPath $Cecil).Path
$game=[Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path -LiteralPath "$GameData/Managed/Assembly-CSharp.dll").Path)
$plugin=[Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path -LiteralPath "$Mod/SolemnCreations.dll").Path)
function Read-MethodIL($module,[string]$type,[string]$name){
 $methods=@($module.GetType($type).Methods | Where-Object Name -ceq $name)
 if($methods.Count -ne 1){throw "Expected a single $type.$name"}
 $methods[0].Body.Instructions
}
function Assert-MethodUses($module,[string]$type,[string]$name,[string[]]$members){
 $code=(Read-MethodIL $module $type $name) -join [Environment]::NewLine
 foreach($member in $members){
  if(!$code.Contains($member)){throw "Missing $member in $type.$name"}
 }
}
try {
 $meta=Get-Content -Raw -LiteralPath "$Mod/mod_info.yaml"
 if($meta -match 'requiredDlcIds|forbiddenDlcIds|supportedContent' -or $plugin.GetType('Solemn.SolemnPrinterConfig').Methods.Name -match 'DlcIds'){
  throw 'Unexpected content restriction on the mod or building'
 }
 $dlc=@($plugin.GetMemberReferences() | Where-Object {$_.DeclaringType.FullName -eq 'DlcManager'} | ForEach-Object Name)
 if($dlc.Count -ne 1 -or $dlc[0] -cne 'IsExpansion1Active'){throw "Check DLC usage: $dlc"}
 Assert-MethodUses $plugin 'Solemn.Registry/TechLink' Postfix @('BasicRocketry','DurableLifeSupport')
 Assert-MethodUses $plugin 'Solemn.Registry' get_OperatorPerk @('::CanStudyArtifact','::CanArtOkay')
 Assert-MethodUses $plugin 'Solemn.Recipes' Register @('::GetRequiredDlcIds','::GetForbiddenDlcIds','::MakeRecipeID')
 Assert-MethodUses $plugin 'Solemn.Recipes' Allowed @('Game::IsCorrectDlcActiveForCurrentSave')
 Assert-MethodUses $plugin 'Solemn.Printer' Eligible @('::UsesAnalysis','::GetAnalyzedArtifactIDs','::Discovered')
 Assert-MethodUses $plugin 'Solemn.SandboxCollection' Postfix @('::GetUISprite','::IsCorrectDlcActiveForCurrentSave','::HideFromSpawnTool','::DeprecatedContent','::filters','::options')
 Assert-MethodUses $plugin 'Solemn.MugExclusions' Postfix @('::CharmedArtifact','::UsesAnalysis','Solemn.PrintQueue')
 Assert-MethodUses $plugin 'Solemn.MugDescription' Prefix @('::Available')
 Assert-MethodUses $plugin 'Solemn.MugDescription' Available @('::GetAmountWithoutTag','::get_ForbiddenTags','::inStorage','::buildStorage','::GetAmountAvailable')
 Assert-MethodUses $plugin 'Solemn.MugAvailability' Postfix @('::Available','::visibleMugs')
 Assert-MethodUses $plugin 'Solemn.PrintQueue' ProtectedMug @('::CharmedArtifact','::HasTag','::charmFlag')
 Assert-MethodUses $plugin 'Solemn.PrintQueue' HasIngredients @('::SafeBatch')
 Assert-MethodUses $plugin 'Solemn.PrintQueue' CompleteWorkingOrder @('::SafeBatch')
 Assert-MethodUses $plugin 'Solemn.Printer' get_Full @('::SafeBatch')
 Assert-MethodUses $game 'ComplexFabricator' UpdateFetches @('::get_ForbiddenTags','FetchList2::Add')
 Assert-MethodUses $game 'ComplexFabricatorSideScreen' HasAllRecipeRequirements @('::get_ForbiddenTags','::GetAmountWithoutTag')
 Assert-MethodUses $game 'ArtifactAnalysisStationWorkable' ConsumeCharm @('::YieldPayload','::RemoveCharm','::RecordArtifactAnalyzed')
 Assert-MethodUses $game 'SpaceArtifact' RemoveCharm @('::CharmedArtifact','::RemoveTag')
 'PASS mug exclusions, tooltip, staging, final consumption and native analysis'
 Assert-MethodUses $game 'SandboxToolParameterMenu' OnSpawn @('::ConfigureEntitySelector','::SpawnSelector')
 Assert-MethodUses $game 'Database.Skills' .ctor @('Arting2','::CanArtOkay','::FeatureClusterSpaceEnabled','::CanStudyArtifact')
 Assert-MethodUses $game 'ComplexFabricator' GetRecipes @('Game::IsCorrectDlcActiveForCurrentSave')
 Assert-MethodUses $game 'WorldInventory' OnAddedFetchable @('::PrefabID','DiscoveredResources::Discover')
 Assert-MethodUses $game 'CommandModuleConfig' ConfigureBuildingTemplate @('AddOrGet<ArtifactFinder>')
 Assert-MethodUses $game 'ArtifactFinder' OnLand @('::SearchForArtifact')
 Assert-MethodUses $game 'SpaceArtifact' OnSpawn @('::IsExpansion1Active','::SetAnalyzedDecor')
 $data=[Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath "$GameData/resources.assets").Path))
 foreach($tree in 'TechTree_Generated','TechTree_Expansion1_Generated'){
  $start=$data.IndexOf($tree,[StringComparison]::Ordinal)
  $end=$data.IndexOf('</graphml>',$start,[StringComparison]::Ordinal)
  $xml=$data.Substring($start,$end-$start)
  $expansion=$tree -like '*Expansion1*'
  if($xml.Contains('>BasicRocketry<') -eq $expansion -or $xml.Contains('>DurableLifeSupport<') -ne $expansion){throw "Check techs in $tree"}
 }
 'PASS two tech trees, operator perks, rocket retrieval, discovery, decor, recipe filtering and DLL references'
 # Extract the ID and restrictions of each prefab from ONI, independently of the simulated test data.
 $items=@{}
 foreach($kind in 'Artifact','Keepsake'){
  $id=$null
  foreach($ins in Read-MethodIL $game ($kind+'Config') 'CreatePrefabs'){
   if($null -eq $id -and $ins.OpCode.Name -eq 'ldstr'){
    $id=($kind+'_'+$ins.Operand).ToLowerInvariant()
    $pack='base'
   }
   if($ins.OpCode.Name -eq 'ldsfld' -and $ins.Operand.DeclaringType.FullName -eq 'DlcManager'){$pack=$ins.Operand.Name}
   if($ins.OpCode.Name -eq 'call' -and $ins.Operand.Name -ceq ('Create'+$kind)){
    if(!$id){throw 'Unknown prefab format'}
    $items.Add($id,$pack)
    $id=$null
   }
  }
 }
 $values=@(Read-MethodIL $plugin 'Solemn.Catalog' '.cctor' | Where-Object {$_.OpCode.Name -eq 'ldstr'} | ForEach-Object Operand)
 $ids=@(for($i=0;$i -lt $values.Count;$i+=6){$values[$i]})
 if($ids.Count -ne 42 -or (Compare-Object $ids @($items.Keys) -CaseSensitive)){throw 'ONI and mod catalogs differ'}
 if($items['artifact_officemug'] -ne 'base'){throw 'Office Mug is unavailable'}
 $outputs=$ids | Where-Object {$_ -ne 'artifact_officemug'}
 foreach($kind in 'artifact','keepsake'){
  $rows=@($outputs | Where-Object {$_ -like "$kind*"})
  $available=@($rows | Where-Object {$items[$_] -eq 'base'})
  if($available.Count -ne $(if($kind -eq 'artifact'){27}else{6})){throw "Check base $kind count"}
  "PASS $kind outputs in catalog: base $($available.Count), full $($rows.Count)"
 }
 $outputs | Where-Object {$items[$_] -ne 'base'} | ForEach-Object {"$($items[$_])  $_"}
}finally{
 $plugin.Dispose()
 $game.Dispose()
}
