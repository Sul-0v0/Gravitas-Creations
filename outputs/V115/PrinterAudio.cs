using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using FMOD;
using Bus=FMOD.Studio.Bus;
using Studio=FMOD.Studio.System;

namespace Solemn {
 // Core sample voices are children of the game's existing Studio Buildings bus.
 // Only this mod's channels are controlled here. Studio owns the bus and mixer.
 internal sealed class PrinterAudio {
  const string BusPath="bus:/Stereo Output/SFX/Buildings";
  const string BusId="6ebbe046-9b38-4fc5-9588-a3582ebdebd7";
  static readonly Dictionary<string,Sound> clips=new Dictionary<string,Sound>();
  static readonly HashSet<string> measured=new HashSet<string>();
  static readonly HashSet<string> warnings=new HashSet<string>();
  static Bus bus;
  static FMOD.System core;
  static int users;
  static bool locked;
  readonly Action<string> report;
  readonly Action<string> warn;
  bool attached,paused;
  struct Voice {
   internal Channel channel;
   internal DSP meter;
   internal string sample,track;
  }
  readonly List<Voice> active=new List<Voice>(12);
  internal bool Playing {get{return active.Count!=0;}}
  internal bool Ready {get{return attached&&locked;}}
  internal PrinterAudio(Action<string> log,Action<string> warning){report=log;warn=warning;}
  static void Check(RESULT r){if(r!=RESULT.OK)throw new InvalidOperationException(r.ToString());}
  void Warn(string key,string why){
   if(warnings.Add(key))warn("[Solemn115] "+key+" "+why);
  }
  internal void Attach(Studio studio){
   if(!attached){attached=true;users++;}
   if(locked)return;
   try{
    Check(studio.getCoreSystem(out core));
    if(studio.getBusByID(GUID.Parse(BusId),out bus)!=RESULT.OK)
     Check(studio.getBus(BusPath,out bus));
    Check(bus.lockChannelGroup());
    locked=true;
    report("[Solemn115] PCM mixer attached to "+BusPath);
   }catch(Exception e){Warn("bus",e.Message);}
  }
  static Sound Clip(string key){
   Sound sound;
   if(clips.TryGetValue(key,out sound))return sound;
   using(Stream stream=typeof(PrinterAudio).Assembly.GetManifestResourceStream("sfx."+key+".wav")){
    if(stream==null)throw new FileNotFoundException(key);
    byte[] raw=new BinaryReader(stream).ReadBytes(checked((int)stream.Length));
    var info=new CREATESOUNDEXINFO{cbsize=Marshal.SizeOf(typeof(CREATESOUNDEXINFO)),length=(uint)raw.Length};
    // OPENMEMORY copies the PCM. No managed pointer is retained by FMOD.
    Check(core.createSound(raw,MODE.OPENMEMORY|MODE.CREATESAMPLE|MODE.LOOP_OFF|MODE._2D,ref info,out sound));
    clips.Add(key,sound);
    return sound;
   }
  }
  internal bool PlayTrack(string sample,float gain,float pitch,float pan,string track){
   if(!attached||!locked)return false;
   Channel ch=default(Channel);
   try{
    ChannelGroup group;
    Check(bus.getChannelGroup(out group));
    Check(core.playSound(Clip(sample),group,true,out ch));
    Check(ch.setPriority(64));
    Check(ch.setVolume(gain));
    Check(ch.setPan(pan));
    Check(ch.setPitch(pitch));
    var v=new Voice{channel=ch,sample=sample,track=track};
    // A successful start alone says nothing about a virtual/silent voice.
    // Probe only our first audible instance per sample, never the global mix.
    if(!measured.Contains(sample)){
     DSP meter;
     if(ch.getDSP((int)CHANNELCONTROL_DSP_INDEX.FADER,out meter)==RESULT.OK &&
        meter.setMeteringEnabled(false,true)==RESULT.OK)v.meter=meter;
    }
    Check(ch.setPaused(false));
    active.Add(v);
    return true;
   }catch(Exception e){
    if(ch.hasHandle())ch.stop();
    Warn("PCM "+sample,e.Message+"; using native cue");
    return false;
   }
  }
  internal void Tick(bool pause,bool stop){
   for(int i=active.Count-1;i>=0;i--){
    Voice v=active[i];
    bool playing;
    if(stop||v.channel.isPlaying(out playing)!=RESULT.OK||!playing){
     if(stop)v.channel.stop();
     active.RemoveAt(i);
     continue;
    }
    if(paused!=pause)v.channel.setPaused(pause);
    if(pause||!v.meter.hasHandle())continue;
    DSP_METERING_INFO info;
    bool silent;
    if(v.channel.isVirtual(out silent)!=RESULT.OK||silent||
       v.meter.getMeteringInfo(IntPtr.Zero,out info)!=RESULT.OK||info.numsamples<=0)continue;
    float peak=0;
    for(int j=0;j<Math.Min((int)info.numchannels,info.peaklevel.Length);j++)peak=Math.Max(peak,info.peaklevel[j]);
    if(peak<.00001f)continue;
    v.meter.setMeteringEnabled(false,false);
    v.meter=default(DSP);active[i]=v;
    if(measured.Add(v.sample)){
     ChannelGroup group;float aud=0;
     if(bus.getChannelGroup(out group)==RESULT.OK)group.getAudibility(out aud);
     report("[Solemn115] PCM "+v.sample+" voicePeak="+peak.ToString("0.00000")+" busAudibility="+aud.ToString("0.000")+" track="+v.track);
    }
   }
   paused=pause&&Playing;
  }
  internal void Detach(){
   if(!attached)return;
   attached=false;
   Tick(false,true);
   if(--users!=0)return;
   if(locked&&bus.isValid()){
    foreach(var s in clips.Values)s.release();
    bus.unlockChannelGroup();
   }
   clips.Clear();measured.Clear();locked=false;bus=default(Bus);core=default(FMOD.System);
  }
 }
}
