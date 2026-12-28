using System;
using System.Collections.Generic;
using UnityEngine;
public static class Debug{
 public static int warnings,success;
 public static string lastWarning="";public static void LogWarning(string m){lastWarning=m;warnings++;}
 public static void Log(string m){success++;}
}
public class CameraController{
 public static CameraController Instance=new CameraController();
 public bool visible=true;
 public bool IsVisiblePosExtended(Vector3 p){return visible;}
}
public class SoundListenerController{
 public static SoundListenerController Instance=new SoundListenerController();
 public SoundListenerController transform{get{return this;}}
 public Vector3 position=new Vector3(1,2,-13);
}
namespace FMOD{
 public enum RESULT{OK,ERR}
 public struct GUID{
  public string id;
  public static GUID Parse(string id){return new GUID{id=new Guid(id).ToString()};}
 }
}
namespace FMODUnity{
 public struct EventReference{public FMOD.GUID Guid;}
 public static class RuntimeManager{public static object StudioSystem;}
}
public static class KFMOD{
 public static List<string> played=new List<string>();
 public static int releases,fallback; public static float now; public static List<float> stamps=new List<float>(),gains=new List<float>();
 public static bool invalid,error;
 public static string[] catalog=System.IO.File.ReadAllText("tests/bank.txt").Split('\n');
 public struct Voice{
  public string path; public float speed; public int sets;
  public bool isValid(){return path!=null;}
  public FMOD.RESULT setParameterByName(string name,float value,bool now){
   if(name!="Speed"||value!=1f||!now||sets!=0||speed!=Time.timeScale)throw new Exception("Speed override");
   sets++;speed=value;return FMOD.RESULT.OK;
  }
  public FMOD.RESULT start(){if(sets!=1||speed!=1f)throw new Exception("missing Speed override");if(error)return FMOD.RESULT.ERR;played.Add(path);return FMOD.RESULT.OK;}
  public void release(){releases++;}
 }
 public static Voice BeginOneShot(FMODUnity.EventReference cue,Vector3 p,float gain){
  var ear=SoundListenerController.Instance.position;
  double dist=Math.Sqrt(Math.Pow(p.x-ear.x,2)+Math.Pow(p.y-ear.y,2)+Math.Pow(p.z-ear.z,2));
  if(dist>2.501||gain<=0||gain>1.35f)throw new Exception("bad attenuation");
  if(invalid)return new Voice(); stamps.Add(now);gains.Add(gain);
  var line=Array.Find(catalog,s=>s.StartsWith(cue.Guid.id+" "));
  return new Voice{speed=Time.timeScale,path=line.Trim().Split(' ')[4]};
 }
 public static Voice BeginOneShot(string path,Vector3 p,float gain){
  fallback++;
  return new Voice{speed=Time.timeScale,path=path};
 }
}
namespace Solemn{
 // Record the schedule from the printer itself. The FMOD test consumes these
 // exact samples, gains and pitches using the compiled mod's PrinterAudio.
 class PrinterAudio{
  public static readonly string[] Tracks={"Cups","Controls","Lift","Reel","Grate","Carriage","Nozzle","Launch","Reset"};
  public sealed class Hit{
   public string sample,track;
   public float at,gain,pitch,pan;
   public double until;
   public int frame;
   public bool load;
   public string Row(){
    return string.Format(System.Globalization.CultureInfo.InvariantCulture,
     "{0:F4} {1} {2:0.#######} {3:0.#######} {4:0.#######} {5}",at,sample,gain,pitch,pan,track);
   }
  }
  public static readonly List<Hit> hits=new List<Hit>();
  static readonly Dictionary<string,double> lengths=new Dictionary<string,double>();
  public static bool fail,paused,loading;
  public static int frame;
  public static string bad;
  public bool Playing{get{return true;}}
  public bool Ready{get{return true;}}
  public PrinterAudio(Action<string> log,Action<string> warn){}
  public void Attach(object s){}
  public void Detach(){}
  public void Tick(bool pause,bool stop){paused=pause&&!stop;}
  public bool Play(string sample,float gain,float pitch,float pan){return PlayTrack(sample,gain,pitch,pan,"Controls");}
  public bool PlayTrack(string sample,float gain,float pitch,float pan,string track){
   if(fail)return false;
   double duration;
   if(!lengths.TryGetValue(sample,out duration)){
    var wav=new System.IO.FileInfo("audio/"+sample+".wav");
    if(!wav.Exists||wav.Length<=44){bad="Missing audio: "+sample;throw new Exception(bad);}
    duration=(wav.Length-44)/96000.0;
    lengths[sample]=duration;
   }
   if((Array.IndexOf(Tracks,track)<0&&track!="Reveal")||!(gain>0&&gain<=.2f&&pitch>=.5f&&pitch<=2f&&Math.Abs(pan)<=1f)){
    bad="Invalid cue: "+sample+"/"+track+" gain="+gain+" pitch="+pitch+" pan="+pan;
    throw new Exception(bad);
   }
   hits.Add(new Hit{sample=sample,track=track,at=KFMOD.now,until=KFMOD.now+duration/pitch,
      gain=gain,pitch=pitch,pan=pan,frame=frame,load=loading});
   KFMOD.played.Add(sample);KFMOD.stamps.Add(KFMOD.now);KFMOD.gains.Add(gain);
   return true;
  }
 }
 public sealed partial class Printer{
  static void BeginAudioRun(){
   PrinterAudio.hits.Clear();PrinterAudio.bad=null;
   KFMOD.played.Clear();KFMOD.stamps.Clear();KFMOD.gains.Clear();
   KFMOD.releases=0;KFMOD.fallback=0;
  }
  static bool IsTap(PrinterAudio.Hit h){return h.sample.StartsWith("tap",StringComparison.Ordinal);}
  static int HowMany(string name){return PrinterAudio.hits.FindAll(h=>h.sample==name).Count;}
  static void ExpectAt(string name,bool load,int frame,int speed){
   var events=PrinterAudio.hits.FindAll(h=>h.sample==name);
   Require(events.Count==1 && events[0].load==load && events[0].frame==frame,
      name+" expected once at "+frame+" ("+speed+"x), got "+events.Count+" at "+string.Join(",",events.ConvertAll(h=>h.frame.ToString()).ToArray()));
  }
  static void RunAudioFrames(PrinterSounds snd,Vector3 coord,int speed){
   Speed(speed);snd.Attach();
   for(int stage=0;stage<2;stage++){
    bool load=stage==0;
    PrinterAudio.loading=load;
    for(int n=1;n<=(load?120:717);n++){
     PrinterAudio.frame=n;
     KFMOD.now=.1f+(load?n:120+(n<=120?.75f*n:n-30))/20f/speed;
     if(load)snd.Load(n-1,n,coord);else snd.Cross(n-1,n,coord);
     int before=KFMOD.played.Count;
     if(load)snd.Load(n,n,coord);else snd.Cross(n,n,coord);
     Require(before==KFMOD.played.Count,"zero delta retriggered "+n);
    }
   }
   snd.Detach();
   Require(PrinterAudio.bad==null,PrinterAudio.bad);
  }
  static List<PrinterAudio.Hit> RecordScore(int speed,Vector3 coord){
   BeginAudioRun();
   RunAudioFrames(new PrinterSounds(),coord,speed);
   var hits=PrinterAudio.hits;
   Require(hits.Count==KFMOD.played.Count&&KFMOD.releases==0&&Debug.warnings==0&&KFMOD.fallback==0,
      "unexpected fallback in PCM schedule "+speed+"x "+Debug.lastWarning);
   ExpectAt("mugA",true,28,speed);ExpectAt("mugB",true,38,speed);
   ExpectAt("lever",false,111-7*speed,speed);
   ExpectAt("burst",false,616,speed);
   Require(hits.FindAll(h=>h.track=="Launch").Count==7,"original rocket sequence");
   Require(HowMany("hammer")==1,"hammer once");
   var taps=hits.FindAll(IsTap);
   Require(taps.Count==17&&taps.Count==ButtonTap.Hits.Length,"17 light button contacts "+speed+"x");
   for(int i=0;i<taps.Count;i++)Require(!taps[i].load&&taps[i].frame==ButtonTap.Hits[i],"light press out of sync at "+taps[i].frame);
   foreach(string t in PrinterAudio.Tracks)Require(hits.Exists(h=>h.track==t),"missing track "+t+" at "+speed+"x");
   // Two different tracks must play concurrently. A staggered start can
   // also overlap an earlier sound, so count the active PCM spans.
   int peakTracks=0;
   var rows=new List<string>();
   foreach(var hit in hits){
    var voices=new HashSet<string>();
    foreach(var h in hits)if(h.at<=hit.at&&h.until>hit.at)voices.Add(h.track);
    peakTracks=Math.Max(peakTracks,voices.Count);
    rows.Add(hit.Row());
   }
   if(speed==3)Require(peakTracks>1,"no cross-track overlap at 3x");
   rows.Add((KFMOD.now+.2f).ToString("F4",System.Globalization.CultureInfo.InvariantCulture));
   System.IO.File.WriteAllLines("tests/mix"+speed+".score",rows);
   Console.WriteLine("V118 "+speed+"x: "+hits.Count+" events, "+PrinterAudio.Tracks.Length+" tracks, max "+peakTracks+" overlapping tracks");
   return new List<PrinterAudio.Hit>(hits);
  }
  static void CheckSoundPhase(List<PrinterAudio.Hit> reference,bool loading,int until,string stage){
   Require(PrinterAudio.bad==null,PrinterAudio.bad);
   // Compare the actual (track, sample) counts with this speed's live
   // one-frame selector. A low frame rate can combine neighbouring frames.
   var remaining=new Dictionary<string,int>();
   foreach(var h in reference){
    if(!h.load&&(loading||h.frame>until))continue;
    string k=h.track+"/"+h.sample;
    if(!remaining.ContainsKey(k))remaining[k]=0;
    remaining[k]++;
   }
   foreach(var h in PrinterAudio.hits){
    string k=h.track+"/"+h.sample;
    Require(remaining.ContainsKey(k)&&remaining[k]>0,stage+" replay/early cue "+k);
    remaining[k]--;
   }
   foreach(var pair in remaining)Require(pair.Value==0,stage+" missed "+pair.Key);
  }
  static void TestSound(){
   var coord=new Vector3(1,2,-33);
   var scores=new Dictionary<int,List<PrinterAudio.Hit>>();
   foreach(int speed in new[]{1,2,3})scores[speed]=RecordScore(speed,coord);
   // Record the cue from the same runtime path. The trajectory test supplies
   // the time for its reference object, not a fixed machine-frame estimate.
   BeginAudioRun();var productSound=new PrinterSounds();productSound.Attach();
   productSound.Pop(coord);
   Require(HowMany("pop")==1&&PrinterAudio.hits[0].track=="Reveal","landing pop");
   System.IO.File.WriteAllText("tests/pop.cue",PrinterAudio.hits[0].Row());
   BeginAudioRun();CameraController.Instance.visible=false;productSound.Pop(coord);
   CameraController.Instance.visible=true;PrinterOptions.Current.SoundPercent=0;productSound.Pop(coord);
   PrinterOptions.Current.SoundPercent=100;productSound.Detach();
   Require(PrinterAudio.hits.Count==0,"pop should respect visibility and mute");
   var a=new PrinterSounds();var b=new PrinterSounds();
   a.Attach();b.Attach();BeginAudioRun();
   Speed(1);a.Cross(89,90,coord);Speed(3);b.Cross(89,90,coord);
   Require(HowMany("lever")==1,"independent lever timing");
   a.Cross(90,103,coord);Speed(1);b.Cross(90,104,coord);
   Require(HowMany("lever")==1,"shift down replay");
   Speed(3);a.Cross(103,105,coord);a.Cross(105,105,coord);
   Require(HowMany("lever")==2,"shift up missed lever");
   BeginAudioRun();a.Cross(485,486,coord);a.Cross(486,502,coord);
   Speed(1);a.Cross(502,564,coord);
   Require(HowMany("brake")==1&&HowMany("pawl")==1,"duplicate brake on speed change");
   BeginAudioRun();b.Cross(485,486,coord);b.Cross(486,524,coord);
   Speed(3);b.Cross(524,567,coord);
   Require(HowMany("brake")==1&&HowMany("pawl")==1,"missing brake on speed change");
   BeginAudioRun();a.Cross(614,618,coord);Speed(1);a.Cross(618,627,coord);
   Speed(2);a.Cross(627,652,coord);
   Require(HowMany("burst")==1&&PrinterAudio.hits.Count==1,"original burst only at speed change");
   BeginAudioRun();a.Cross(213,270,coord);
   Require(PrinterAudio.hits.FindAll(IsTap).Count==1,"coalesce delayed light presses");
   Speed(0);a.Update();Require(PrinterAudio.paused,"pause");
   Speed(1);a.Update();Require(!PrinterAudio.paused,"resume");
   a.Stop();a.Detach();b.Detach();
   BeginAudioRun();ClusterManager.Instance=new ClusterManager{visible=false};
   RunAudioFrames(new PrinterSounds(),coord,3);Require(KFMOD.played.Count==0,"wrong world");
   ClusterManager.Instance=null;CameraController.Instance.visible=false;
   RunAudioFrames(new PrinterSounds(),coord,3);Require(KFMOD.played.Count==0,"offscreen");
   CameraController.Instance.visible=true;PrinterOptions.Current.SoundPercent=0;
   RunAudioFrames(new PrinterSounds(),coord,3);Require(KFMOD.played.Count==0,"muted printer");
   PrinterOptions.Current.SoundPercent=100;
   // Native events remain only on selected actions. Derive the expected
   // set from the GUID pass rather than requiring a fallback per layer.
   BeginAudioRun();PrinterAudio.fail=true;
   RunAudioFrames(new PrinterSounds(),coord,1);
   string[] native=KFMOD.played.ToArray();
   Require(native.Length>0&&native.Length<=scores[1].Count&&KFMOD.releases==native.Length,"native fallback count/release");
   Registry.UsesAnalysis=false;
   BeginAudioRun();RunAudioFrames(new PrinterSounds(),coord,1);
   Require(KFMOD.played.Count==native.Length&&!KFMOD.played.Exists(s=>s.Contains("/expansion1/")),"base game fallback");
   Registry.UsesAnalysis=true;
   BeginAudioRun();KFMOD.invalid=true;
   RunAudioFrames(new PrinterSounds(),coord,1);
   Require(KFMOD.played.Count==native.Length&&KFMOD.fallback==native.Length&&KFMOD.releases==native.Length,"path fallback");
   for(int i=0;i<native.Length;i++)Require(native[i]==KFMOD.played[i],"GUID/path mismatch in "+native[i]);
   BeginAudioRun();KFMOD.invalid=false;KFMOD.error=true;
   RunAudioFrames(new PrinterSounds(),coord,1);
   int firstWarnings=Debug.warnings;
   RunAudioFrames(new PrinterSounds(),coord,1);
   Require(firstWarnings>0&&Debug.warnings==firstWarnings&&KFMOD.played.Count==0&&KFMOD.releases==2*native.Length,"bounded warnings & release");
   KFMOD.error=false;PrinterAudio.fail=false;
   foreach(int hz in new[]{30,60,144})foreach(int speed in new[]{1,2,3}){
    GameObject.mockPower=new Operational();PrintQueue.Shared=new PrintQueue();
    var p=new Printer{nativeQueue=true}.Reload();var w=new WorkerBase();var q=p.queue;
    q.CurrentWorkingOrder=q.recipe;q.recipe.amount=1;q.buildStorage.cups=2;
    var expected=scores[speed];string context=" "+speed+"x/"+hz+"Hz";
    Speed(speed);Time.deltaTime=(float)speed/hz;BeginAudioRun();
    p.Advance(6*hz/speed+2);Require(p.phase==Phase.Ready,"load");
    CheckSoundPhase(expected,true,0,"load"+context);
    p.Arrive(w);p.Advance((int)(3.1*hz/speed));int count=KFMOD.played.Count;
    p.power.hasPower=false;p.Advance(hz);p.power.hasPower=true;
    p.Leave(w);p.Advance(hz);Require(KFMOD.played.Count==count,"interrupted");
    p.Arrive(w);p.Advance(24*hz/speed+1);
    Require(p.frame==495&&HowMany("hammer")==1&&HowMany("lever")==1,"operator contacts"+context);
    CheckSoundPhase(expected,false,495,"operation"+context);
    p.OnCompleteWork(w);p.Leave(w);
    p.Advance(5*hz/speed);Require(p.phase==Phase.Finish&&p.frame>=572&&HowMany("burst")==0,"ignition before burst");
    CheckSoundPhase(expected,false,(int)p.frame,"launch"+context);
    p.power.hasPower=false;p=p.Reload();
    p.Advance(4*hz/speed);Require(HowMany("burst")==1&&q.commits==1&&p.frame==652,"unpowered burst");
    CheckSoundPhase(expected,false,652,"blackout"+context);
    p.power.hasPower=true;p.Advance(5*hz/speed);
    Require(HowMany("burst")==1&&q.commits==1&&p.phase==Phase.Empty&&KFMOD.releases==0,"no replay");
    CheckSoundPhase(expected,false,717,"reset"+context);
    p.OnCleanUp();
   }
   Console.WriteLine("V118 contacts, multi-track overlap, 9 frame/speed combinations, switches, outage, reload, pause, visibility, mute and native fallback OK");
  }
 }
}

