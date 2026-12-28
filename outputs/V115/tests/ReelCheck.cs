using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Globalization;
class ReelCheck {
 const BindingFlags Any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
 static Type type,drive,pose;
 static MethodInfo tick,angles,render,pause,seek,stage,copy;
 static FieldInfo speed,advance,pixels;
 static int checks;
 static void Check(bool test,string s){checks++;if(!test)throw new Exception(s);}
 static object New(){return Activator.CreateInstance(drive);}
 static object Step(object machine,int n,bool held,float dt){
  return tick.Invoke(machine,new object[]{n,held,dt});
 }
 static int V(object p){return (int)speed.GetValue(p);}
 static int D(object p){return (int)advance.GetValue(p);}
 static void Look(int n,object p,out double hub,out double coil,out int blur){
  var a=new object[]{n,p,0d,0d,0};angles.Invoke(null,a);
  hub=(double)a[2];coil=(double)a[3];blur=(int)a[4];
 }
 static byte[] Draw(byte[] input,int n,object p){return (byte[])render.Invoke(null,new object[]{input,n,p});}
 static void Probe(){
  int stops=0,starts=0;
  double worstAcceleration=0,worstBack=0;
  for(int n=130;n<567;n++){
   var m=New();var p=Step(m,n,true,.05f);Check(V(p)==0&&D(p)==0,"stationary reload");
   p=Step(m,n,false,.05f);Check(D(p)==0&&V(p)==0,"normal playback");
   double lastH=0,lastC=0,v=99;int lastB=256;
   Look(n,p,out lastH,out lastC,out lastB);lastB=256;
   for(int i=1;i<=51;i++){
    object q=Step(m,n,true,.05f);
    double h,c;int b;Look(n,q,out h,out c,out b);
    double move=lastH-h;
    worstAcceleration=Math.Max(worstAcceleration,move-v);
    Check(move>-.001&&c<=lastC+.001,"reversal while held "+n);
    Check(b>=0&&b<=lastB+1,"blur while held "+n);
    Check(D(q)>=D(p)&&D(q)<=3840,"limit");
    Check(i<30||D(q)==3840&&V(q)==0&&b==0,"unsettled");
    object frozen=Step(m,n,true,0f);
    Check(D(frozen)==D(q)&&V(frozen)==V(q),"pause changed pose");
    lastH=h;lastC=c;lastB=b;p=q;v=move;
   }
   stops++;
   for(int i=1;i<=35&&n+i<=567;i++){
    p=Step(m,n+i,false,.05f);
    double h,c;int b;Look(n+i,p,out h,out c,out b);
    worstBack=Math.Max(worstBack,Math.Max(h-lastH,c-lastC));
    Check(h<=lastH+.008&&c<=lastC+.008,"reverse on restart "+n+"+"+i);
    if(i>=30||n+i==567)Check(D(p)==0&&V(p)==0,"drive did not reset");
    lastH=h;lastC=c;
   }
   starts++;
  }
  Console.WriteLine("Interrupted at {0} source frames and restarted {1}. Max backward travel {2:F5} deg, max positive acceleration {3:F5} deg/frame^2.",stops,starts,worstBack,worstAcceleration);
  Check(worstAcceleration<.16,"coasting speeds up");
  foreach(int hz in new[]{30,60,120,144})foreach(int scale in new[]{1,2,3}){
   float dt=(float)scale/hz;var m=New();Step(m,280,false,dt);
   for(int i=1;i<=hz*2;i++){
    var p=Step(m,280,true,dt);
    double remain=1-Math.Min(30,Math.Floor(20d*i*scale/hz+1e-6))/30;
    Check(Math.Abs(V(p)-255*remain)<.51&&Math.Abs(D(p)-3840*(1-remain*remain))<.51,"clock "+hz+" / "+scale+" "+i);
   }
   var r=Step(m,10,false,dt);Check(D(r)==0&&V(r)==0,"cancel");
   r=Step(m,280,true,dt);Check(D(r)==0&&V(r)==0,"new unpowered order");
  }
  var ran=new Random(111);
  for(int i=0;i<75;i++){
   var m=New();int n=130;double a=0,b=0;
   Step(m,n,false,.05f);
   while(n<566){
    bool held=ran.Next(10)<6;
    if(!held)n++;
    var p=Step(m,n,held,.05f);double h,c;int blur;Look(n,p,out h,out c,out blur);
    Check(h<=a+.008&&c<=b+.008&&D(p)<=3840,"rapid re-engagement n="+n+" hub="+(h-a));
    a=h;b=c;
   }
  }
  Console.WriteLine("Simulated 1x, 2x and 3x at 30/60/120/144 Hz plus 75 rapid interruption sequences.");
 }
 static void DrawCheck(){
  long nDiff=0;double elapsed=0;int total=0;
  using(var s=(IDisposable)Activator.CreateInstance(type,new object[]{"printer"})){
   var input=(byte[])pixels.GetValue(s);
   for(int n=130;n<567;n++){
    seek.Invoke(s,new object[]{n});
    var m=New();object p=Step(m,n,false,.05f);Check(Draw(input,n,p)==input,"normal paint allocates");
    p=Step(m,n,true,.75f);
    var original=(byte[])input.Clone();
    var t=Stopwatch.StartNew();var image=Draw(input,n,p);t.Stop();elapsed+=t.Elapsed.TotalMilliseconds;
    Check(!Object.ReferenceEquals(image,input),"paint aliases live");
    for(int i=0;i<input.Length;i++){
     if(input[i]!=original[i])throw new Exception("changed undecorated frame");
     if(input[i]!=image[i]){
      int x=i/4%660,y=509-i/2640;
      if(x<450||x>=610||y<148||y>=308||i%4==3)throw new Exception("outside allowed bounds "+x+","+y+" at "+n);
      nDiff++;
     }
    }
    total++;
   }
  }
  Check(nDiff>100000,"no rotation");
  Console.WriteLine("Raster: {0} positions, {1} modified channels inside reel only. Mean first visit {2:F3} ms.",total,nDiff,elapsed/total);
 }
 static void Compare(string folder,int mark,string mode,string id){
  Directory.CreateDirectory(folder);
  var m=New();object p=null;double elapsed=0;
  using(var s=(IDisposable)Activator.CreateInstance(type,new object[]{"printer"}))
  using(var old=File.Create(Path.Combine(folder,id+"old.rgba")))
  using(var now=File.Create(Path.Combine(folder,id+"drive.rgba")))
  using(var trace=File.CreateText(Path.Combine(folder,id+"trace.csv"))){
   trace.WriteLine("index,sec,source,mode,advance,speed,hub,coil,blur");
   byte[] halted=null;
   for(int i=0;i<120;i++){
    bool held=i>=28&&i<78;
    int n=mark+Math.Min(0,i-27)+Math.Max(0,i-77);
    seek.Invoke(s,new object[]{n});var input=(byte[])pixels.GetValue(s);
    p=Step(m,n,held,.05f);
    if(held&&halted==null)halted=(byte[])pause.Invoke(null,new object[]{input,n,mode});
    byte[] src=held?halted:input;
    var t=Stopwatch.StartNew();byte[] next=Draw(src,n,p);t.Stop();if(held)elapsed+=t.Elapsed.TotalMilliseconds;
    int press=held?0:(int)stage.Invoke(null,new object[]{n});
    if(press>0){copy.Invoke(null,new object[]{src,press});if(next!=src)copy.Invoke(null,new object[]{next,press});}
    old.Write(src,0,src.Length);now.Write(next,0,next.Length);
    if(press>0)copy.Invoke(null,new object[]{src,0});
    double h,c;int b;Look(n,p,out h,out c,out b);
    trace.WriteLine("{0},{1:F3},{2},{3},{4:F5},{5:F4},{6:F4},{7:F4},{8}",i,i/20d,n,held?mode:"drive",D(p)/256d,V(p)/255d,h,c,b);
   }
  }
  Console.WriteLine("{0} sample written: average cached raster {1:F3} ms",mode,elapsed/50);
 }
 static void Main(string[] args){
  System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
  var a=Assembly.Load(File.ReadAllBytes(args[0]));
  type=a.GetType("Solemn.FrameStream",true);drive=a.GetType("Solemn.ReelMotion",true);pose=a.GetType("Solemn.ReelPose",true);
  var raster=a.GetType("Solemn.ReelPixels",true);
  tick=drive.GetMethod("Tick",Any);angles=raster.GetMethod("Angles",Any);render=raster.GetMethod("Render",Any);
  speed=pose.GetField("Speed",Any);advance=pose.GetField("Advance",Any);
  seek=type.GetMethod("Seek",Any);pixels=type.GetField("Pixels",Any);
  pause=a.GetType("Solemn.PausedFrame").GetMethod("Render",Any);
  stage=a.GetType("Solemn.ButtonTap").GetMethod("Stage",Any);copy=a.GetType("Solemn.ButtonTap").GetMethod("Copy",Any);
  Probe();DrawCheck();
  if(args.Length>1){Compare(args[1],284,"away2","");Compare(args[1],396,"power","power-");}
  Console.WriteLine("Reel tests passed: "+checks+" assertions.");
 }
}
