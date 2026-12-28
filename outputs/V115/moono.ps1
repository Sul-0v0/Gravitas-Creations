param(
 [string]$PlayerRoot,
 [string]$Managed='E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed'

)
$ErrorActionPreference='Stop'
if(!$PlayerRoot){$PlayerRoot=(Get-ChildItem "$env:USERPROFILE/AppData/Local/oni-moono/versioned/player" -Directory|Sort-Object Name -Descending|Select-Object -First 1).FullName}
if(!$PlayerRoot){throw 'No local Moono player found'}
$moon=[Reflection.Assembly]::LoadFrom("$PlayerRoot/OniMoono.UnityEngine.dll")
foreach($asm in 'UnityEngine.CoreModule','UnityEngine.ImageConversionModule'){
 $null=[Reflection.Assembly]::LoadFrom("$Managed/$asm.dll")
}
if(!('UnityRefs' -as [type])){
Add-Type -ReferencedAssemblies System.Reflection.Metadata,System.Collections.Immutable,System.Collections -TypeDefinition @"
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Collections.Generic;
public static class UnityRefs{
 public static IEnumerable<int> Tokens(string path){
  using(var stream=File.OpenRead(path))using(var pe=new PEReader(stream)){
   var r=pe.GetMetadataReader();
   foreach(var handle in r.MemberReferences){
    var m=r.GetMemberReference(handle);
    if(m.Parent.Kind!=HandleKind.TypeReference)continue;
    var type=r.GetTypeReference((TypeReferenceHandle)m.Parent);
    if(r.GetString(type.Namespace)=="UnityEngine")yield return MetadataTokens.GetToken(handle);
   }
  }
 }
}
"@
}
function Find-ApiGap([string]$Path){
 $file=(Resolve-Path -LiteralPath $Path).Path
 $module=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($file)).ManifestModule
 $count=0
 foreach($token in [UnityRefs]::Tokens($file)){
  $m=$module.ResolveMember($token)
  $t=$moon.GetType($m.DeclaringType.FullName)
  $count++
  if(!$t -or !($t.GetMember($m.Name,92)|Where-Object {$_.ToString() -ceq $m.ToString()})){
   "$($m.DeclaringType.FullName) $m"
  }
 }
 if($count -lt 45){throw 'Unexpectedly few Unity calls'}
 Write-Host "$Path : $count UnityEngine references inspected"
}
$missing=@(Find-ApiGap "$PSScriptRoot/Mod/SolemnCreations.dll")
if($missing.Count){throw "Missing Moono API: $missing"}
Write-Host "Moono API validation passed: $PlayerRoot"

# The compiler cannot check private members located by Harmony names or
# AccessTools. Validate those against the actual game assemblies before packing.
function Test-PrinterBindings {
 $game=[Reflection.Assembly]::LoadFrom("$Managed/Assembly-CSharp.dll")
 $first=[Reflection.Assembly]::LoadFrom("$Managed/Assembly-CSharp-firstpass.dll")
 $flags=[Reflection.BindingFlags]'DeclaredOnly,Instance,Static,Public,NonPublic'
 $expected=@{
  ComplexFabricator=@(
   'Void UpdateChore()','Void CreateChore()',
   'Tag[] get_ForbiddenTags()','Void CancelWorkingOrder()','Void SetQueueDirty()',
   'Void SetRecipeQueueCount(ComplexRecipe, Int32)',
   'Void SetRecipeQueueCountInternal(ComplexRecipe, Int32)',
   'Void IncrementRecipeQueueCount(ComplexRecipe)',
   'Void DecrementRecipeQueueCount(ComplexRecipe, Boolean)'
  )
  ComplexFabricatorSideScreen=@(
   'Void RefreshIngredientAvailabilityVis()',
   'Boolean AnyRecipeRequirementsDiscovered(ComplexRecipe)',
   'Boolean AllRecipeRequirementsDiscovered(ComplexRecipe)'
  )
  ComplexRecipe=@('System.String GetUIName(Boolean)')
  SelectedRecipeQueueScreen=@('Void RefreshQueueCountDisplay()','Void OnCmpDisable()','System.String GetIngredientDescription(RecipeElement, Boolean ByRef)','Void RefreshIngredientDescriptors()')
  LegacyModMain=@(
   'Void LoadBuildings(System.Collections.Generic.List`1[System.Type])',
   'Void LoadEntities(System.Collections.Generic.List`1[System.Type])'
  )
  KAnimFile=@('Byte[] get_animBytes()')
  CameraController=@('Boolean IsVisiblePosExtended(UnityEngine.Vector3)')
  KBatchedAnimController=@('Boolean ApplySymbolOverrides()')
  Pickupable=@('Void OnSpawn()')
  SandboxToolParameterMenu=@('Void ConfigureEntitySelector()')
 }
 $count=0
 foreach($name in $expected.Keys){
  $type=$game.GetType($name)
  if(!$type){$type=$first.GetType($name,$true)}
  foreach($sig in $expected[$name]){
   $methodName=($sig -split '[ (]')[1]
   $found=@($type.GetMethods($flags) | Where-Object Name -CEQ $methodName)
   if($found.Count -ne 1 -or $found[0].ToString() -cne $sig -or $found[0].IsStatic -ne ($name -eq 'LegacyModMain')){
    throw "Missing, overloaded or changed ONI method: $name $sig"
   }
   $count++
  }
 }
 $fields=@{
  'ComplexFabricatorSideScreen.targetFab'='ComplexFabricator'
  'ComplexFabricatorSideScreen.recipeScreen'='SelectedRecipeQueueScreen'
  'SelectedRecipeQueueScreen.target'='ComplexFabricator'
  'SelectedRecipeQueueScreen.selectedRecipeCategoryID'='System.String'
  'SpaceArtifact.loadCharmed'='System.Boolean'
  'ComplexRecipe.recipeCategoryID'='System.String'
  'KAnimFile.homedirectory'='System.String'
 }
 foreach($key in $fields.Keys){
  $class,$member=$key.Split('.')
  $type=$game.GetType($class)
  if(!$type){$type=$first.GetType($class,$true)}
  $field=$type.GetField($member,$flags)
  if(!$field -or $field.IsStatic -or $field.FieldType.FullName -cne $fields[$key] -or
     ($key -in 'ComplexRecipe.recipeCategoryID','KAnimFile.homedirectory' -and !$field.IsPublic) -or
     ($key -eq 'SpaceArtifact.loadCharmed' -and $field.IsInitOnly)){
   throw "Missing or changed ONI field: $key"
  }
 }
 Write-Host "ONI compatibility checks passed for $count methods and $($fields.Count) fields."
}
Test-PrinterBindings
