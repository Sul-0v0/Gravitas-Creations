using System;
using KSerialization;
using UnityEngine;
namespace Solemn {
 [SerializationConfig(MemberSerialization.OptIn)]
 public sealed class Printer:ComplexFabricatorWorkable,ISim33ms {
  // Saved positions and machine effects always use the original source frames.
  // 90 simulation ticks cover the first 120 source frames. All later deltas
  // are 1:1, including the remainder of a step that crosses the boundary.
  const int PullEnd=120, IntroTicks=90, WorkEnd=495, Samples=3;
  internal const int PoseCount=WorkEnd+PullEnd*(Samples-1);
  internal const float Fps=20f,WorkSeconds=(WorkEnd-PullEnd+IntroTicks)/Fps;
  float WorkElapsed(){
   return (frame<PullEnd?frame*IntroTicks/PullEnd:frame-PullEnd+IntroTicks)/Fps;
  }
  int PoseIndex(){
   return frame<PullEnd?(int)(frame*Samples+.5f):Math.Min(WorkEnd-1,(int)frame)+PoseCount-WorkEnd;
  }
  int OperatingFrame(){
   return frame<PullEnd?(PoseIndex()+Samples/2)/Samples:Math.Min(WorkEnd-1,(int)frame);
  }

  // The rocket ignites on 572, hits on 614, then the flash peaks at 616.
  // Frame 652 is the last stationary bed frame before powered reset.
  internal const int Ignition=572, ReleaseFrame=618, ResetStart=652;
  enum Phase { Empty,Loading,Ready,Operating,Finish,Reset }
  [Serialize] string product="";
  [Serialize] Phase phase;
  [Serialize] float frame;
  [Serialize] int awayFace;
  [Serialize] float interrupted;
  static readonly Tag Cup=new Tag(Registry.Mug);
  static readonly HashedString Clip=new HashedString("keepsake_v85");
  Storage bin;
  Operational power;
  PrintQueue queue;
  internal readonly ProductReveal reveal=new ProductReveal();
  [Serialize] bool nativeQueue;
  Machine view;
  KBatchedAnimController actor;
  Fx fx;
  WorkerBase operatorRef;
  bool Staffed {get{return actor!=null&&operatorRef!=null&&worker==operatorRef;}}
  bool Powered {get{return power.IsOperational&&power.GetFlag(EnergyConsumer.PoweredFlag);}}
  Vector3 center;
  bool running,spawned;
  float idleTime,readyTime;
  int idleIndex;
  static readonly string[] faces={"idle","happy","idle","curious","idle","wink","idle","sleepy"};
  internal static bool Eligible(string id){
   if(string.IsNullOrEmpty(id)||id==Registry.Mug)return false;
   var tag=new Tag(id);
   if(Assets.TryGetPrefab(tag)==null)return false;
   if(id.StartsWith("keepsake_",StringComparison.Ordinal))
    return !PrinterOptions.Current.RequireKeepsake||Discovered(tag);
   if(!id.StartsWith("artifact_",StringComparison.Ordinal))return false;
   if(!PrinterOptions.Current.RequireArtifact)return true;
   if(!Registry.UsesAnalysis)return Discovered(tag);
   return ArtifactSelector.Instance!=null&&ArtifactSelector.Instance.GetAnalyzedArtifactIDs().Contains(id);
  }
  static bool Discovered(Tag tag){
   return DiscoveredResources.Instance!=null&&DiscoveredResources.Instance.IsDiscovered(tag);
  }
  protected override void OnPrefabInit(){
   base.OnPrefabInit();
   requiredSkillPerk=Registry.OperatorPerk;
   workerStatusItem=Db.Get().DuplicantStatusItems.Processing;
   overrideAnims=new[]{Assets.GetAnim("anim_interacts_fabricator_generic_kanim")};
   workAnims=new[]{Clip};workAnimPlayMode=KAnim.PlayMode.Paused;
   lightEfficiencyBonus=false;
   synchronizeAnims=false;
   showProgressBar=false;
   attributeConverter=null;
  }
  // Worker stands 1.5 cells to the left of the building centre. StandardWorker
  // adds this offset on entry and subtracts it on every exit path.
  public override Vector3 GetWorkOffset(){return new Vector3(1.5f-1.0685f,0,0);}
  public override float GetEfficiencyMultiplier(WorkerBase w){return 1f;}
  public override HashedString[] GetWorkPstAnims(WorkerBase w,bool success){return null;}
  protected override void OnSpawn(){
   base.OnSpawn();
   power=GetComponent<Operational>();queue=GetComponent<PrintQueue>();bin=queue.buildStorage;
   SetOffsets(new[]{new CellOffset(-1,0)});
   var ext=GetComponent<Building>().GetExtents();
   center=new Vector3(ext.x+2f,ext.y+1.52f,Grid.GetLayerZ(Grid.SceneLayer.BuildingFront));
   audioTrack.Attach();

   if(interrupted!=0)interrupted=0; // Legacy stop timer is ignored in frame-based pauses.
   spawned=true;
   Draw();
  }
  protected override void OnCmpDisable(){
   reveal.Stop();
   base.OnCmpDisable();
  }
  protected override void OnCleanUp(){
   spawned=false;
   reveal.Stop();
   audioTrack.Detach();

   Detach();
   if(view!=null)view.Dispose();
   base.OnCleanUp();
  }
  public override float GetWorkTime(){return WorkSeconds;}
  internal bool Automatic {get{return phase==Phase.Finish||phase==Phase.Reset;}}
  internal bool CanDispatch(ComplexRecipe r){
   return spawned&&(phase==Phase.Ready||phase==Phase.Operating)&&product==Recipes.Output(r)&&Full;
  }
  bool Full {get{return bin!=null&&bin.GetAmountAvailable(Cup)>=2f&&queue.SafeBatch(bin);}}
  internal void ReturnBatch(){audioTrack.Stop();ClearOrder();}
  void Active(bool on){
   if(power!=null&&running!=on){power.SetActive(on);running=on;}
  }
  // V89 stored a single selected product. Recover it once on an old save.
  void Migrate(){
   nativeQueue=true;
   if(string.IsNullOrEmpty(product))return;
   foreach(var r in queue.GetRecipes()){
    if(Recipes.Output(r)!=product||!Recipes.Allowed(r))continue;
    if(!queue.IsRecipeQueued(r))queue.SetRecipeQueueCount(r,1);
    return;
   }
   ClearOrder();
  }
  void ClearOrder(){
   Active(false);phase=Phase.Empty;product="";frame=interrupted=0;fraction=0;
   idleTime=0;idleIndex=0;
  }
  // StandardWorker binds the private clip. Only Draw sets its time, so
  // the native animation update cannot advance or wrap it a second time.
  protected override void OnStartWork(WorkerBase w){
   if(!queue.CanDispatch()||!Powered)return;
   Detach();
   operatorRef=w;
   phase=Phase.Operating;
   actor=w.GetComponent<KBatchedAnimController>();
   interrupted=0;
   Active(true);
  }
  void Detach(){

   actor=null;operatorRef=null;
   if(fx!=null){fx.Dispose();fx=null;}
  }
  protected override void OnStopWork(WorkerBase w){
   Detach();
   if(phase==Phase.Operating){
    audioTrack.Stop();
    Active(false);awayFace=awayFace==2?3:2;
   }
   base.OnStopWork(w);
  }
  protected override bool OnWorkTick(WorkerBase w,float dt){
   // Completion follows the same simulation clock as the machine.
   float elapsed=WorkElapsed();
   WorkTimeRemaining=Math.Max(.05f,WorkSeconds-elapsed);
   queue.OrderProgress=Mathf.Clamp01(elapsed/WorkSeconds);
   return phase==Phase.Operating&&Staffed&&Powered&&Full&&frame>=495;
  }
  protected override void OnCompleteWork(WorkerBase w){
   if(phase!=Phase.Operating||frame<495||!Powered||!Full)return;
   phase=Phase.Finish;frame=495;Active(true);
  }
  void Produce(){
   var r=queue.CurrentWorkingOrder;
   if(r==null||!Full||!queue.IsRecipeQueued(r)||!Recipes.Allowed(r))return;
   // Switch first: native completion may immediately prepare the next order.
   phase=Phase.Reset;product="";
   queue.Commit();
  }
  bool SyncOrder(){
   if(phase==Phase.Reset)return true;
   var r=queue.CurrentWorkingOrder;
   if(r==null){
    // On load vanilla restores the queue before staging the two mugs.
    if(phase!=Phase.Empty){
     foreach(var pending in queue.GetRecipes())
      if(Recipes.Output(pending)==product&&queue.IsRecipeQueued(pending))return false;
     ClearOrder();
    }
    return false;
   }
   string id=Recipes.Output(r);
   if(!queue.IsRecipeQueued(r)||!Full||!Recipes.Allowed(r))return false;
   if(id!=product||phase==Phase.Empty){
    product=id;phase=Phase.Loading;frame=interrupted=0;fraction=0;
   }
   return true;
  }
  // Keep the saved position in source frames. Accumulate subframes in double
  // precision so 60 updates of 1/3 frame and 20 updates of one frame agree.
  double fraction;
  readonly PrinterSounds audioTrack=new PrinterSounds();
  void AdvanceFrame(float df){
   float before=frame;
   double exact=frame+fraction;
   if(phase==Phase.Operating&&exact<PullEnd){
    double left=(PullEnd-exact)*IntroTicks/PullEnd;
    exact=df>=left?PullEnd+(df-left):exact+(double)df*PullEnd/IntroTicks;
   }else exact+=df;
   frame=(float)exact;
   fraction=exact-frame;
   if(phase==Phase.Loading)audioTrack.Load(before,frame,center);
   else{
    // Audio follows the same limits as the motion even on a long update.
    float limit=phase==Phase.Operating?WorkEnd:(!Powered?ResetStart:717);
    audioTrack.Cross(before,Math.Min(frame,limit),center);
   }
  }
  void AdvanceLaunch(float df,bool coast){
   AdvanceFrame(df);
   if(coast&&frame>=ResetStart){frame=ResetStart;fraction=0;}
   if(phase==Phase.Finish&&frame>=ReleaseFrame)Produce();
  }
  void ISim33ms.Sim33ms(float dt){reveal.SlowFall(dt);}
  void Update(){
   if(!spawned)return;
   audioTrack.Update();
   if(Time.deltaTime<=0){Draw();return;}
   if(reveal.Step(Time.deltaTime))audioTrack.Pop(center);
   if(!nativeQueue)Migrate();
   float df=Time.deltaTime*Fps;
   bool ordered=SyncOrder();
   if(!Powered){
    Active(false);
    // The detached rocket and its debris have their own momentum. Never
    // start a launch or run the reset motor from a powerless state.
    if(ordered&&Automatic&&frame>=Ignition&&frame<ResetStart&&!power.GetFlag(EnergyConsumer.PoweredFlag))
     AdvanceLaunch(df,true);
    else audioTrack.Stop();
    Draw();return;
   }
   if(!ordered){
    Active(false);
    if(phase==Phase.Empty){
     idleTime+=df;
     if(idleTime>=160){idleTime=0;idleIndex=(idleIndex+1)%faces.Length;}
    }
    Draw();return;
   }
   switch(phase){
    case Phase.Loading:
     AdvanceFrame(df);
     if(frame>=120){phase=Phase.Ready;frame=readyTime=0;fraction=0;queue.RefreshOperator();}
     break;
    case Phase.Ready:readyTime=(readyTime+df)%60f;break;
    case Phase.Operating:
     if(Staffed){
      interrupted=0;Active(true);AdvanceFrame(df);
      if(frame>=495){frame=495;fraction=0;}
     }else Active(false);
     break;
    case Phase.Finish:
     Active(true);AdvanceLaunch(df,false);
     break;
    case Phase.Reset:
     Active(true);AdvanceFrame(df);
     if(frame>=717)ClearOrder();
     break;
   }
   Draw();
  }
  bool hidden;
  ReelMotion reel;
  void Draw(){
   // Keep the wheel clock advancing when culled. Never advance a work frame
   // from the wheel, including during a power cut or operator break.
   bool busy=phase==Phase.Operating;
   int reelFrame=busy?OperatingFrame():(Automatic?(int)frame:-1);
   ReelPose wheel=reel.Tick(reelFrame,!Powered||(busy&&!Staffed),Time.deltaTime);
   // The simulation, order, power and sound clocks have already advanced.
   // ONI pads the active view by eight cells, including the whole 4x3 rig.
   var camera=CameraController.Instance;
   if((ClusterManager.Instance!=null&&!ClusterManager.Instance.IsPositionInActiveWorld(center))||
      (camera!=null&&!camera.IsVisiblePosExtended(center))){
    if(!hidden){
     if(view!=null)view.Visible(false);
     if(fx!=null)fx.Hide();
     hidden=true;
    }
    return;
   }
   if(view==null)view=new Machine(gameObject,center);
   else if(hidden)view.Visible(true);
   view.Wheel=wheel;
   hidden=false;
   bool dark=!Powered;
   if(fx!=null&&(dark||!Staffed))fx.Hide();
   if(phase==Phase.Operating&&(dark||!Staffed)){
    string stop=dark?"power":(awayFace==3?"away3":"away2");
    view.Draw("printer",OperatingFrame(),stop);
    return;
   }
   string panel=dark?"power":null;
   if(phase==Phase.Empty){view.Draw(dark?"idle":faces[idleIndex],dark?0:(int)idleTime,panel);return;}
   if(phase==Phase.Loading){view.Draw("load",(int)frame,panel);return;}
   if(phase==Phase.Ready){view.Draw("ready",dark?0:(int)readyTime,panel);return;}
   int n=phase==Phase.Operating?OperatingFrame():(int)frame;
   view.Draw("printer",n,panel);
   if(dark||phase!=Phase.Operating||!Staffed)return;
   var a=actor.GetAnim(Clip);
   if(a==null||actor.GetCurrentAnim()!=a)return;
   actor.FlipX=false;

   actor.SetPositionPercent((PoseIndex()+.1f)/PoseCount);
   actor.UpdateAnim(0f);
   if(fx==null)fx=new Fx(actor);
   fx.Step(actor,n);
  }
 }
}
