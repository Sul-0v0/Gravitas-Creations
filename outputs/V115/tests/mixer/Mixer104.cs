using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Reflection;
using FMOD;
using FMOD.Studio;

public static class Mixer104 {
 const int Rate=48000, Block=512;
 const string BusId="6ebbe046-9b38-4fc5-9588-a3582ebdebd7";
 const string BusPath="bus:/Stereo Output/SFX/Buildings";
 static void OK(RESULT result,[System.Runtime.CompilerServices.CallerLineNumber] int line=0) {
    if(result!=RESULT.OK)throw new Exception("FMOD "+result+" on line "+line);
 }
 static EventInstance Snapshot(FMOD.Studio.System st,string name) {
    EventDescription d;
    OK(st.getEvent("event:/Snapshots/Mixing/Snapshot_"+name,out d));
    EventInstance instance;
    OK(d.createInstance(out instance));
    return instance;
 }
 static byte[] Probe() {
    int n=Rate/3;
    using(var ms=new MemoryStream())
    using(var w=new BinaryWriter(ms)){
       w.Write(0x46464952);w.Write(36+2*n);w.Write(0x45564157);w.Write(0x20746d66);
       w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(Rate);w.Write(Rate*2);
       w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(2*n);
       var rng=new Random(83);
       for(int i=0;i<n;i++)w.Write((short)(Math.Sin(i*Math.PI/n)*7000*(rng.NextDouble()*2-1)));
       return ms.ToArray();
    }
 }
 class Cue {
   public double Time,At,Duration;
   public Sound Sample;
   public float Gain,Pitch,Pan;
   public string Name,Track;
 }
 static bool SafeName(string name){
   if(string.IsNullOrEmpty(name)||name.Length>90)return false;
   foreach(char c in name)
     if(!char.IsLetterOrDigit(c)&&c!='-'&&c!='_'&&c!='.')return false;
   return !name.StartsWith(".")&&!name.EndsWith(".");
 }
 static List<Cue> ReadScore(string root,int speed,bool probe,out double end){
   string[] lines=probe?new[]{"0.08 signal 0.02 1 0 probe","1.08 signal 0.04 1 0 probe","2.08 signal 0.08 1 0 probe",
      "3.08 signal 0.125 1 0 probe","4.08 signal 0.25 1 0 probe","5.08 signal 0.5 1 0 probe","5.85"}:
      File.ReadAllLines(Path.Combine(root,"tests","mix"+speed+".score"));
   var all=new List<Cue>();
   var fmt=CultureInfo.InvariantCulture;
   var tracks=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   end=-1;
   int n=0;
   foreach(var row in lines){
     ++n;
     var f=row.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
     if(f.Length==0)continue;
     var where="mix"+speed+".score, line "+n;
     if(end>=0)throw new InvalidDataException("Extra data after duration at "+where);
     if(!double.TryParse(f[0],NumberStyles.Float,fmt,out double t)||!double.IsFinite(t)||t<0)
       throw new InvalidDataException("Invalid time at "+where);
     if(f.Length==1){end=t;continue;}
     if(f.Length!=6||!SafeName(f[1])||!SafeName(f[5]))throw new InvalidDataException("Expected seconds clip gain pitch pan track at "+where);
     if(tracks.TryGetValue(f[5],out string prev)&&prev!=f[5])
       throw new InvalidDataException("Track names differing only in case at "+where);
     tracks[f[5]]=f[5];
     var c=new Cue{At=t,Time=t,Name=f[1],Track=f[5],Gain=float.Parse(f[2],NumberStyles.Float,fmt),
       Pitch=float.Parse(f[3],NumberStyles.Float,fmt),Pan=float.Parse(f[4],NumberStyles.Float,fmt)};
     if(!float.IsFinite(c.Gain)||!(c.Gain>0)||!float.IsFinite(c.Pitch)||!(c.Pitch>0)||
        !float.IsFinite(c.Pan)||Math.Abs(c.Pan)>1)throw new InvalidDataException("Invalid gain, pitch or pan at "+where);
     if(all.Count>0&&t<all[all.Count-1].At)throw new InvalidDataException("Unsorted cue at "+where);
     all.Add(c);
   }
   if(all.Count==0||end<=all[all.Count-1].At)throw new InvalidDataException("Empty score or invalid end time for mix"+speed);
   return all;
 }
 public static string[] Tracks(string root,int speed){
   var tracks=new List<string>();
   foreach(var c in ReadScore(root,speed,false,out _))if(!tracks.Contains(c.Track))tracks.Add(c.Track);
   return tracks.ToArray();
 }
 // Invoke the private playback component from the packaged assembly, with
 // the real Studio system. No Unity scene, fake channel or mock PCM loader.
 sealed class ModVoice {
   static readonly Dictionary<string,Assembly> loaded=new Dictionary<string,Assembly>();
   readonly object owner;
   readonly Type type;
   readonly List<string> errors=new List<string>();
   readonly List<string> signals=new List<string>();
   object Call(string name,params object[] args){
     return type.GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(owner,args);
   }
   public ModVoice(string root,FMOD.Studio.System st){
     string dll=Path.Combine(root,"Mod","SolemnCreations.dll");
     string key=dll+"-"+File.GetLastWriteTimeUtc(dll).Ticks;
     if(!loaded.ContainsKey(key))loaded.Add(key,Assembly.Load(File.ReadAllBytes(dll)));
     type=loaded[key].GetType("Solemn.PrinterAudio",true);
     owner=Activator.CreateInstance(type,BindingFlags.Instance|BindingFlags.NonPublic,null,
       new object[]{(Action<string>)signals.Add,(Action<string>)errors.Add},null);
     Call("Attach",st);
     if(errors.Count>0)throw new Exception(string.Join(" / ",errors));
   }
   public double Duration(string name){
     // Read the actual packaged wave, including files with noncanonical headers.
     using var stream=type.Assembly.GetManifestResourceStream("sfx."+name+".wav");
     if(stream==null)throw new InvalidDataException("Missing embedded WAV "+name);
     using var r=new BinaryReader(stream);
     if(r.ReadInt32()!=0x46464952||r.ReadInt32()<36||r.ReadInt32()!=0x45564157)
        throw new InvalidDataException("Bad WAV "+name);
     int bytesPerSecond=0;
     while(stream.Position+8<=stream.Length){
       int id=r.ReadInt32();
       int n=r.ReadInt32();
       long next=stream.Position+n+(n&1);
       if(n<0||next>stream.Length)break;
       if(id==0x20746d66&&n>=16){
         if(r.ReadUInt16()!=1||r.ReadUInt16()!=1||r.ReadInt32()!=Rate||
            (bytesPerSecond=r.ReadInt32())!=2*Rate||r.ReadUInt16()!=2||r.ReadUInt16()!=16)
           throw new InvalidDataException("Expected 48000 Hz mono PCM16 in "+name);
       }
       if(id==0x61746164&&bytesPerSecond>0&&n>0)return (double)n/bytesPerSecond;
       stream.Position=next;
     }
     throw new InvalidDataException("No PCM in "+name);
   }
   public void Hit(Cue cue){
     if(!(bool)Call("PlayTrack",cue.Name,cue.Gain,cue.Pitch,cue.Pan,cue.Track))
       throw new Exception("Playback failed "+cue.Name+" "+string.Join(" / ",errors));
   }
   public void Tick(bool pause=false,bool stop=false){Call("Tick",pause,stop);}
   public void CheckPauseAndStop(FMOD.Studio.System st,Cue cue){
     Hit(cue);
     for(int i=0;i<3;i++){OK(st.update());Tick();}
     Tick(true);
     for(int i=0;i<110;i++)OK(st.update());
     var voices=(System.Collections.IList)type.GetField("active",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(owner);
     if(voices.Count!=1)throw new Exception("paused voice lost");
     var v=voices[0];
     Channel ch=(Channel)v.GetType().GetField("channel",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(v);
     OK(ch.getPaused(out bool paused));
     if(!paused)throw new Exception("not paused");
     Tick();OK(st.update());
     OK(ch.getPaused(out paused));
     if(paused)throw new Exception("still paused");
     Tick(false,true);OK(st.update());
     if(voices.Count!=0||(ch.isPlaying(out bool playing)==RESULT.OK&&playing))throw new Exception("lingering voice");
   }
   public void End(string file){
     Call("Detach");
     File.WriteAllLines(Path.ChangeExtension(file,"log"),signals);
     if(errors.Count>0)throw new Exception(string.Join(" / ",errors));
   }
 }
 public static string Render(string stream,string root,int speed,string mode,bool isolated,string track="") {
   bool probe=string.IsNullOrEmpty(root);
   if(mode!="normal"&&mode!="sfx0"&&mode!="master0"&&mode!="busy"&&mode!="lifecycle")throw new Exception("Unknown mode "+mode);
   if(mode=="lifecycle"&&probe)throw new ArgumentException("Lifecycle requires the mod DLL");
   if(track!=""&&!SafeName(track))throw new ArgumentException("Invalid track name");
   string file=(probe?"probe":"mix"+speed)+"-"+mode+(track!=""?"-stem-"+track:"")+(isolated?"-isolated":"")+".wav";
   var sequence=new List<Cue>();
   var score=ReadScore(root,speed,probe,out double end);
   if(track!="")score.RemoveAll(c=>c.Track!=track);
   if(score.Count==0)throw new InvalidDataException("No cues for "+track+" in mix"+speed);
   IntPtr path=Marshal.StringToCoTaskMemUTF8(file);
   Sound signal=default(Sound);
   Bus bus=default(Bus);
   bool locked=false;
   float audible=0; int startSample=0;
   int started=0;
   ModVoice mod=null;
   FMOD.Studio.System st;
   OK(FMOD.Studio.System.create(out st));
   try {
     FMOD.System core;
     OK(st.getCoreSystem(out core));
     OK(core.setOutput(OUTPUTTYPE.WAVWRITER_NRT));
     OK(core.setSoftwareFormat(Rate,SPEAKERMODE.STEREO,0));
     OK(core.setDSPBufferSize(Block,4));
     OK(st.initialize(64,FMOD.Studio.INITFLAGS.SYNCHRONOUS_UPDATE,FMOD.INITFLAGS.STREAM_FROM_UPDATE|FMOD.INITFLAGS.MIX_FROM_UPDATE,path));
     Bank bank;
     foreach(var name in new[]{"Master Bank.strings","Master Bank","Snapshots"})
        OK(st.loadBankFile(Path.Combine(stream,name+".bank"),LOAD_BANK_FLAGS.NORMAL,out bank));
     OK(st.getBusByID(GUID.Parse(BusId),out bus));string bp;OK(bus.getPath(out bp));
     if(bp!=BusPath)throw new Exception("Incorrect bus "+bp);
     if(probe){OK(bus.lockChannelGroup());locked=true;}
     else mod=new ModVoice(root,st);
     OK(st.flushCommands());
     ChannelGroup gr;OK(bus.getChannelGroup(out gr));
     var user=Snapshot(st,"UserVolumeSettings");
     OK(user.setParameterByName("userVolume_SFX",mode=="sfx0"?0:1,true));
     OK(user.setParameterByName("userVolume_Master",mode=="master0"?0:1,true));
     OK(user.start());
     if(mode=="busy"){
       foreach(var name in new[]{"DuplicantCount","DuplicantCount_Moving"}){
         var active=Snapshot(st,name);
         OK(active.setParameterByName("duplicantCount",name=="DuplicantCount"?35:20,true));
         OK(active.start());
       }
       var pulse=Snapshot(st,"Pulse");OK(pulse.setParameterByName("Speed",speed,true));
       OK(pulse.setParameterByName("Pulse",.5f,true));OK(pulse.start());
     }
     var queue=new Queue<Cue>();
     double soloTime=.125;
     var lengths=new Dictionary<string,double>();
     if(probe){
       var raw=Probe();
       var ex=new CREATESOUNDEXINFO{length=(uint)raw.Length,cbsize=Marshal.SizeOf(typeof(CREATESOUNDEXINFO))};
       OK(core.createSound(raw,MODE.OPENMEMORY|MODE.CREATESAMPLE|MODE.LOOP_OFF|MODE._2D,ref ex,out signal));
       OK(signal.getLength(out uint frames,TIMEUNIT.PCM));
       lengths["signal"]=(double)frames/Rate;
     }
     foreach(var cue in score){
        if(!lengths.ContainsKey(cue.Name))lengths[cue.Name]=mod.Duration(cue.Name);
        cue.Duration=lengths[cue.Name]/cue.Pitch;
        if(probe)cue.Sample=signal;
        if(isolated)cue.Time=soloTime;
        soloTime+=cue.Duration+1.6;
        queue.Enqueue(cue);sequence.Add(cue);
     }
     if(isolated)end=soloTime;
     if(mode=="lifecycle"){
       var longest=sequence[0];
       foreach(var c in sequence)if(c.Duration>longest.Duration)longest=c;
       var other=new ModVoice(root,st);
       other.CheckPauseAndStop(st,longest);
       other.End("lifecycle-second.wav");
       mod.CheckPauseAndStop(st,longest);
       mod.End("lifecycle-first.wav");
       mod=new ModVoice(root,st);
       OK(st.flushCommands());
       OK(bus.getChannelGroup(out gr));
     }
     // Allow FMOD snapshot transitions to settle and trim this warmup below.
     for(int i=0;i<180;i++) OK(st.update());
     OK(gr.getAudibility(out audible));
     ChannelGroup main; OK(core.getMasterChannelGroup(out main));ulong clock,parentClock;
     OK(main.getDSPClock(out clock,out parentClock));startSample=(int)clock;
     for(int i=0;i*Block<Rate*end;++i){
       while(queue.Count>0&&queue.Peek().Time<=i*Block/(double)Rate) {
         var cue=queue.Dequeue();
         if(!probe){mod.Hit(cue);started++;continue;}
         Channel ch;OK(core.playSound(cue.Sample,gr,true,out ch));OK(ch.setPriority(64));OK(ch.setVolume(cue.Gain));
         OK(ch.setPan(cue.Pan));OK(ch.setPitch(cue.Pitch));OK(ch.setPaused(false));started++;
       }
       OK(st.update());
       if(!probe)mod.Tick();
     }
     if(queue.Count>0||started!=score.Count)throw new Exception("No cues or truncated timeline");
   }finally{
     try{if(mod!=null)mod.End(file);}
     finally{
       if(signal.hasHandle())signal.release();
       if(locked)bus.unlockChannelGroup();
       st.release();Marshal.FreeCoTaskMem(path);
     }
   }
   return Analyze(file,mode,started,audible,startSample,isolated?sequence:null);
 }
 static double ReadSample(byte[] data,int i,int bytes) {
    return bytes==2?BitConverter.ToInt16(data,i)/32768.0:BitConverter.ToSingle(data,i);
 }
 static double Db(double level){return 20*Math.Log10(Math.Max(1e-6,level));}
 static void AnalyzeCues(string path,List<Cue> cues,byte[] data,int start,int bytes,int channels) {
    var rows=new List<string>{"index\tclip\tgain\tpitch\tpan\ttrack\ttime_s\tpeak\tpeak_dBFS\trms80_dBFS\tonset_ms\tright_minus_left_dB"};
    const int window=Rate*80/1000;
    var history=new double[window];
    int index=0;
    foreach(var cue in cues){
       int from=(int)Math.Ceiling(cue.Time*Rate/Block)*Block;
       int length=(int)Math.Ceiling((cue.Duration+.15)*Rate);
       double peak=0,energy=0,highest=0,left=0,right=0;int onset=-1;
       Array.Clear(history,0,history.Length);
       for(int k=0;k<length;k++){
          int offset=start+(from+k)*channels*bytes;
          double square=0;
          for(int channel=0;channel<channels;channel++){
             double sample=ReadSample(data,offset+channel*bytes,bytes);
             peak=Math.Max(peak,Math.Abs(sample));square+=sample*sample;
             if(channel==0)left+=sample*sample;else right+=sample*sample;
          }
          if(peak>.001&&onset<0)onset=k;
          energy+=square/channels-history[k%window];history[k%window]=square/channels;
          highest=Math.Max(highest,energy);
       }
       double balance=Db(Math.Sqrt(right))-Db(Math.Sqrt(left));
       rows.Add(string.Format(CultureInfo.InvariantCulture,"{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6:F4}\t{7:F5}\t{8:F2}\t{9:F2}\t{10:F1}\t{11:F2}",
          ++index,cue.Name,cue.Gain,cue.Pitch,cue.Pan,cue.Track,cue.At,peak,Db(peak),Db(Math.Sqrt(highest/window)),onset<0?-1:onset*1000.0/Rate,balance));
    }
    File.WriteAllLines(path,rows);
    if(rows.Count!=cues.Count+1)throw new Exception("Wrong number of isolated cues");
 }
 static string Analyze(string file,string mode,int count,float aud,int trim,List<Cue> isolated) {
    var data=File.ReadAllBytes(file);
    int bits=BitConverter.ToInt16(data,34);
    int channels=BitConverter.ToInt16(data,22);
    int bytes=bits/8;
    int start=12;
    while(start+8<data.Length&&BitConverter.ToInt32(data,start)!=0x61746164)start+=8+((BitConverter.ToInt32(data,start+4)+1)&~1);
    if(start>=data.Length||channels!=2||bits!=16&&bits!=32)throw new Exception("Unsupported wave format");
    start+=8;
    int drop=trim*channels*bytes;
    if(drop>=data.Length-start)throw new Exception("No output");
    Buffer.BlockCopy(data,start+drop,data,start,data.Length-start-drop);
    Array.Resize(ref data,data.Length-drop);
    Buffer.BlockCopy(BitConverter.GetBytes(data.Length-8),0,data,4,4);
    Buffer.BlockCopy(BitConverter.GetBytes(data.Length-start),0,data,start-4,4);
    File.WriteAllBytes(file,data);
    double peak=0,total=0,left=0,right=0;
    int samples=0;
    for(int i=start;i<data.Length;i+=bytes){
       double x=ReadSample(data,i,bytes);
       if(samples%2==0)left+=x*x;else right+=x*x;
       peak=Math.Max(peak,Math.Abs(x));total+=x*x;samples++;
    }
    if(isolated!=null)AnalyzeCues(Path.ChangeExtension(file,"tsv"),isolated,data,start,bytes,channels);
    if((mode=="sfx0"||mode=="master0")?peak>0.0001:peak<0.001||(!file.StartsWith("probe")&&peak>=.995))
       throw new Exception("Unexpected FMOD output "+file+" peak "+peak);
    return string.Format(CultureInfo.InvariantCulture,"{0}\t{1} cues\tbus audibility={2:0.00000}\tpeak={3:0.000000}\tRMS={4:0.000000}\tlength={5:0.000}s\tpeak_dBFS={6:F2}\tright_minus_left_dB={7:F2}",
      file,count,aud,peak,Math.Sqrt(total/samples),(double)samples/channels/Rate,Db(peak),Db(Math.Sqrt(right))-Db(Math.Sqrt(left)));
 }
}



