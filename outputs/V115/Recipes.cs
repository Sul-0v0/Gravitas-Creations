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
    var prefab=Assets.TryGetPrefab(id);
    if(prefab==null)continue;
    var content=prefab.GetComponent<KPrefabID>();
    if(content==null)continue;
    var src=new[]{new ComplexRecipe.RecipeElement(mug,2f)};
    var dst=new[]{new ComplexRecipe.RecipeElement(id,1f)};
    string key=ComplexRecipeManager.MakeRecipeID(Registry.ID,src,dst);
    if(ComplexRecipeManager.Get().GetRecipe(key)!=null)continue;
    // Prefabs load before the colony. Let GetRecipes filter each save's
    // active DLC, even when both collection requirements are turned off.
    var recipe=new ComplexRecipe(key,src,dst,content.GetRequiredDlcIds(),content.GetForbiddenDlcIds());
    recipe.fabricators=new List<Tag>{owner};
    recipe.time=Printer.WorkSeconds;
    string item=ModText.Item(row);
    recipe.description=ModText.Recipe(item,Registry.UsesAnalysis);
    if(!ModText.NativeNames)recipe.customName=item;
    recipe.nameDisplay=ComplexRecipe.RecipeNameDisplay.Result;
    recipe.RequiresAllIngredientsDiscovered=true;
    recipe.sortOrder=n++;
   }
   Debug.Log("[Solemn118] "+(Registry.UsesAnalysis?"Spaced Out!":"Base game")+" recipe candidates: "+n);
  }
  internal static string Output(ComplexRecipe r){return r.results[0].material.ToString();}
  static readonly Tag Owner=new Tag(Registry.ID);
  internal static bool Ours(ComplexRecipe r){
   return r!=null&&r.fabricators!=null&&r.fabricators.Count==1&&r.fabricators[0]==Owner;
  }
  internal static bool Allowed(ComplexRecipe r){
   return r!=null&&Game.Instance!=null&&Game.IsCorrectDlcActiveForCurrentSave(r)&&Printer.Eligible(Output(r));
  }
  internal static string LockMessage(string id){
   return id.StartsWith("keepsake_",StringComparison.Ordinal)?
    ModText.Pick("纪念品未发现","Keepsake not discovered"):ModText.Pick("工艺品未发现","Artifact not discovered");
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
  static void Postfix(ComplexRecipe __instance,bool __0,ref string __result){
   if(!Recipes.Ours(__instance))return;
   if(!Recipes.Allowed(__instance)){__result=ModText.Pick("？","?");return;}
   // GetUIName normally uses the game's item name. Preserve the optional amount
   // when this mod is set to a different language, without renaming the item.
   if(!ModText.NativeNames&&!string.IsNullOrEmpty(__instance.customName)){
    __result=__instance.customName;
    if(__0)__result+=ModText.Pick(""," ")+__instance.results[0].amount;
   }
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
 // Use the native exclusion list so the material picker, sweepers and
 // Duplicant fetches all check the actual mug, not its discovery record.
 [HarmonyPatch(typeof(ComplexFabricator),"get_ForbiddenTags")]
 static class MugExclusions {
  static readonly Tag[] shells={GameTags.CharmedArtifact};
  static void Postfix(ComplexFabricator __instance,ref Tag[] __result){
   if(!(__instance is PrintQueue)||!Registry.UsesAnalysis)return;
   if(__result==null||__result.Length==0){__result=shells;return;}
   if(Array.IndexOf(__result,GameTags.CharmedArtifact)>=0)return;
   var copy=new Tag[__result.Length+1];
   __result.CopyTo(copy,0);copy[copy.Length-1]=GameTags.CharmedArtifact;
   __result=copy;
  }
 }
 // The detail tooltip uses an unfiltered WorldInventory.GetAmount even
 // though the recipe list uses GetAmountWithoutTag.
 [HarmonyPatch(typeof(SelectedRecipeQueueScreen),"GetIngredientDescription")]
 static class MugDescription {
  static readonly Tag mug=new Tag(Registry.Mug);
  internal static float Available(ComplexFabricator machine){
   // Match ComplexFabricatorSideScreen.HasAllRecipeRequirements. Once a
   // mug is delivered it leaves public inventory and belongs to this order.
   var blocked=machine.ForbiddenTags;
   return machine.GetMyWorld().worldInventory.GetAmountWithoutTag(mug,true,blocked)
    +machine.inStorage.GetAmountAvailable(mug,blocked)
    +machine.buildStorage.GetAmountAvailable(mug,blocked);
  }
  static bool Prefix(ComplexFabricator ___target,ComplexRecipe.RecipeElement __0,ref bool __1,ref string __result){
   var machine=___target as PrintQueue;
   if(machine==null||__0.material.Name!=Registry.Mug||(!Registry.UsesAnalysis&&ModText.NativeNames))return true;
   float count=Registry.UsesAnalysis?Available(machine):machine.GetMyWorld().worldInventory.GetAmount(mug,true);
   machine.visibleMugs=count;
   __1=count>=__0.amount;
   string need=ModText.NativeNames?GameUtil.GetFormattedByTag(mug,__0.amount,GameUtil.TimeSlice.None):ModText.MugCount(__0.amount);
   string have=ModText.NativeNames?GameUtil.GetFormattedByTag(mug,count,GameUtil.TimeSlice.None):ModText.MugCount(count);
   string line=ModText.Pick("可用：","Available: ")+have;
   __result=ModText.Mug(Registry.UsesAnalysis)+ModText.Pick("：",": ")+need+
    "\n<size=12>"+(__1?line:"<color=#E68280>"+line+"</color>")+"</size>";
   return false;
  }
 }
 [HarmonyPatch(typeof(ComplexFabricatorSideScreen),"RefreshIngredientAvailabilityVis")]
 static class MugAvailability {
  static readonly System.Reflection.MethodInfo refresh=AccessTools.Method(typeof(SelectedRecipeQueueScreen),"RefreshIngredientDescriptors");
  static void Postfix(ComplexFabricator ___targetFab,SelectedRecipeQueueScreen ___recipeScreen){
   var machine=___targetFab as PrintQueue;
   if(machine==null||!Registry.UsesAnalysis||___recipeScreen==null||
      !___recipeScreen.gameObject.activeInHierarchy||Time.unscaledTime<machine.nextMugCheck)return;
   machine.nextMugCheck=Time.unscaledTime+.25f;
   float current=MugDescription.Available(machine);
   if(machine.visibleMugs==current)return;
   machine.visibleMugs=current;
   if(refresh!=null)refresh.Invoke(___recipeScreen,null);
  }
 }
 [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
 public sealed class PrintQueue:ComplexFabricator,ISim200ms {
  internal float visibleMugs=-1f,nextMugCheck;
  static readonly System.Reflection.MethodInfo updateChore=AccessTools.Method(typeof(ComplexFabricator),"UpdateChore");
  internal Printer Driver {get{return workable as Printer;}}
  protected override void OnPrefabInit(){
   base.OnPrefabInit();
   var chores=Db.Get().ChoreTypes;
   choreType=Registry.UsesAnalysis?chores.AnalyzeArtifact:chores.Art;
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
    Debug.LogWarning("[Solemn118] Missing artifact tier or decor provider: "+id);
    return;
   }
   // Vanilla artifacts already spawn with their final decor and no crust.
   if(!Registry.UsesAnalysis)return;
   if(!artifact.isSpawned&&charmFlag!=null){
    // The native OnSpawn applies decor and animation once, in the right order.
    charmFlag.SetValue(artifact,false);
    return;
   }
   artifact.RemoveCharm();
  }
  public override float GetTotalSpeedModifier(){return 1f;}
  static readonly System.Reflection.MethodInfo cancelWorking=AccessTools.Method(typeof(ComplexFabricator),"CancelWorkingOrder");
  static bool ProtectedMug(GameObject item){
   if(item==null)return false;
   var id=item.GetComponent<KPrefabID>();
   if(id==null||id.PrefabTag.Name!=Registry.Mug)return false;
   if(id.HasTag(GameTags.CharmedArtifact))return true;
   // On loading a save SpaceArtifact.OnSpawn restores the tag from loadCharmed.
   var a=item.GetComponent<SpaceArtifact>();
   return a!=null&&!a.isSpawned&&(charmFlag==null||(bool)charmFlag.GetValue(a));
  }
  internal bool SafeBatch(Storage store){
   if(!Registry.UsesAnalysis)return true;
   foreach(var item in store.GetItems())if(ProtectedMug(item))return false;
   return true;
  }
  static bool ReturnProtected(Storage store){
   bool changed=false;
   var items=store.GetItems();
   for(int i=items.Count-1;i>=0;i--){
    var item=items[i];
    if(!ProtectedMug(item))continue;
    store.Drop(item);
    changed=true;
   }
   return changed;
  }
  void CheckDeliveries(){
   if(!Registry.UsesAnalysis)return;
   // Existing saves and deliveries already in flight may predate the filter.
   // Cancel only the staged batch. The requested quantity stays in the queue.
   bool returned=ReturnProtected(buildStorage);
   if(returned&&CurrentWorkingOrder!=null&&buildStorage.GetAmountAvailable(new Tag(Registry.Mug))<2f){
    cancelWorking.Invoke(this,null);
    if(Driver!=null)Driver.ReturnBatch();
   }
   if(ReturnProtected(inStorage)||returned)SetQueueDirty();
  }
  // Native queue owns pickup, storage, cancellation and material counts.
  protected override bool HasIngredients(ComplexRecipe recipe,Storage store){
   return Recipes.Allowed(recipe)&&base.HasIngredients(recipe,store)&&SafeBatch(store);
  }
  internal bool CanDispatch(){
   return Driver!=null&&CurrentWorkingOrder!=null&&Recipes.Allowed(CurrentWorkingOrder)&&Driver.CanDispatch(CurrentWorkingOrder);
  }
  internal void RefreshOperator(){updateChore.Invoke(this,null);}
  bool restored;
  void RemoveLockedOrders(){
   // Wait until the colony discovery records are available after deserialization.
   if(restored||DiscoveredResources.Instance==null)return;
   if(Registry.UsesAnalysis&&ArtifactSelector.Instance==null)return;
   var list=GetRecipes();
   if(list==null||list.Length==0)return;
   restored=true;
   foreach(var r in list){
    if(IsRecipeQueued(r)&&!Recipes.Allowed(r))SetRecipeQueueCount(r,0);
   }
  }
  void ISim200ms.Sim200ms(float dt){
   CheckDeliveries();
   RemoveLockedOrders();
   if(Driver!=null&&Driver.Automatic){operational.SetActive(operational.IsOperational&&operational.GetFlag(EnergyConsumer.PoweredFlag));return;}
   base.Sim200ms(dt);
  }
  public override void CompleteWorkingOrder(){
   if(SafeBatch(buildStorage))base.CompleteWorkingOrder();
  }
  internal void Commit(){CompleteWorkingOrder();}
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










