using System;
using System.Collections.Generic;
using UnityEngine;
namespace KSerialization{
 public enum MemberSerialization{OptIn}
 public class SerializationConfigAttribute:Attribute{public SerializationConfigAttribute(MemberSerialization x){}}
 public class SerializeAttribute:Attribute{}
}
namespace UnityEngine{
 public struct Vector3{
  public float x,y,z;
  public Vector3(float a,float b,float c){x=a;y=b;z=c;}
  public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
 }
 public static class Time{public static float deltaTime,timeScale=1f;}
 public static class Mathf{public static float Clamp01(float f){return Math.Max(0,Math.Min(1,f));}public static float Min(float a,float b){return Math.Min(a,b);}}
 public class GameObject{
  public static Storage storage;
  public static Operational mockPower;
  public T GetComponent<T>() where T:new(){
   if(typeof(T)==typeof(Solemn.PrintQueue))return (T)(object)Solemn.PrintQueue.Shared; if(typeof(T)==typeof(Storage))return (T)(object)storage;
   if(typeof(T)==typeof(Operational))return (T)(object)mockPower;
   return new T();
  }
  public void SetActive(bool b){if(b)Util.products++;}
 }
}
public interface ISim33ms {void Sim33ms(float dt);}
public class Db{
 public static Db Get(){return new Db();}
 public Db SkillPerks,DuplicantStatusItems,ChoreTypes;
 public Db MachineFetch,AnalyzeArtifact,CanStudyArtifact;
 public string Id,Processing;
 private Db(){SkillPerks=DuplicantStatusItems=ChoreTypes=MachineFetch=AnalyzeArtifact=CanStudyArtifact=this;}
}
public struct Tag{public Tag(string s){}}
public class HashedString{public HashedString(string s){}}
public class KAnimHashedString{public KAnimHashedString(string s){}}
public class CellOffset{public CellOffset(int x,int y){}}
public class KAnim{public enum PlayMode{Loop,Once,Paused}}
public class KAnimFile{}
public class KBatchedAnimController{
 public bool FlipX;
 public void SetSymbolVisiblity(KAnimHashedString key,bool b){}
 public object GetAnim(HashedString key){return this;}
 public object GetCurrentAnim(){return this;}
 public static int pose; public void SetPositionPercent(float p){pose=(int)(p*735);}
 public void UpdateAnim(float dt){}
}
public class Building{public Vector3 GetExtents(){return new Vector3();}}
public class Grid{public enum SceneLayer{Ore,BuildingFront}public static float GetLayerZ(SceneLayer layer){return 0;}}
public class ClusterManager{public static ClusterManager Instance;public bool visible=true;public bool IsPositionInActiveWorld(Vector3 p){return visible;}}
public class Assets{
 public static GameObject GetPrefab(Tag t){return new GameObject();}
 public static GameObject TryGetPrefab(Tag t){return new GameObject();}
 public static KAnimFile GetAnim(string s){return new KAnimFile();}
}
public class ArtifactSelector{
 public static ArtifactSelector Instance=new ArtifactSelector();
 public List<string> GetAnalyzedArtifactIDs(){return new List<string>{"artifact_test"};}
}
public class DiscoveredResources{
 public static DiscoveredResources Instance=new DiscoveredResources();
 public static bool found=true;public bool IsDiscovered(Tag t){return found;}
}
public class PrimaryElement{public float MassPerUnit=25;}
public class SpaceArtifact{public void RemoveCharm(){}}
public class EnergyConsumer{public static int PoweredFlag;}
public class Operational{public bool hasPower=true;public bool GetFlag(int flag){return hasPower;}public enum State{None}public bool IsOperational=true,active;public void SetActive(bool on){active=on;}}
public class Storage{
 public int cups,returned;
 public float GetAmountAvailable(Tag t){return cups;}
 public void Drop(Tag t){returned+=cups;cups=0;}
 public void ConsumeIgnoringDisease(Tag t,float n){if(n!=2||cups!=2)throw new Exception();cups-=2;}
}
public class FetchList2{
 public static float amount;
 public bool IsComplete;
 public FetchList2(Storage s,Db d){}
 public void Add(Tag t,object forbidden,float kg,Operational.State st){amount=kg;}
 public void Cancel(string s){}
 public void Submit(Action a,bool b){}
}
public class Chore{public bool isComplete;public void Cancel(string s){isComplete=true;}}
public class WorkChore<T>:Chore{public WorkChore(Db d,T w,Action<Chore> on_end){}}
public class WorkerBase:GameObject{}
public interface ISidescreenButtonControl{}
public class Workable:GameObject{
 public GameObject gameObject=new GameObject();
 public WorkerBase worker;
 public Workable transform{get{return this;}}
 public Vector3 position;
 public string requiredSkillPerk,workerStatusItem;
 public KAnimFile[] overrideAnims;
 public HashedString[] workAnims;
 public KAnim.PlayMode workAnimPlayMode;
 public bool synchronizeAnims,lightEfficiencyBonus,showProgressBar;
 public void SetWorkTime(float f){}
 public void SetOffsets(CellOffset[] cells){}
 public virtual float GetEfficiencyMultiplier(WorkerBase w){return 1;}
 public virtual HashedString[] GetWorkPstAnims(WorkerBase w,bool ok){return null;}
 public virtual Vector3 GetWorkOffset(){return new Vector3();}
 protected virtual void OnPrefabInit(){}
 protected virtual void OnSpawn(){}
 protected virtual void OnCmpDisable(){}
 protected virtual void OnCleanUp(){}
 protected virtual void OnStartWork(WorkerBase w){}
 protected virtual void OnStopWork(WorkerBase w){}
 protected virtual void OnCompleteWork(WorkerBase w){}
 protected virtual bool OnWorkTick(WorkerBase w,float dt){return false;}
}
public class Util{public static int products; public static GameObject KInstantiate(GameObject o,Vector3 p){return new GameObject();}}
namespace Solemn {
 sealed class ProductReveal {
  public bool active;public float elapsed;
  public void SlowFall(float dt){}
  public bool Step(float dt){if(active)elapsed+=dt;return false;}
  public void Stop(){active=false;}
 }
 class Registry{
  public const string Mug="artifact_officemug";
  public static bool UsesAnalysis=true;
  public static string OperatorPerk{get{return UsesAnalysis?"CanStudyArtifact":"CanArtOkay";}}
 }
 class Machine{
  internal ReelPose Wheel;
  public static int spawned,draws,shows,hides;
  public Machine(GameObject owner,Vector3 center){spawned++;}
  public static string key;public static int index; public static string cover;public void Draw(string s,int n,string panel=null){draws++;key=s;index=n;cover=panel;}
  public void Visible(bool b){if(b)shows++;else hides++;}
  public void Dispose(){}
 }
 class Fx{public static int created,steps;public Fx(KBatchedAnimController a){created++;}public void Hide(){}public void Step(KBatchedAnimController a,int n){steps++;}public void Dispose(){}}
 public class ComplexFabricatorWorkable:Workable{
  public float WorkTimeRemaining;public object attributeConverter;
  public virtual float GetWorkTime(){return 0;}
 }
 public class ComplexRecipe{public string id;public int amount;}
 class Recipes{
  public static string Output(ComplexRecipe r){return r.id;}
  public static bool Allowed(ComplexRecipe r){return Printer.Eligible(r.id);}
 }
 public class ComplexFabricator{}
 public partial class PrintQueue:ComplexFabricator{
  public static PrintQueue Shared=new PrintQueue();
  public Storage buildStorage=new Storage();
  public bool SafeBatch(Storage store){return true;}
  public Printer driver;
  public ComplexRecipe CurrentWorkingOrder;
  public ComplexRecipe recipe=new ComplexRecipe{id="artifact_test"};
  public float OrderProgress;
  public int dispatch,commits;
  public ComplexRecipe[] saved;
  public ComplexRecipe[] GetRecipes(){return saved??new[]{recipe};}
  public bool IsRecipeQueued(ComplexRecipe r){return r.amount!=0;}
  public void SetRecipeQueueCount(ComplexRecipe r,int n){r.amount=n;}
  public bool CanDispatch(){return CurrentWorkingOrder!=null&&driver.CanDispatch(recipe);}
  public void RefreshOperator(){if(CanDispatch())dispatch++;}
  public void Commit(){
   if(!IsRecipeQueued(recipe)||CurrentWorkingOrder==null)throw new Exception("No order");
   buildStorage.ConsumeIgnoringDisease(new Tag("cup"),2);commits++;recipe.amount--;driver.reveal.active=true;
   CurrentWorkingOrder=null;
   if(recipe.amount>0){CurrentWorkingOrder=recipe;buildStorage.cups=2;RefreshOperator();}
  }
 }
 public sealed partial class Printer{
  static void Require(bool b,string why){if(!b)throw new Exception(why);}
  void Advance(int n){for(int i=0;i<n;i++)Update();}
  Printer Reload(){
   var p=new Printer();
   foreach(var field in typeof(Printer).GetFields(System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance))
    if(field.IsDefined(typeof(KSerialization.SerializeAttribute),false))field.SetValue(p,field.GetValue(this));
   if(spawned)OnCleanUp();p.OnPrefabInit();p.OnSpawn();p.queue.driver=p;return p;
  }
  void Arrive(WorkerBase w){worker=w;OnStartWork(w);}
  void Leave(WorkerBase w){OnStopWork(w);worker=null;}
  static void Speed(int x){Time.timeScale=x;Time.deltaTime=x/60f;}
  static void SpeedCheck(int speed){
   Speed(speed);Time.deltaTime=speed/120f;GameObject.mockPower=new Operational();PrintQueue.Shared=new PrintQueue();
   var p=new Printer().Reload();var w=new WorkerBase();var q=p.queue;
   q.CurrentWorkingOrder=q.recipe;q.recipe.amount=1;q.buildStorage.cups=2;
   p.Advance(720/speed-1);Require(p.phase==Phase.Loading,"loading duration");p.Update();
   Require(p.phase==Phase.Ready&&p.GetWorkTime()==23.25f,"ready");
   p.Arrive(w);
   for(int i=1;i<=2790/speed;i++){
    p.Update();
    Require(Machine.key=="printer"&&(KBatchedAnimController.pose<360?(KBatchedAnimController.pose+1)/3:KBatchedAnimController.pose-240)==Machine.index,"sync "+speed+" "+i);
    if(i<2790/speed)Require(!p.OnWorkTick(w,.2f),"early completion");
   }
   Require(p.OnWorkTick(w,.2f),"work clock "+speed);p.OnCompleteWork(w);p.Leave(w);
   p.Advance(738/speed-1);Require(q.commits==0,"early product");p.Update();
   Require(q.commits==1&&p.reveal.active&&p.reveal.elapsed==0f,"product");
   Time.deltaTime=0;p.Update();Require(p.reveal.elapsed==0f,"pause");
   Time.deltaTime=speed/120f;p.power.hasPower=false;p.Update();
   Require(p.reveal.elapsed>0f,"coast through power cut");
   p.power.hasPower=true;p.Advance(594/speed-1);Require(p.phase==Phase.Empty,"reset");
   p.OnCmpDisable();Require(!p.reveal.active,"disable");
   p.reveal.active=true;p.OnCleanUp();Require(!p.reveal.active,"cleanup");
   Console.WriteLine(speed+"x: load 6s, operate 23.25s, product 29.40s, reset 34.35s (sim)");
  }
  static void CheckLocks(){
   DiscoveredResources.found=false;
   var o=PrinterOptions.Current;
   Require(o.RequireArtifact&&o.RequireKeepsake,"default locked");
   for(int i=0;i<4;i++){
    o.RequireArtifact=(i&1)!=0;o.RequireKeepsake=(i&2)!=0;
    Require(Eligible("artifact_test")&&!Eligible(Registry.Mug),"known and mug");
    Require(Eligible("artifact_other")==!o.RequireArtifact,"artifact toggle");
    Require(Eligible("keepsake_other")==!o.RequireKeepsake,"keepsake toggle");
    var q=new PrintQueue();var a=new ComplexRecipe{id="artifact_other",amount=3};
    var k=new ComplexRecipe{id="keepsake_other",amount=-1};
    q.recipe.amount=2;q.saved=new[]{a,k,q.recipe};
    Require(CountGuard.Prefix(q,k,0)&&CountGuard.Prefix(q,k,-1)==!o.RequireKeepsake,"direct or copy");
    Require(IncrementGuard.Prefix(q,a)==!o.RequireArtifact&&DecrementGuard.Prefix(q,k)==!o.RequireKeepsake,"both arrows");
    Require(DecrementGuard.Prefix(new ComplexFabricator(),k),"other buildings");
    q.RemoveLockedOrders();
    Require(a.amount==(o.RequireArtifact?0:3)&&k.amount==(o.RequireKeepsake?0:-1)&&q.recipe.amount==2,"saved queue");
   }
   DiscoveredResources.found=true;
   Console.WriteLine("Four option combinations, arrows, infinity, old queue and other buildings OK");
  }
  static void CheckBaseGame(){
   Registry.UsesAnalysis=false;
   ArtifactSelector.Instance=null;
   var resources=DiscoveredResources.Instance;
   DiscoveredResources.Instance=null;
   var q=new PrintQueue();
   q.recipe.amount=3;
   q.RemoveLockedOrders();
   Require(q.recipe.amount==3&&!Eligible("artifact_test"),"wait for discovery data");
   DiscoveredResources.Instance=resources;
   DiscoveredResources.found=false;
   q.RemoveLockedOrders();
   Require(q.recipe.amount==0&&!Eligible("artifact_test"),"remove locked orders without analysis");
   DiscoveredResources.found=true;
   Require(Eligible("artifact_test")&&Eligible("keepsake_test")&&!Eligible(Registry.Mug),"base discoveries");
   SpeedCheck(1);SpeedCheck(2);SpeedCheck(3);
   Registry.UsesAnalysis=true;
   Require(!Eligible("artifact_test"),"no discovery bypass in Spaced Out!");
   ArtifactSelector.Instance=new ArtifactSelector();
   Console.WriteLine("Base game without ArtifactSelector: save restore, locks and 1/2/3x complete orders OK");
  }
  static void CheckFlight(){
   foreach(int speed in new[]{1,2,3})for(int cut=571;cut<=653;cut++){
    Speed(speed);GameObject.mockPower=new Operational();PrintQueue.Shared=new PrintQueue();
    var p=new Printer{nativeQueue=true,product="artifact_test",phase=cut>=618?Phase.Reset:Phase.Finish,frame=cut}.Reload();
    var q=p.queue;q.recipe.amount=2;q.CurrentWorkingOrder=q.recipe;q.buildStorage.cups=2;
    p.power.hasPower=false; p.power.IsOperational=false; p.Advance(5);
    p=p.Reload();p.Advance(360);
    Require(!p.power.active&&Machine.cover=="power","live during outage");
    int at=cut>=572&&cut<652?652:cut, count=cut>=572&&cut<618?1:0;
    Require(p.frame==at&&q.commits==count&&Machine.index==at,"coast "+cut+" "+speed);
    p=p.Reload();p.power.hasPower=true;p.power.IsOperational=true;p.Advance((717-at)*3/speed+2);
    Require(q.commits==(cut<618?1:0),"duplicate after power "+cut);
   }
   Console.WriteLine("249 outage/reload/restore cases, launch and single release OK");
  }
  static void CheckIntro(){
   int runs=0;
   foreach(int speed in new[]{1,2,3})foreach(int hz in new[]{30,59,60,75,90,120,144,165,0}){
    GameObject.mockPower=new Operational();PrintQueue.Shared=new PrintQueue();
    var p=new Printer{nativeQueue=true,product="artifact_test",phase=Phase.Ready}.Reload();
    var w=new WorkerBase();var q=p.queue;
    q.CurrentWorkingOrder=q.recipe;q.recipe.amount=1;q.buildStorage.cups=2;
    p.Arrive(w);
    Require(p.workAnimPlayMode==KAnim.PlayMode.Paused,"independent loop");
    int last=0;double elapsed=0;bool cut=false;
    for(int i=1;elapsed<6.0;i++){
     var rate=hz==0?new[]{90,60,45,32,80,55,120}[i%7]:hz;
     Time.deltaTime=(float)speed/rate;elapsed+=Time.deltaTime;
     p.Update();p.OnWorkTick(w,.2f);
     double source=elapsed<4.5?elapsed*120/4.5:elapsed*20+30;
     Require(Math.Abs(p.frame-source)<.0002,"cadence or boundary");
     Require(Math.Abs(q.OrderProgress-elapsed/23.25)<.00001,"progress");
     int pose=KBatchedAnimController.pose;
     Require(pose>=last,"pose reversed");
     if(elapsed<4.5){
      Require(Math.Abs(source-pose/3.0)<.167,"pose jitter");
      Require(Math.Abs(Machine.index-pose/3.0)<.334,"hand drift");
      if(speed==3&&hz==60)Require(pose-last==4,"60Hz uneven");
     }else Require(pose==Machine.index+240,"tail pose");
     last=pose;
     if(!cut&&source>=97){
      cut=true;float saved=p.frame;int target=Machine.index;
      p.power.hasPower=false;p.Leave(w);p.Advance(40);p=p.Reload();p.Advance(10);
      Require(Machine.cover=="power"&&p.frame==saved&&Machine.index==target,"lost grip during outage");
      p.power.hasPower=true;p.Advance(10);
      Require(p.frame==saved&&Machine.index==target,"resumed before arrival");
      p.Arrive(w);Time.deltaTime=0;p.Update();
      Require(KBatchedAnimController.pose==pose&&Machine.index==target,"reset on rejoin");
     }
    }
    runs++;
   }
   Console.WriteLine(runs+" intro cadence, power interruption, reload, pause, operator return tests passed");
  }

  static void CheckCoast(){
   var camera=CameraController.Instance;
   foreach(int speed in new[]{1,2,3}){
    Speed(speed);GameObject.mockPower=new Operational();PrintQueue.Shared=new PrintQueue();
    camera.visible=true;BeginAudioRun();
    var p=new Printer{nativeQueue=true}.Reload();
    var w=new WorkerBase();var q=p.queue;
    q.CurrentWorkingOrder=q.recipe;q.recipe.amount=1;q.buildStorage.cups=2;
    p.Advance(360/speed+2);p.Arrive(w);p.Advance(600/speed);
    Require(p.frame==230&&!p.view.Wheel.Active,"baseline before coast");
    p.Leave(w);p.Advance(30/speed);
    var before=p.view.Wheel;
    Require(before.Advance>0&&before.Advance<3840&&before.Speed>0&&Machine.cover.StartsWith("away"),"operator coast");
    Speed(0);p.Advance(90);
    Require(p.view.Wheel.Same(before)&&p.frame==230,"pause must hold posture");
    Speed(speed);camera.visible=false;p.Advance(75/speed);camera.visible=true;p.Update();
    Require(p.view.Wheel.Advance==3840&&p.view.Wheel.Speed==0&&p.frame==230,"offscreen settle");
    p.Arrive(w);p.Advance(30/speed);
    Require(p.frame==240&&p.view.Wheel.Advance>0&&p.view.Wheel.Advance<3840&&p.view.Wheel.Speed>0,"soft start");
    p.power.hasPower=false;p.Advance(12/speed);
    Require(Machine.cover=="power"&&p.frame==240&&p.view.Wheel.Speed<85,"power re-interrupt");
    p.power.hasPower=true;p.Advance(96/speed);
    Require(!p.view.Wheel.Active&&p.frame==272&&q.commits==0,"resume without changing order "+speed+"x, f="+p.frame+" v="+p.view.Wheel.Speed+" d="+p.view.Wheel.Advance+" commits="+q.commits+" worker="+p.Staffed);
    p.OnCleanUp();
   }
   Console.WriteLine("Reel state integration passed at 1/2/3x: operator, pause, camera, interrupted start, power and resume.");
  }
  static void CheckView(){
   var camera=CameraController.Instance;
   foreach(int speed in new[]{1,2,3}){
    Speed(speed);GameObject.mockPower=new Operational();PrintQueue.Shared=new PrintQueue();
    Machine.spawned=Machine.draws=Machine.shows=Machine.hides=Fx.created=Fx.steps=0;
    camera.visible=false;BeginAudioRun();
    var p=new Printer{nativeQueue=true}.Reload();
    var q=p.queue;var w=new WorkerBase();
    q.CurrentWorkingOrder=q.recipe;q.recipe.amount=1;q.buildStorage.cups=2;
    p.Advance(360/speed+2);Require(p.phase==Phase.Ready&&q.dispatch==1,"hidden dispatch");
    p.Arrive(w);p.Advance(600/speed);
    Require(p.frame==230&&Machine.draws==0&&Machine.spawned==0&&Fx.created==0,"hidden allocation");
    Require(KFMOD.played.Count==0,"offscreen sound replay");
    Speed(0);camera.visible=true;p.Update();
    Require(Machine.draws==1&&Machine.index==230&&Fx.created==1&&Fx.steps==1,"paused return");
    Require(KBatchedAnimController.pose==470&&KFMOD.played.Count==0,"resume at actual pose");
    Speed(speed);camera.visible=false;p.Advance(90/speed);
    Require(Machine.hides==1&&Machine.draws==1&&Fx.steps==1&&p.frame==260,"camera exit");
    p.power.hasPower=false;p.Advance(30);camera.visible=true;p.Update();
    Require(Machine.cover=="power"&&Machine.index==260&&Machine.shows==1,"return during blackout");
    p.power.hasPower=true;
    ClusterManager.Instance=new ClusterManager{visible=false};p.Advance(30/speed);
    Require(p.frame==270&&Machine.index==260&&Machine.hides==2,"hidden world advances");
    ClusterManager.Instance=null;camera.visible=false;p.Advance(720/speed);
    Require(p.frame==495&&p.OnWorkTick(w,.2f),"offscreen operation end");
    p.OnCompleteWork(w);p.Leave(w);p.Advance((369+speed-1)/speed);
    Require(q.commits==1&&p.frame>=618&&p.frame<619&&Machine.draws==2,"offscreen produce once");
    p.Advance(300/speed);Require(q.commits==1&&p.phase==Phase.Empty,"offscreen reset");
    camera.visible=true;p.Update();
    Require(Machine.key=="idle"&&Machine.spawned==1&&Machine.shows==2,"back to idle");
    p.OnCleanUp();
   }
   Console.WriteLine("Three camera and world tests OK: lazy spawn, offscreen work, resume, outage and exact release");
  }
  public static void Main(){
   try{CheckCoast();CheckView();}catch(Exception ex){Console.WriteLine(ex.GetType().Name+" "+ex.Message);Environment.Exit(1);}
   try{TestSound();}catch(Exception ex){Console.WriteLine(ex.GetType().Name+" "+ex.Message);Environment.Exit(1);}CheckIntro();
   CheckFlight();
   CheckLocks();
   CheckBaseGame();
   SpeedCheck(1);SpeedCheck(2);SpeedCheck(3);
   Speed(3);GameObject.mockPower=new Operational();PrintQueue.Shared=new PrintQueue();
   var w=new WorkerBase();var p=new Printer();p.product="artifact_test";p=p.Reload();
   var q=p.queue;var r=q.recipe;p.Update();Require(r.amount==1,"legacy");
   Require(!Eligible(Registry.Mug)&&!Eligible("artifact_other")&&Eligible("keepsake_test"),"visibility");
   p.power.hasPower=false;p.Advance(900);Require(Machine.key=="idle"&&Machine.cover=="power","idle dark");
   p.power.hasPower=true;r.amount=2;q.CurrentWorkingOrder=r;q.buildStorage.cups=1;p.Advance(190);
   Require(q.dispatch==0&&p.phase==Phase.Empty&&Machine.cover==null,"single cup");
   q.buildStorage.cups=2;p.Advance(119);Require(!q.CanDispatch(),"early");
   p.Update();Require(q.dispatch==1,"ready");p.Advance(60);
   Require(Machine.key=="ready"&&Machine.index==0&&q.commits==0,"ready loop");
   p.power.IsOperational=false;p.Advance(1200);Require(Machine.cover=="power"&&Machine.key=="ready","cups retained");
   p.power.IsOperational=true;p.Arrive(w);p.Advance(42);p.Leave(w);p.Advance(600);
   Require(Machine.cover=="away2"&&p.frame==56,"no false rocket");
   p.Arrive(w);p.Advance(55);p.power.hasPower=false;p.Advance(500);
   Require(Machine.cover=="power"&&Machine.key=="printer"&&Machine.index==127&&p.frame==127,"tray jump");
   p.power.hasPower=true;p.Advance(83);p.Leave(w);p.Advance(3000);
   Require(Machine.cover=="away3"&&Machine.index==210&&p.frame==210&&!p.power.active,"worker absent");
   p.power.IsOperational=false;p.Advance(3000);
   Require(p.frame==210&&!p.power.active&&Machine.cover=="power"&&Machine.index==210,"blackout");
   p.power.IsOperational=true;p.Advance(1000);
   Require(Machine.cover=="away3"&&Machine.index==210&&p.frame==210,"reconnect unstaffed");
   p.Arrive(w);p.Advance(15);p.power.hasPower=false;p.Advance(50);p.Leave(w);
   p.interrupted=149;p=p.Reload();p.Advance(50);
   Require(Machine.cover=="power"&&Machine.index==225,"old save clamp");
   q.CurrentWorkingOrder=null;p.power.hasPower=true;p.Advance(60);
   q.CurrentWorkingOrder=r;p.Advance(60);Require(p.frame==225&&q.CanDispatch()&&Machine.cover=="away2","resume");
   p.Arrive(w);Speed(2);p.Advance(150);Speed(0);p.Advance(180);
   Require(p.frame==325,"pause");Speed(1);p.Advance(510);Require(p.OnWorkTick(w,.2f),"manual");
   p.OnCompleteWork(w);p.Leave(w);Speed(3);p.Advance(122);Require(Machine.index==617&&q.commits==0,"early release");
   p.power.hasPower=false;p.Advance(600);Require(q.commits==1&&Machine.cover=="power"&&p.frame==652,"autonomous blackout");
   p.power.hasPower=true;p=p.Reload();p.Update();Require(q.commits==1&&r.amount==1&&q.dispatch==1,"once");
   p=p.Reload();p.Advance(63);Require(!q.CanDispatch(),"reset gate");
   p.Advance(121);Require(q.dispatch==2&&q.CanDispatch(),"next");
   p.Arrive(w);p.Advance(100);p.Leave(w);r.amount=0;q.CurrentWorkingOrder=null;
   p.Advance(800);Require(q.commits==1&&p.phase==Phase.Empty&&!p.power.active,"cancel");
   Console.WriteLine("V118 power, absence, queued work, saves, cancellation and speed switching passed");
  }
 }
}




