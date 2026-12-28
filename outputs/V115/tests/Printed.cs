using HarmonyLib;
using UnityEngine;
namespace Solemn {
 // Only replicas receive this persistent marker. Never change the shared prefab.
 [HarmonyPatch(typeof(Pickupable),"OnSpawn")]
 static class PrintedItem {
  static readonly Tag Replica=new Tag("SolemnPrintedReplica");
  internal static void Mark(GameObject item,Tag product,Printer printer){
   var id=item.GetComponent<KPrefabID>();
   float span;
   float bottom=FloorDistances.For(product.ToString(),out span);
   if(id==null||bottom<=0f)return;
   bool fresh=!id.HasTag(Replica);
   id.AddTag(Replica,true);
   Align(item,bottom);
   if(!fresh||id.HasTag(GameTags.Stored)||id.HasTag(GameTags.Equipped))return;
   float start;
   if(Pop(item,out start)&&printer!=null)
    printer.reveal.Begin(item,id,span,bottom,start);
  }
  // The only launch site is the new order product, never the OnSpawn patch.
  // Vanilla owns the trajectory, collision, landing, pickup and storage.
  internal const float LaunchSpeed=3.6f;
  static bool Pop(GameObject item,out float start){
   start=0f;
   var pickup=item.GetComponent<Pickupable>();
   if(pickup==null||!pickup.handleFallerComponents||item.GetComponent<KBoxCollider2D>()==null)return false;
   var gravity=GameComps.Gravities;
   var fallers=GameComps.Fallers;
   if(gravity==null||fallers==null)return false;
   if(gravity.Has(item)){
    var handle=gravity.GetHandle(item);
    if(!handle.IsValid())return false;
    var state=gravity.GetData(handle);
    if(state.elapsedTime<0f)return false;
    start=state.elapsedTime;
    state.velocity.y=LaunchSpeed;
    gravity.SetData(handle,state);
    return true;
   }
   // A resting faller has only a ground watcher. Re-register it the same
   // way Pickupable.OnOreSizeChanged does, with a nonzero launch velocity.
   if(fallers.Has(item))fallers.Remove(item);
   fallers.Add(item,new Vector2(0f,LaunchSpeed));
   return gravity.Has(item);
  }
  public static void Prefix(Pickupable __instance){
   var id=__instance.GetComponent<KPrefabID>();
   if(id!=null&&id.HasTag(Replica))Align(__instance.gameObject,FloorDistances.For(id.PrefabTag.ToString()));
  }
  static void Align(GameObject item,float bottom){
   if(bottom<=0f)return;
   var box=item.GetComponent<KBoxCollider2D>();
   if(box==null||Mathf.Abs(box.size.y-1f)>.001f)return;
   // GravityComponent places the pivot at halfHeight - restOffset.y.
   // Keep the native size, gravity, horizontal centre and release point.
   var rest=box.restOffset;
   float y=.5f*box.size.y-bottom;
   if(Mathf.Abs(rest.y-y)>.00001f)box.offset=new Vector2(rest.x,y);
  }
 }
}

