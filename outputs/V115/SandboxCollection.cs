using System.Collections.Generic;
using HarmonyLib;
using Filter=SandboxToolParameterMenu.SelectorValue.SearchFilter;

namespace Solemn {
 [HarmonyPatch(typeof(SandboxToolParameterMenu),"ConfigureEntitySelector")]
 static class SandboxCollection {
  [HarmonyPriority(Priority.Last)]
  static void Postfix(SandboxToolParameterMenu __instance){
   var menu=__instance.entitySelector;
   if(menu==null||menu.filters==null||menu.options==null)return;
   string label=ModText.Category;
   foreach(var filter in menu.filters)if(filter!=null&&filter.Name==label)return;
   var mug=Assets.TryGetPrefab(new Tag(Registry.Mug));
   if(mug==null)return;
   // The vanilla selector builds its options before spawning the filter buttons.
   // Preserve other filters, their options, and the current sandbox selection.
   var present=new HashSet<Tag>();
   foreach(var obj in menu.options){
    var item=obj as KPrefabID;
    if(item!=null)present.Add(item.PrefabTag);
   }
   var items=new HashSet<Tag>();
   var options=new List<object>(menu.options);
   foreach(var row in Catalog.Items){
    var prefab=Assets.TryGetPrefab(new Tag(row[0]));
    if(prefab==null)continue;
    var item=prefab.GetComponent<KPrefabID>();
    if(item==null||item.HasTag(GameTags.HideFromSpawnTool)||item.HasTag(GameTags.DeprecatedContent)||
       !Game.IsCorrectDlcActiveForCurrentSave(item))continue;
    items.Add(item.PrefabTag);
    if(present.Add(item.PrefabTag))options.Add(item);
   }
   if(items.Count==0)return;
   var filters=new List<Filter>(menu.filters);
   filters.Add(new Filter(label,obj=>{
    var item=obj as KPrefabID;
    return item!=null&&items.Contains(item.PrefabTag);
   },null,Def.GetUISprite(mug,"ui",false)));
   menu.options=options.ToArray();
   menu.filters=filters.ToArray();
  }
 }
}
