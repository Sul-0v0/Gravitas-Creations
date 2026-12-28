using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
namespace Solemn {
 static class Recipes {
  internal static void Register(){
   var mug=new Tag(Registry.Mug);
   if(Assets.TryGetPrefab(mug)==null)return;
   var owner=new Tag(Registry.ID);
   int n=0;
   foreach(var row in Catalog.Items){
    if(row[0]==Registry.Mug)continue;
    var id=new Tag(row[0]);
    if(Assets.TryGetPrefab(id)==null)continue;
    var src=new[]{new ComplexRecipe.RecipeElement(mug,2f)};
    var dst=new[]{new ComplexRecipe.RecipeElement(id,1f)};
    string key=ComplexRecipeManager.MakeRecipeID(Registry.ID,src,dst);
    if(ComplexRecipeManager.Get().GetRecipe(key)!=null)continue;
    var recipe=new ComplexRecipe(key,src,dst);
    recipe.fabricators=new List<Tag>{owner};
    recipe.time=Printer.WorkSeconds;
    recipe.description="将两个办公马克杯复刻成"+row[1]+"。";
    recipe.nameDisplay=ComplexRecipe.RecipeNameDisplay.Result;
    recipe.RequiresAllIngredientsDiscovered=true;
    recipe.sortOrder=n++;
   }
   Debug.Log("[Solemn93] native recipes: "+n);
  }
  internal static string Output(ComplexRecipe r){return r.results[0].material.ToString();}
  static readonly Tag Owner=new Tag(Registry.ID);
  internal static bool Ours(ComplexRecipe r){
   return r!=null&&r.fabricators!=null&&r.fabricators.Count==1&&r.fabricators[0]==Owner;
  }
  internal static bool Allowed(ComplexRecipe r){return r!=null&&Printer.Eligible(Output(r));}
  internal static string LockMessage(string id){
   return id.StartsWith("keepsake_",StringComparison.Ordinal)?"纪念品未发现":"工艺品未发现";
  }
 }
 // Keep the native undiscovered count. Mug discovery alone must never reveal the collection.
 [HarmonyPatch]
 static class Discovery {
  static IEnumerable<System.Reflection.MethodBase> TargetMethods(){
   foreach(var name in new[]{"AnyRecipeRequirementsDiscovered","AllRecipeRequirementsDiscovered"})
    yield return AccessTools.Method(typeof(ComplexFabricatorSideScreen),name);
  }
  static bool Prefix(ComplexRecipe __0,ref bool __result){
   if(!Recipes.Ours(__0))return true;
   __result=Recipes.Allowed(__0);return false;
  }
 }
 // Native undiscovered-recipe tooltips also request the UI names of hidden rows.
 [HarmonyPatch(typeof(ComplexRecipe),"GetUIName")]
 static class MaskLocked {
  static void Postfix(ComplexRecipe __instance,ref string __result){
   if(Recipes.Ours(__instance)&&!Recipes.Allowed(__instance))__result="？";
  }
 }
 [HarmonyPatch(typeof(ComplexFabricator),"SetRecipeQueueCount")]
 static class PublicCountGuard {
  static bool Prefix(ComplexFabricator __instance,ComplexRecipe __0,int __1){
   return !(__instance is PrintQueue)||__1==0||Recipes.Allowed(__0);
  }
 }
 [HarmonyPatch(typeof(ComplexFabricator),"SetRecipeQueueCountInternal")]
 static class CountGuard {
  static bool Prefix(ComplexFabricator __instance,ComplexRecipe __0,int __1){
   return !(__instance is PrintQueue)||__1==0||Recipes.Allowed(__0);
  }
 }
 [HarmonyPatch(typeof(ComplexFabricator),"IncrementRecipeQueueCount")]
 static class IncrementGuard {
  static bool Prefix(ComplexFabricator __instance,ComplexRecipe __0){
   return !(__instance is PrintQueue)||Recipes.Allowed(__0);
  }
 }
 // Zero minus one is the native shortcut to infinite production.
 [HarmonyPatch(typeof(ComplexFabricator),"DecrementRecipeQueueCount")]
 static class DecrementGuard {
  static bool Prefix(ComplexFabricator __instance,ComplexRecipe __0){
   return !(__instance is PrintQueue)||Recipes.Allowed(__0);
  }
 }
 [HarmonyPatch(typeof(ComplexFabricator),"CreateChore")]
 static class OperatorGate {
  static bool Prefix(ComplexFabricator __instance){
   var q=__instance as PrintQueue;
   return q==null||q.CanDispatch();
  }
 }
 [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
 public sealed class PrintQueue:ComplexFabricator,ISim200ms {
  static readonly System.Reflection.MethodInfo updateChore=AccessTools.Method(typeof(ComplexFabricator),"UpdateChore");
  internal Printer Driver {get{return workable as Printer;}}
  protected override void OnPrefabInit(){
   base.OnPrefabInit();
   choreType=Db.Get().ChoreTypes.AnalyzeArtifact;
  }
  protected override void OnSpawn(){
   // Grid origin = column 2. Storage aims relative to the collider centre.
   // Keep dispatch, fabrication, electricity and output locations independent.
   inStorage.gunTargetOffset=new Vector2(1.5f,0f);
   inStorage.storageFXOffset=new Vector3(2f,1.2f,0f);
   inStorage.SetOffsets(new[]{new CellOffset(1,0),new CellOffset(3,0),new CellOffset(0,0)});
   base.OnSpawn();
  }
  static readonly System.Reflection.FieldInfo charmFlag=AccessTools.Field(typeof(SpaceArtifact),"loadCharmed");
  internal static void FinishArtifact(GameObject item,Tag id){
   var artifact=item.GetComponent<SpaceArtifact>();
   if(artifact==null)return; // keepsakes
   // The prefab spawn callback normally supplies this non-serialized tier.
   // The fabricator can return an active GameObject before that callback.
   if(artifact.GetArtifactTier()==null){
    var prefab=Assets.TryGetPrefab(id);
    var source=prefab==null?null:prefab.GetComponent<SpaceArtifact>();
    if(source!=null)artifact.SetArtifactTier(source.GetArtifactTier());
   }
   if(artifact.GetArtifactTier()==null||item.GetComponent<DecorProvider>()==null){
    Debug.LogWarning("[Solemn93] Missing artifact tier or decor provider: "+id);
    return;
   }
   if(!artifact.isSpawned&&charmFlag!=null){
    // The native OnSpawn applies decor and animation once, in the right order.
    charmFlag.SetValue(artifact,false);
    return;
   }
   artifact.RemoveCharm();
  }
  public override float GetTotalSpeedModifier(){return 1f;}
  // Native queue owns pickup, storage, cancellation and material counts.
  protected override bool HasIngredients(ComplexRecipe recipe,Storage store){
   return Recipes.Allowed(recipe)&&base.HasIngredients(recipe,store);
  }
  internal bool CanDispatch(){
   return Driver!=null&&CurrentWorkingOrder!=null&&Recipes.Allowed(CurrentWorkingOrder)&&Driver.CanDispatch(CurrentWorkingOrder);
  }
  internal void RefreshOperator(){updateChore.Invoke(this,null);}
  bool restored;
  void RemoveLockedOrders(){
   // Wait until the colony discovery records are available after deserialization.
   if(restored||ArtifactSelector.Instance==null||DiscoveredResources.Instance==null)return;
   var list=GetRecipes();
   if(list==null||list.Length==0)return;
   restored=true;
   foreach(var r in list){
    if(IsRecipeQueued(r)&&!Recipes.Allowed(r))SetRecipeQueueCount(r,0);
   }
  }
  void ISim200ms.Sim200ms(float dt){
   RemoveLockedOrders();
   if(Driver!=null&&Driver.Automatic){operational.SetActive(operational.IsOperational&&operational.GetFlag(EnergyConsumer.PoweredFlag));return;}
   base.Sim200ms(dt);
  }
  internal void Commit(){base.CompleteWorkingOrder();}
  protected override List<GameObject> SpawnOrderProduct(ComplexRecipe r){
   var result=base.SpawnOrderProduct(r);
   if(result!=null)foreach(var item in result){
    if(item==null)continue;
    FinishArtifact(item,r.results[0].material);
    PrintedItem.Mark(item,r.results[0].material,Driver);
   }
   return result;
  }
 }
}










