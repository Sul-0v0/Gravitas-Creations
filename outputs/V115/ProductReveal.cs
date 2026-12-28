using System;
using UnityEngine;
namespace Solemn {
 // One short-lived animation per printer. No extra item component or saved state.
 internal sealed class ProductReveal {
  bool active,contact,playing,subscribed;
  int subscription;
  float arcVelocity,nextVelocity,physicsClock;
  GameObject item;
  KPrefabID id;
  Pickupable pickup;
  KBatchedAnimController visual;
  Matrix2x3 written;
  float unit,original,seed,pivot,top,rest,start,age,elapsed;
  readonly Action<object> landed;
  internal ProductReveal(){landed=OnLanded;}

  internal void Begin(GameObject product,KPrefabID identity,float span,float bottom,float clock){
   Stop();
   var anim=product.GetComponent<KBatchedAnimController>();
   var body=product.GetComponent<Pickupable>();
   if(anim==null||body==null||!(span>0f)||!(anim.animScale>0f)||!(anim.animHeight>0f)||
      anim.navMatrix!=Matrix2x3.identity)return;
   original=anim.animScale;
   unit=original*anim.animHeight;
   // Retain the same small silhouette as V108 until the real impact.
   seed=Math.Min(.40f,.27f/(span*original));
   pivot=bottom/unit;
   top=product.transform.position.y;
   rest=top-.94f+bottom;
   start=clock;
   age=elapsed=0f;
   physicsClock=start;arcVelocity=nextVelocity=3.4f;
   item=product;id=identity;pickup=body;visual=anim;
   contact=playing=false;
   subscription=id.Subscribe((int)GameHashes.Landed,landed);
   subscribed=active=true;
   written=Matrix2x3.identity;
   Pose(seed,seed,0f);
   // Prime the very first fixed step even if the gravity system runs before our callback.
   SlowFall(1f/30f);
  }
  // ONI signals contact just before it removes gravity. Only record the event.
  void OnLanded(object data){if(active)contact=true;}
  void Unlisten(){
   if(subscribed&&id!=null)id.Unsubscribe(subscription);
   subscribed=false;
  }
  void Pose(float width,float height,float anchor){
   // Local animation Y points down. The last column compensates for the
   // unscaled pivot without moving the item, its hitbox or its visibility cell.
   var m=Matrix2x3.identity;
   m.m00=width;m.m11=height;
   m.m12=pivot*(1f-height)*anchor;
   if(m==written)return;
   visual.navMatrix=written=m;
   visual.SetDirty();
  }
  bool OwnsProduct(){
   return visual!=null&&visual.navMatrix==written&&visual.animScale==original&&
     visual.animScale*visual.animHeight==unit&&id!=null&&item!=null&&
     pickup!=null&&pickup.storage==null&&!id.HasTag(GameTags.Stored)&&!id.HasTag(GameTags.Equipped)&&
     GameComps.Gravities!=null&&GameComps.Fallers!=null&&GameComps.Fallers.Has(item);
  }
  // Use the same viewing clock for both directions. No hold or mode switch
  // at the top. The easing is symmetric around zero and smoothly dies away
  // as the vertical speed builds back up. Outside this narrow band the
  // acceleration is close to gravity, with a little quadratic air drag.
  static float Rate(){return Math.Max(1f,Math.Min(3f,Time.timeScale));}
  static float Acceleration(float speed){
   float k=speed*2f;
   return -9.8f*(1f-.5f/(1f+k*k))-.052f*speed*Math.Abs(speed);
  }
  internal void SlowFall(float dt){
   if(!active||contact||dt<=0f||Time.timeScale<=0f||!OwnsProduct())return;
   var gravity=GameComps.Gravities;
   if(!gravity.Has(item))return;
   var handle=gravity.GetHandle(item);
   if(!handle.IsValid())return;
   var state=gravity.GetData(handle);
   if(state.elapsedTime<start)return;
   // The preparation call and ISim33ms may refer to the same step.
   // Advance the curve only once per tick consumed by the game.
   if(state.elapsedTime>physicsClock){
    physicsClock=state.elapsedTime;
    arcVelocity=nextVelocity;
   }
   float rate=Rate();
   float h=dt/rate;
   float half=arcVelocity+.5f*h*Acceleration(arcVelocity);
   nextVelocity=arcVelocity+h*Acceleration(half);
   // Supply the mean velocity for this interval. ONI subtracts g*dt
   // before displacement and handles its own collisions and landing.
   state.velocity.y=9.8f*dt+.5f*(arcVelocity+nextVelocity)/rate;
   gravity.SetData(handle,state);
  }
  // Return a single cue as the squash changes into the upward spring.
  internal bool Step(float dt){
   if(!active||dt<=0f)return false;
   if(!OwnsProduct()){
    Stop();return false;
   }
   var gravity=GameComps.Gravities;
   if(!contact){
    age+=Math.Min(dt/Rate(),.2f);
    if(!gravity.Has(item)||age>3f){Stop();return false;}
    var handle=gravity.GetHandle(item);
    if(!handle.IsValid()||gravity.GetData(handle).elapsedTime<start){Stop();return false;}
    // Close the gap between the small drawing and the full-size collider
    // over the descent. Unknown floor heights are resolved on contact.
    float y=item.transform.position.y;
    top=Math.Max(top,y);
    float descent=Math.Min(1f,(top-y)/Math.Max(.01f,top-rest));
    Pose(seed,seed,descent);
    return false;
   }
   if(!playing){
    Unlisten();
    playing=true;
    Pose(seed,seed,1f);
    return false;
   }
   if(gravity.Has(item)){Stop();return false;}
   float before=elapsed;
   elapsed+=dt;
   // Squash on contact, spring up, yield under the weight, then settle.
   if(elapsed<.06f)Tween(elapsed/.06f,seed,seed,seed*1.18f,seed*.74f);
   else if(elapsed<.26f)Tween((elapsed-.06f)/.20f,seed*1.18f,seed*.74f,.97f,1.13f);
   else if(elapsed<.39f)Tween((elapsed-.26f)/.13f,.97f,1.13f,1.04f,.955f);
   else if(elapsed<.52f)Tween((elapsed-.39f)/.13f,1.04f,.955f,1f,1f);
   else Stop();
   return before<.085f&&elapsed>=.085f&&elapsed<.39f;
  }
  void Tween(float t,float x0,float y0,float x1,float y1){
   float a=t*t*(3f-2f*t);
   Pose(x0+(x1-x0)*a,y0+(y1-y0)*a,1f);
  }
  internal void Stop(){
   if(!active)return;
   active=false;
   Unlisten();
   if(visual!=null&&visual.navMatrix==written){
    visual.navMatrix=Matrix2x3.identity;
    visual.SetDirty();
   }
   visual=null;item=null;id=null;pickup=null;
  }
 }
}
