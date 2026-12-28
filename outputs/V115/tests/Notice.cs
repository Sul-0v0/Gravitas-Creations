using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
namespace Solemn {
 // The recipe panel is pooled and reused for other fabricators. Release every
 // change before vanilla draws a different recipe, or the panel is dismissed.
 [HarmonyPatch(typeof(SelectedRecipeQueueScreen),"RefreshQueueCountDisplay")]
 static class DiscoveryNotice {
  sealed class Saved {
   internal readonly List<GameObject> hidden=new List<GameObject>();
   internal GameObject notice;
   internal LocText label;
   internal string original;
   internal bool visible;
   internal void Hide(Component control){
    if(control==null||!control.gameObject.activeSelf||notice.transform.IsChildOf(control.transform))return;
    hidden.Add(control.gameObject);
    control.gameObject.SetActive(false);
   }
  }
  static readonly ConditionalWeakTable<SelectedRecipeQueueScreen,Saved> states=new ConditionalWeakTable<SelectedRecipeQueueScreen,Saved>();
  internal static void Restore(SelectedRecipeQueueScreen panel){
   Saved saved;
   if(!states.TryGetValue(panel,out saved))return;
   states.Remove(panel);
   if(saved.label!=null)saved.label.SetText(saved.original);
   if(saved.notice!=null)saved.notice.SetActive(saved.visible);
   foreach(var item in saved.hidden)if(item!=null)item.SetActive(true);
  }
  public static void Prefix(SelectedRecipeQueueScreen __instance){Restore(__instance);}
  public static void Postfix(SelectedRecipeQueueScreen __instance,ComplexFabricator ___target,string ___selectedRecipeCategoryID){
   if(!(___target is PrintQueue))return;
   // Vanilla already materializes the selected category while rebuilding the
   // panel. Read the first match from the same ordered array without a second
   // Where/ToList, and never retain a selection across pooled panel changes.
   var recipes=___target.GetRecipes();
   if(recipes==null)return;
   ComplexRecipe selected=null;
   foreach(var r in recipes){
    if(r!=null&&r.recipeCategoryID==___selectedRecipeCategoryID){selected=r;break;}
   }
   if(selected==null||Recipes.Allowed(selected))return;
   var panel=__instance;
   var notice=panel.UndiscoveredMaterialsContainer;
   if(notice==null)return;
   var label=notice.GetComponentInChildren<LocText>(true);
   if(label==null)return;
   var saved=new Saved{notice=notice,label=label,original=label.text,visible=notice.activeSelf};
   states.Add(panel,saved);
   saved.Hide(panel.DecrementButton);
   saved.Hide(panel.IncrementButton);
   saved.Hide(panel.InfiniteButton);
   saved.Hide(panel.QueueCount);
   if(panel.InfiniteIcon!=null)saved.Hide(panel.InfiniteIcon.transform);
   notice.SetActive(true);
   label.SetText(Recipes.LockMessage(Recipes.Output(selected)));
  }
 }
 [HarmonyPatch(typeof(SelectedRecipeQueueScreen),"OnCmpDisable")]
 static class ReleaseNotice {
  public static void Prefix(SelectedRecipeQueueScreen __instance){DiscoveryNotice.Restore(__instance);}
 }
}

