using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
namespace Solemn {
 // Reuse the RGBA texture already updated by Machine.Draw. No GPU region copy.
 // A material property block is shared only within a batch.
 [HarmonyPatch(typeof(KBatchedAnimController),"ApplySymbolOverrides")]
 sealed class NativeSurface : IDisposable {
  static readonly Dictionary<KBatchedAnimController,NativeSurface> live=new Dictionary<KBatchedAnimController,NativeSurface>();
  readonly KBatchedAnimController controller;
  readonly Texture2D texture;
  readonly KAnimBatch.AtlasList bindings=new KAnimBatch.AtlasList(0,1);
  KAnimBatch assigned;
  int index=-1;
  bool warned;
  public NativeSurface(KBatchedAnimController c,Texture2D source){
   controller=c;texture=source;
   texture.name="SolemnBody"+c.GetInstanceID();
   live.Add(c,this);
   c.SetDirty();
  }
  static void Postfix(KBatchedAnimController __instance,ref bool __result){
   NativeSurface surface;
   if(live.Count==0||!live.TryGetValue(__instance,out surface))return;
   if(surface.Bind())__result=true;
  }
  bool Bind(){
   var batch=controller.GetBatch();
   if(batch==null)return false;
   var group=KAnimBatchManager.Instance().GetBatchGroupData(controller.batchGroupID);
   var body=group.GetSymbol(new KAnimHashedString("body"));
   if(body==null)return false;
   int start=batch.atlases.Count;
   int limit=KAnimBatchManager.MaxAtlasesByMaterialType[(int)batch.materialType];
   if(assigned!=batch||index<start||index>=limit){
    assigned=batch;index=-1;
    for(int candidate=start;candidate<limit;candidate++){
     bool taken=false;
     foreach(var other in live.Values){
      if(other!=this&&other.assigned==batch&&other.index==candidate){taken=true;break;}
     }
     if(!taken){index=candidate;break;}
    }
   }
   if(index<0){
    if(!warned)Debug.LogWarning("[Solemn901] Building batch full, retaining native static body");
    warned=true;return false;
   }
   bindings.Reset(index,limit);
   var frame=group.GetSymbolFrameInstance(body.firstFrameIdx);
   frame.buildImageIdx=bindings.Add(texture);
   frame.uvMin=new Vector2(0,1);
   frame.uvMax=new Vector2(1,0);
   bindings.Apply(batch.matProperties);
   controller.SetSymbolOverride(body.firstFrameIdx,ref frame);
   return true;
  }
  public void Dispose(){live.Remove(controller);assigned=null;}
 }
}

