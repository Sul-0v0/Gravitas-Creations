using System;
using System.Collections.Generic;
using UnityEngine;
namespace Solemn {
 internal sealed class PrinterSounds {
  sealed class Native {
   internal readonly string Path,Id;
   internal readonly float Gain;
   internal Native(string path,string guid,float level){Path=path;Id=guid;Gain=level;}
  }
  // Keep native fallback events only for the original machine contacts.
  static readonly Native[] backup={
   new Native("event:/Buildings/BuildCategories/09Furniture/EspressoMachine/EspressoMachine_cup_place","53bfa946-e853-4aaa-97a2-8b736df75e2f",0.93f),
   new Native("event:/Buildings/BuildCategories/07Refinement/MissileFabricator/MissileFabricator_lever_big","c7b2148c-cf6a-4259-8460-81072b49cc09",1.01f),
   new Native("event:/Buildings/BuildCategories/10Stations/GenericFabricator/GenericFabricator_button_press","99e7437b-53b9-4da5-9d7b-86b325af179a",0.91f),
   new Native("event:/Buildings/BuildCategories/07Refinement/RockRefinery/RockRefinery_hydraulics_up","8a841f3c-40a3-4363-9443-f5e80fcd9a03",1.13f),
   new Native("event:/Buildings/BuildCategories/07Refinement/ChemistryLab/ChemistryLab_platform_up","32afef04-44f6-4822-bf8a-efed51dcb2b6",0.64f),
   new Native("event:/Buildings/BuildCategories/10Stations/GenericFabricator/Hammer_strike_GenericFabricator","1a3bdf45-b37a-4f81-9d02-650a08f772bf",0.55f),
   new Native("event:/expansion1/expansion1_Buildings/MaterialResearchCenter/MaterialResearchCenter_ArmRotate","36e11e19-07fa-48ae-8249-f0eea143e8f0",0.58f),
   new Native("event:/Buildings/BuildCategories/07Refinement/MilkPress/MilkPress_button","37d84255-562f-41f5-988a-79a79b4b851a",0.075f),
   new Native("event:/Buildings/BuildCategories/xx_Discovered/VendingMachine/VendingMachine_button_in","452f94cb-7d21-4396-8356-be7734a81ecb",0.060f),
   new Native("event:/Buildings/BuildCategories/07Refinement/MissileFabricator/MissileFabricator_soldering","1e79c8d9-2ffc-4176-acb4-4e7c7bbacb44",0.86f),
   new Native("event:/expansion1/expansion1_Buildings/MaterialResearchCenter/MaterialResearchCenter_Solder","09a5460f-229f-43c7-8eb5-d870c1dfae73",0.76f),
   new Native("event:/Buildings/BuildCategories/07Refinement/RockRefinery/RockRefinery_hydraulics_dn","4aa9a00a-d911-4739-9c76-616a837ea3e0",0.91f),
   new Native("event:/Buildings/BuildCategories/Rocketry/MissileLauncher/MissileLauncher_Missile_ignite","c03250e8-9c7d-4a71-9df7-84f854c26005",0.78f),
   new Native("event:/Buildings/BuildCategories/04Food/Rehydrator/Rehydrator_bag_burst","f75363a1-07c4-488f-a393-6b02d2919f13",1.13f),
   new Native("event:/Buildings/BuildCategories/10Stations/GenericFabricator/GenericFabricator_panel_close","5e27a6a7-8a38-4ebd-a4b5-c05c596c4d31",1.07f),
   new Native("event:/Buildings/BuildCategories/07Refinement/MissileFabricator/MissileFabricator_missile_cap_close","f88b016b-92b5-4c34-ba19-694c607ba891",0.58f),
  };
  sealed class Cue {
   internal readonly int Frame,Backup;
   internal readonly string Track,Sample;
   internal readonly float Level,Pitch,Offset;
   internal static readonly HashSet<string> Warned=new HashSet<string>(),Reported=new HashSet<string>();
   internal Cue(int frame,string track,string name,float level,float pan,float pitch=1,int backupIndex=-1){
    Frame=frame;Track=track;Sample=name;Level=level;Offset=pan;Pitch=pitch;Backup=backupIndex;
   }
  }
  static readonly Cue[] cups={
   new Cue(28,"Cups","mugA",.054f,.19f,1,0),
   new Cue(38,"Cups","mugB",.058f,.24f,1,0)
  };
  static readonly Cue lever=new Cue(90,"Controls","lever",.093f,-.16f,1,1);
  static readonly Cue brake=new Cue(0,"Reel","brake",.026f,.32f);
  // Triggered by the individual product, independent of the machine timeline.
  static readonly Cue pop=new Cue(0,"Reveal","pop",.018f,0);
  internal void Pop(Vector3 pos){Play(pop,pos);}
  int leverAt,brakeAt;
  // The printed object narrows. These extrema are from the actual carriage
  // trajectory, including the short first stroke and the final tiny passes.
  static readonly int[] turn={210,222,234,250,266,282,297,313,329,344,360,376,392,408,424,439,455,470,485,495};
  static readonly float[] excursion={7.64f,13.23f,11.94f,12.17f,12.1f,12.13f,12.15f,12.01f,10.57f,8.39f,6.23f,4.95f,4.93f,4.42f,3.41f,2.48f,1.54f,.65f,.3f};
  static readonly Cue[][] sheets={Build(1),Build(2),Build(3)};
  // Overlap the tapered grains by 1/6 of their length. Rounding a whole
  // number of passes makes the release coincide with the source-frame end.
  static void Texture(List<Cue> sheet,int speed,string track,string stem,int variants,
                      int first,int last,float seconds,float gain,float pan){
   float duration=(last-first)/(20f*speed);
   int count=Math.Max(1,(int)Math.Round(duration/(seconds*5/6)-.2));
   float stride=(last-first)/(count+.2f);
   float pitch=seconds*5/6*20*speed/stride;
   int[] order={0,1,2,0,3,2,1,3,0,2,3,1};
   for(int i=0;i<count;i++){
    int frame=first+(int)Math.Round(i*stride);
    float u=(float)i/count;
    float strength=stem=="flow"?1f-.35f*u*u:stem=="coil"?1f-.50f*u:1f;
    float mod=1+.075f*(float)Math.Sin(3.7*i);
    int variant=variants==3?(i+i/4)%variants:order[i%order.Length];
    float rate=pitch;
    if(stem=="reel"&&frame>486){
     float coast=(frame-486)/81f;
     rate*=1-.39f*coast;
     strength*=1-.68f*coast;
    }
    int fallback=stem=="flow"?(i==1?9:i==count/2?10:-1):-1;
    sheet.Add(new Cue(frame,track,stem+variant,gain*strength*mod,pan,rate,fallback));
   }
  }
  static Cue[] Build(int speed){
   var s=new List<Cue>{
    new Cue(36,"Controls","screen",.034f,-.21f,1,2),
    new Cue(42,"Controls","wink",.046f,-.20f),
    new Cue(99,"Grate","shutter",.024f,.29f),
    new Cue(106,"Lift","piston0",.030f,0,1,3),
    new Cue(120,"Lift","piston1",.038f,.02f),
    new Cue(129,"Grate","heater",.045f,.31f),
    new Cue(130,"Reel","feed",.037f,.37f),
    new Cue(135,"Lift","piston2",.041f,0),
    new Cue(137,"Grate","glugA",.040f,.24f),
    new Cue(149,"Grate","glugB",.046f,.31f),
    new Cue(152,"Lift","seat",.054f,0,1,4),
    new Cue(181,"Controls","hammer",.066f,-.22f,1,5),
    new Cue(189,"Nozzle","prime",.048f,-.03f),
    new Cue(470,"Grate","cutoff",.029f,.27f),
    new Cue(495,"Nozzle","stretch",.033f,.04f),
    new Cue(497,"Carriage","headR"+speed,.026f,.11f,.73f),
    new Cue(515,"Nozzle","snip",.047f,.04f),
    new Cue(525,"Nozzle","drip",.034f,.03f),
    new Cue(530,"Lift","settle",.043f,0,1,11),
    new Cue(562,"Reel","pawl",.030f,.34f,1.18f),
    // Lift the short launch details more than the already strong burst.
    // The shorter dive samples have less energy, especially at 3x.
    new Cue(564,"Launch","cough",.073f,0),
    new Cue(572,"Launch","whoosh"+speed,.128f,0,1,12),
    new Cue(592,"Launch","fizzle",.091f,-.04f),
    new Cue(597,"Launch","oops",.089f,.025f),
    new Cue(604,"Launch","dive"+speed,speed==1?.060f:speed==2?.070f:.078f,.01f),
    new Cue(614,"Launch","bonk",.078f,0),
    new Cue(616,"Launch","burst",.116f,0,1,13),
    new Cue(657,"Reset","hatch",.051f,.04f,1,14),
    new Cue(674,"Grate","shutter",.027f,.29f,.82f),
    new Cue(682,"Reset","lock",.043f,.05f,1,15)
   };
   int[] key={0,2,1,4,3,1,2,4,0,3,2,1,0,4,1,3,0};
   // Trim the five contacts to a similar perceived weight and ease into
   // the sequence. Keep the original hit times, short tails and small pitch drift.
   float[] touch={.0250f,.0234f,.0210f,.0188f,.0187f};
   float[] accent={.93f,.90f,1.02f,.94f,1.05f,.91f,1.00f};
   for(int i=0;i<ButtonTap.Hits.Length;i++){
    s.Add(new Cue(ButtonTap.Hits[i],"Controls","tap"+key[i],touch[key[i]]*accent[i%accent.Length],
                  -.20f,1+.020f*(float)Math.Sin(i*4.13),7+i%2));
   }
   for(int j=0;j<excursion.Length;j++){
    float extent=excursion[j]/13.23f;
    float pitch=16f/(turn[j+1]-turn[j]);
    float z=(j%2==0?1:-1)*extent;
    s.Add(new Cue(turn[j],"Carriage","head"+(j%2==0?"R":"L")+speed,
                  .010f+.021f*(float)Math.Sqrt(extent),z*.14f,pitch,j==0||j==7?6:-1));
   }
   Texture(s,speed,"Reel","reel",3,137,567-21*speed,.96f,.020f,.33f);
   Texture(s,speed,"Grate","coil",3,145,477,.96f,.015f,.25f);
   Texture(s,speed,"Nozzle","flow",4,201,495,.64f,.031f,-.015f);
   s.Sort((a,b)=>a.Frame.CompareTo(b.Frame));
   return s.ToArray();
  }
  internal void Load(float from,float to,Vector3 pos){
   if(to<=from)return;
   foreach(var c in cups)if(from<c.Frame&&to>=c.Frame)Play(c,pos);
  }
  internal void Cross(float from,float to,Vector3 pos){
   if(to<=from||to<36||from>=683)return;
   int speed=Math.Max(1,Math.Min(3,(int)Math.Round(Time.timeScale)));
   // Pick this contact only once even if time scale changes during the pull.
   if(from<90||leverAt==0)leverAt=111-7*speed;
   if(from<leverAt&&to>=leverAt){Play(lever,pos);leverAt=-1;}
   // The flywheel starts coasting at 486. Commit its last bearing sound
   // once for this turn, so changing speed during coast cannot play it twice.
   if(from<486||brakeAt==0)brakeAt=567-22*speed;
   if(from<brakeAt&&to>=brakeAt){Play(brake,pos);brakeAt=-1;}
   bool tapped=false;
   foreach(var c in sheets[speed-1]){
    if(c.Frame>to)break;
    if(c.Frame<=from)continue;
    if(c.Sample.StartsWith("tap",StringComparison.Ordinal)){if(tapped)continue;tapped=true;}
    Play(c,pos);
   }
  }
  readonly PrinterAudio audio=new PrinterAudio(s=>Debug.Log(s),s=>Debug.LogWarning(s));
  Vector3 origin;
  internal void Attach(){
   try{audio.Attach(FMODUnity.RuntimeManager.StudioSystem);}
   catch(Exception e){if(Cue.Warned.Add("attach"))Debug.LogWarning("[Solemn118] "+e.Message);}
  }
  internal void Detach(){audio.Detach();}
  internal void Stop(){if(audio.Playing)audio.Tick(false,true);}
  internal void Update(){
   if(!audio.Playing)return;
   bool hidden=(ClusterManager.Instance!=null&&!ClusterManager.Instance.IsPositionInActiveWorld(origin))||
    (CameraController.Instance!=null&&!CameraController.Instance.IsVisiblePosExtended(origin));
   audio.Tick(Time.deltaTime<=0,hidden);
  }
  void Play(Cue cue,Vector3 pos){
   try{
    if(ClusterManager.Instance!=null&&!ClusterManager.Instance.IsPositionInActiveWorld(pos))return;
    pos.z=0;
    var camera=CameraController.Instance;
    if(camera!=null&&!camera.IsVisiblePosExtended(pos))return;
    float volume=Math.Max(0,Math.Min(150,PrinterOptions.Current.SoundPercent))*.01f;
    if(volume<=0)return;
    origin=pos;
    float pan=0,level=cue.Level*volume;
    var listener=SoundListenerController.Instance;
    if(listener!=null){
     Vector3 ear=listener.transform.position;
     float x=pos.x-ear.x,y=pos.y-ear.y,z=-ear.z;
     // Keep the machine legible through changes in zoom. Only screen
     // displacement affects its stereo position and gentle edge rolloff.
     float radius=Math.Max(8f,Math.Abs(z)*1.5f);
     pan=Math.Max(-.76f,Math.Min(.76f,x/radius));
     double offset=Math.Sqrt(x*x+y*y)/radius;
     level*=(float)Math.Max(.48,1-.32*offset*offset);
     double dist=Math.Sqrt(x*x+y*y+z*z);
     if(dist>2.5){
      float f=(float)(2.5/dist);
      pos=new Vector3(ear.x+x*f,ear.y+y*f,ear.z+z*f);
     }
    }
    // A save can spawn the component before the Studio banks are ready.
    if(!audio.Ready)Attach();
    pan+=cue.Offset*(1-Math.Abs(pan));
    if(audio.PlayTrack(cue.Sample,level,cue.Pitch,pan,cue.Track))return;
    if(cue.Backup<0)return;
    // The material research station's fallback events only exist in Spaced Out!
    int index=cue.Backup;
    if(!Registry.UsesAnalysis){
     if(index==6)index=3;
     if(index==10)index=9;
    }
    var native=backup[index];
    if(Cue.Warned.Add("native"))Debug.LogWarning("[Solemn118] Buildings bus unavailable, using V101 native fallback");
    var reference=new FMODUnity.EventReference{Guid=FMOD.GUID.Parse(native.Id)};
    var voice=KFMOD.BeginOneShot(reference,pos,native.Gain*volume);
    if(!voice.isValid())voice=KFMOD.BeginOneShot(native.Path,pos,native.Gain*volume);
    if(!voice.isValid())throw new InvalidOperationException("no event instance");
    FMOD.RESULT result;
    try{
     // BeginOneShot has already applied ONI's SpeedOneShotUpdater. The
     // printer clock handles time scaling. Keep the authored sound mix on
     // this instance only, leaving spatialization and user buses intact.
     var speedResult=voice.setParameterByName("Speed",1f,true);
     if(speedResult!=FMOD.RESULT.OK&&Cue.Warned.Add("speed:"+native.Id))
      Debug.LogWarning("[Solemn118] "+native.Path+" Speed: "+speedResult);
     result=voice.start();
    }finally{voice.release();}
    if(result!=FMOD.RESULT.OK)throw new InvalidOperationException(result.ToString());
    if(Cue.Reported.Add(native.Id)){
     Debug.Log("[Solemn118] fallback started "+native.Path+" gain="+native.Gain+" pos="+pos);
    }
   }catch(Exception e){
    if(Cue.Warned.Add(cue.Sample))Debug.LogWarning("[Solemn118] "+cue.Sample+" "+e.Message);
   }
  }
 }
}


