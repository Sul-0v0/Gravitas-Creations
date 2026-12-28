using System;
using UnityEngine;
namespace HarmonyLib{public class HarmonyPatch:Attribute{public HarmonyPatch(Type t,string s){}}}
namespace UnityEngine {
 public static class Time {public static float timeScale=1f;}
 public struct Vector3 {public float y;}
 public class Transform {public Vector3 position=new Vector3{y=610.94f};}
 public struct Vector2{public float x,y;public Vector2(float a,float b){x=a;y=b;}}
 public class Mathf{public static float Abs(float n){return Math.Abs(n);}}
 public class GameObject{
  public Transform transform=new Transform();
  public Pickupable pickup; public KPrefabID id=new KPrefabID();
  public KBoxCollider2D box=new KBoxCollider2D();
  public KBatchedAnimController anim=new KBatchedAnimController();
  public T GetComponent<T>()where T:class{return id as T??box as T??pickup as T??anim as T;}
 }
}
public struct Matrix2x3 {
 public float m00,m11,m12;
 public static readonly Matrix2x3 identity=new Matrix2x3{m00=1f,m11=1f};
 public static bool operator ==(Matrix2x3 a,Matrix2x3 b){return a.m00==b.m00&&a.m11==b.m11&&a.m12==b.m12;}
 public static bool operator !=(Matrix2x3 a,Matrix2x3 b){return !(a==b);}
 public override bool Equals(object obj){return obj is Matrix2x3&&this==(Matrix2x3)obj;}
 public override int GetHashCode(){return m00.GetHashCode();}
}
public class KBatchedAnimController{
 public Matrix2x3 navMatrix=Matrix2x3.identity;
 public float animHeight=1f;
 public float animScale=.005f;
 public int dirty;
 public void SetDirty(){dirty++;}
}
public class KBoxCollider2D{
 public Vector2 size=new Vector2(1,1),offset;
 public Vector2 restOffset{get{return offset;}}
}
public struct Tag{
 string v;public Tag(string s){v=s;}public override string ToString(){return v;}
}
public enum GameHashes{Landed=1188683690}
public class KPrefabID{
 public Action<object> callback;
 public int Subscribe(int hash,Action<object> fn){
  if(hash!=(int)GameHashes.Landed||callback!=null)throw new Exception("invalid event registration");
  callback=fn;return 31;
 }
 public void Unsubscribe(int id){
  if(id!=31||callback==null)throw new Exception("invalid event removal");
  callback=null;
 }
 public Tag PrefabTag;
 public bool marked,stored,equipped;
 public bool HasTag(Tag t){return t.ToString()=="Stored"?stored:t.ToString()=="Equipped"?equipped:marked;}
 public void AddTag(Tag t,bool save){marked=save;}
}
public static class GameTags{public static Tag Stored=new Tag("Stored"),Equipped=new Tag("Equipped");}
public struct Handle{public bool invalid;public bool IsValid(){return !invalid;}}
public struct Body{public Vector2 velocity;public float elapsedTime;}
public class Gravity{
 public bool active,invalid;
 public Body state;
 public int updates;
 public bool Has(GameObject g){return active;}
 public Handle GetHandle(GameObject g){return new Handle{invalid=invalid};}
 public Body GetData(Handle h){return state;}
 public void SetData(Handle h,Body b){updates++;state=b;}
}
public class Fallers{
 public bool active,blocked; public int adds,removes;
 public bool Has(GameObject g){return active;}
 public void Add(GameObject g,Vector2 v){
  if(active)throw new Exception("Duplicate faller");
  adds++;active=true;if(blocked)return;
  GameComps.Gravities.active=true;GameComps.Gravities.state.velocity=v;
 }
 public void Remove(GameObject g){active=false;removes++;}
}
public static class GameComps{public static Gravity Gravities;public static Fallers Fallers;}
public class Pickupable{
 public object storage;
 public bool handleFallerComponents=true;
 public Pickupable(){gameObject.pickup=this;}
 public GameObject gameObject=new GameObject();
 public T GetComponent<T>()where T:class{return gameObject.GetComponent<T>();}
}
namespace Solemn {
 class Printer {internal readonly ProductReveal reveal=new ProductReveal();}
 class Landing {
  static void Check(bool ok,string message){if(!ok){Console.Error.WriteLine(message);Environment.Exit(1);}}
  const float native=.005f;
  static GameObject Spawn(string key,int mode,Printer p,float size){
   var g=GameComps.Gravities=new Gravity{active=mode==1};
   GameComps.Fallers=new Fallers{active=mode==1||mode==2,blocked=mode==7};
   if(mode==1){g.state.elapsedTime=7.25f;g.state.velocity.x=.3f;}
   var pickup=new Pickupable();var go=pickup.gameObject;
   go.anim.animScale=size;
   go.id.stored=mode==3;
   if(mode==4)pickup.handleFallerComponents=false;
   go.id.equipped=mode==5;
   if(mode==6)go.anim=null;
   if(mode==8)go.anim.navMatrix.m12=8f;
   go.id.PrefabTag=new Tag(key);PrintedItem.Prefix(pickup);
   Check(go.box.offset.y==0,"changed natural item");
   PrintedItem.Mark(go,go.id.PrefabTag,p);
   return go;
  }
  static void Arc(string key,int mode,float dt,System.IO.TextWriter output){
   Time.timeScale=1f;
   var p=new Printer();
   float size=mode==1?.0062f:native;
   var go=Spawn(key,mode,p,size);
   var g=GameComps.Gravities;var f=GameComps.Fallers;
   float span;
   float height=FloorDistances.For(key,out span);
   Check(height>0&&Math.Abs(.5f-go.box.offset.y-height)<.0001f,key);
   float offset=go.box.offset.y;
   if(mode>=3){
    Check(!g.active&&f.adds==0&&g.updates==0&&go.anim.dirty==0,"stored or unrelated");
    return;
   }
   Check(g.state.velocity.x==(mode==1?.3f:0f)&&g.state.velocity.y>3.45f&&g.state.velocity.y<3.61f&&f.adds+g.updates==2&&f.removes==(mode==2?1:0),"impulse");
   float small=go.anim.navMatrix.m00,prev=0f;
   Check(small*size*span>=.245f&&small*size*span<=.2701f&&small<=.401f&&go.anim.dirty==1,"seed "+key);
   p.reveal.Step(0);Check(go.anim.dirty==1,"paused");
   float start=g.state.elapsedTime,y=.94f,peak=0,land=0;
   int tick=0;
   if(output!=null)output.WriteLine("{0},0,air,{1},{2},{2},0",key,y,small);
   for(int j=1;j<=180&&y>height;j++){
    var before=g.state.velocity;
    p.reveal.SlowFall(dt);
    Check(g.state.velocity.x==before.x,"changed lateral velocity");
    g.state.velocity.y-=9.8f*dt; y+=g.state.velocity.y*dt;
    Check(g.state.velocity.y>=-5.85f,"impact speed");
    g.state.elapsedTime=start+j*dt;
    if(y<=height){y=height;land=j*dt;}
    go.transform.position.y=610+y;
    if(land!=0){
     Check(go.id.callback!=null,"missing landing listener");
     go.id.callback(null);g.active=false;
    }
    Check(!p.reveal.Step(dt),"sound before spring");
    var mat=go.anim.navMatrix;
    float shift=mat.m12*size;
    if(output!=null)output.WriteLine("{0},{1},{2},{3},{4},{5},{6}",key,j,land==0?"air":"contact",y,mat.m00,mat.m11,shift);
    Check(mat.m00==small&&mat.m11==small,"airborne growth "+key);
    Check(shift>=prev-.0001f&&shift<=height*(1-small)+.0001f&&y-shift-height*small>-.0001f,"air alignment "+key);
    if(y>peak){peak=y;Check(shift==0,"offset on ascent");}
    Check(go.anim.animScale==size&&go.box.offset.y==offset&&go.box.size.y==1f,"collider/scale changed");
    prev=shift;tick=j;
   }
   Check(peak>=1.50f&&peak<1.59f&&land>.72f&&land<1.10f,"arc "+key+" "+peak);
   Check(go.id.callback==null&&Math.Abs(prev-height*(1-small))<.00001f,"contact did not align "+key);
   float high=0,low=1;bool pressed=false;int pops=0;
   for(int k=1;k<=Math.Ceiling(.57/dt);k++){
    if(p.reveal.Step(dt)){pops++;Check(k*dt>=.0849f&&k*dt<.136f,"pop timing");}
    var mat=go.anim.navMatrix;
    float shift=mat.m12*size;
    if(output!=null)output.WriteLine("{0},{1},ground,{2},{3},{4},{5}",key,tick+k,height,mat.m00,mat.m11,shift);
    Check(Math.Abs(height-shift-height*mat.m11)<.00001f,"feet drift "+key);
    Check(go.box.offset.y==offset&&go.transform.position.y==610+height,"physical drift");
    if(mat.m11<small&&mat.m00>small)pressed=true;
    high=Math.Max(mat.m11,high);if(high>1.1f)low=Math.Min(mat.m11,low);
    var pose=mat;Check(!p.reveal.Step(0f)&&pose==go.anim.navMatrix,"paused bounce");
   }
   Check(pressed&&high>1.10f&&high<=1.1301f&&low<.97f&&low>.95f,"spring peak "+high+" settle "+low);
   Check(pops==1&&go.anim.navMatrix==Matrix2x3.identity&&go.anim.animScale==size,"failed restore "+key);
   int updates=go.anim.dirty;
   p.reveal.Step(.2f);p.reveal.Stop();Check(go.anim.dirty==updates,"extra writes after landing");
   go.box=new KBoxCollider2D();PrintedItem.Prefix(go.pickup);
   Check(Math.Abs(.5f-go.box.offset.y-height)<.0001f,"load");
   int writes=g.updates;g.state.velocity=new Vector2(0,-1);
   PrintedItem.Mark(go,go.id.PrefabTag,p);
   p.reveal.SlowFall(dt);
   Check(g.state.velocity.y==-1&&g.updates==writes&&go.anim.dirty==updates&&go.id.callback==null,"relaunch");
  }
  static void Interrupt(string key,int mode,bool onGround){
   Time.timeScale=1f;
   var p=new Printer();
   var go=Spawn(key,0,p,native);
   var g=GameComps.Gravities;
   g.state.elapsedTime=.3f;p.reveal.Step(.3f);
   if(onGround){
    go.id.callback(null);g.active=false;p.reveal.Step(.05f);p.reveal.Step(.12f);
    Check(go.id.callback==null,"listener lingered");
   }
   Check(go.anim.navMatrix.m11<1f,"missing reveal");
   var restore=Matrix2x3.identity;
   switch(mode){
    case 0: go.id.stored=true;break;
    case 1: go.id.equipped=true;break;
    case 2: g.active=onGround;break;
    case 3: if(onGround)GameComps.Fallers.active=false;else g.invalid=true;break;
    case 4: p.reveal.Stop();break;
    case 5: go.anim.animScale=.0075f;break;
    case 6: GameComps.Gravities=null;break;
    case 7: if(onGround)go.id.stored=true;else g.state.elapsedTime=-1;break;
    case 8: for(int i=0;i<17;i++)p.reveal.Step(.2f);break;
    case 9: Spawn(key,0,p,native);break;
    case 10: go.pickup.storage=new object();break;
    case 11: restore.m12=33f;go.anim.navMatrix=restore;break;
   }
   g.state.velocity.y=-3f;
   if(mode!=9)p.reveal.SlowFall(1f/30f);
   Check(g.state.velocity.y==-3f&&!p.reveal.Step(.01f),"drag or sound on interruption");
   Check(go.id.callback==null&&go.anim.navMatrix==restore,"restore case "+mode+" ground="+onGround);
   if(mode==5)Check(go.anim.animScale==.0075f,"other visual owner");
   p.reveal.Stop();
  }
  static void AddCue(int speed,int frame){
   string path="tests/mix"+speed+".score";
   var rows=new System.Collections.Generic.List<string>(System.IO.File.ReadAllLines(path));
   string cue=System.IO.File.ReadAllText("tests/pop.cue");
   double time=.1+708.0/(20*speed)+frame/60.0;
   int index=rows.FindIndex(row=>Double.Parse(row.Split(' ')[0])>time);
   Check(index>0,"cue time beyond timeline");
   rows.Insert(index,time.ToString("F4")+cue.Substring(cue.IndexOf(' ')));
   System.IO.File.WriteAllLines(path,rows);
  }
  static void Playback(string key,int speed,System.IO.TextWriter file){
   Time.timeScale=speed==0?1:speed;
   var p=new Printer();var go=Spawn(key,0,p,native);var g=GameComps.Gravities;
   float bottom=FloorDistances.For(key),y=.94f;
   int step=0;
   bool hit=false;
   int contactFrame=0,pops=0,peakFrame=0;float maxY=y;
   for(int frame=0;frame<=180;frame++){
    int rate=speed==0?new[]{1,2,3}[(frame/7)%3]:speed;
    Time.timeScale=rate;
    if(frame>0){
     int count=(step+rate)/2-step/2;
     step+=rate;
     for(int j=0;j<count&&!hit;j++){
      p.reveal.SlowFall(1f/30);
      g.state.velocity.y-=9.8f/30;y+=g.state.velocity.y/30;
      g.state.elapsedTime+=1f/30;
      if(y>maxY){maxY=y;peakFrame=frame;}
      if(y<=bottom){
       y=bottom;hit=true;contactFrame=frame;
       go.id.callback(null);g.active=false;
      }
      go.transform.position.y=610+y;
     }
     if(p.reveal.Step(rate/60f)){
      Check(hit&&frame>contactFrame,"cue preceded landing");
      if(speed!=0&&file!=null)AddCue(speed,frame);
      pops++;
     }
    }
    var m=go.anim.navMatrix;
    if(hit)Check(Math.Abs(y-m.m12*native-bottom*m.m11)<.00001f,"bottom lock at "+speed);
    else Check(m.m00==m.m11&&m.m00<=.401f,"large before touchdown at "+speed);
    if(file!=null)file.WriteLine("{0},{1},{2},{3},{4},{5}",speed,frame,y,m.m00,m.m11,m.m12*native);
    if(hit&&frame>contactFrame&&m==Matrix2x3.identity)break;
   }
   Check(hit&&pops==1&&go.anim.navMatrix==Matrix2x3.identity&&go.id.callback==null,"speed case "+speed);
   float seconds=(contactFrame-peakFrame)/60f;
   Check(seconds>=.35f&&seconds<=.66f,"descent "+key+" "+speed+"x "+seconds);
   if(key=="artifact_teapot"){
     Check(seconds>=.50f&&seconds<=.61f&&peakFrame>=21&&peakFrame<=26&&maxY>1.52f&&maxY<1.56f,"teapot airtime");
     Console.WriteLine("Teapot speed="+speed+" peak frame="+peakFrame+" touch="+contactFrame+" fall="+seconds);
   }
   Time.timeScale=1f;
  }
  static void Main(){
   System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
   int count=0;
   using(var output=new System.IO.StreamWriter("tests/flight.csv"))
   using(var samples=new System.IO.StreamWriter("tests/replay.csv")){
    output.WriteLine("id,step,phase,y,width,height,drop");
    samples.WriteLine("speed,frame,y,width,height,drop");
    foreach(var item in Catalog.Items){
     string key=item[0];if(key=="artifact_officemug")continue;
     for(int mode=0;mode<6;mode++)
      foreach(float dt in new[]{1f/60,.02f,1f/30,.05f})
       Arc(key,mode,dt,mode==0&&dt==1f/30?output:null);
     for(int k=0;k<12;k++){Interrupt(key,k,false);Interrupt(key,k,true);}
     for(int speed=0;speed<=3;speed++)Playback(key,speed,key=="artifact_teapot"?samples:null);
     Spawn(key,6,new Printer(),native);
     Check(GameComps.Gravities.state.velocity.y==3.6f,"missing visual should still launch");
     var blocked=Spawn(key,7,new Printer(),native);
     Check(!GameComps.Gravities.active&&blocked.anim.dirty==0,"blocked launch");
     var foreign=Spawn(key,8,new Printer(),native);
     Check(foreign.anim.navMatrix.m12==8f&&foreign.id.callback==null,"foreign nav matrix");
     count++;
    }
   }
   Check(count==41,"wrong count");
   var cup=Spawn("artifact_officemug",0,new Printer(),native);
   Check(!cup.id.marked&&!GameComps.Gravities.active&&cup.anim.dirty==0,"cup");
   Console.WriteLine("41 products x 6 states x 4 steps; all 164 speed runs and 984 interrupts; contact event, floor lock, squash, stretch, recovery OK");
  }
 }
}
