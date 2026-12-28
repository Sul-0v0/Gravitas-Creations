using System;
using UnityEngine;
namespace Solemn {
 partial class Landing {
  static int cases,pauses,ticks;
  static float min=float.MaxValue,max=0f;
  static float potMin=float.MaxValue,potMax=0f;
  static void Trial(string key,int hz,int mode,int phase) {
   Time.timeScale=1;
   var p=new Printer();var go=Spawn(key,1,p,native);
   var g=GameComps.Gravities;
   var small=go.anim.navMatrix;
   float floor=FloorDistances.For(key),y=.94f,elapsed=0f,apex=.94f,peak=0f,hit=-1f;
   double accumulator=phase/4.0;
   bool descending=false;
   int pops=0;
   for(int f=0; f<hz*4;f++) {
    int speed=mode<4?mode:mode==4?(elapsed<.60?3:elapsed<.82?1:2):mode==5?(elapsed<.72?1:elapsed<1.30?3:1):new[]{2,1,3,1,2,3}[(f/3)%6];
    float wall=mode==6?new[]{.61f,1.17f,1.41f,.81f}[f%4]/hz:1f/hz;
    if(f%9==4) {
     float col=g.state.velocity.y;var mat=go.anim.navMatrix;int before=g.updates;
     Time.timeScale=0;
     p.reveal.SlowFall(1f/30);
     Check(!p.reveal.Step(0f)&&mat==go.anim.navMatrix&&col==g.state.velocity.y&&g.updates==before,"pause drift");
     pauses++;
    }
    Time.timeScale=speed;
    accumulator+=wall*speed*30.0;elapsed+=wall;
    while(hit<0&&accumulator>=.999999){
     accumulator-=1.0;ticks++;
     p.reveal.SlowFall(1f/30);
     g.state.velocity.y-=9.8f/30;g.state.elapsedTime+=1f/30;
     if(g.state.velocity.y<=0)descending=true;
     if(descending)Check(g.state.velocity.y<=0&&-g.state.velocity.y*speed<=5.801f,"double launch or terminal velocity");
     Check(g.state.velocity.x==.3f,"lateral velocity changed");
     y+=g.state.velocity.y/30;
     if(y>apex){apex=y;peak=elapsed;}
     if(y<=floor){y=floor;go.id.callback(null);g.active=false;hit=elapsed;}
     go.transform.position.y=610f+y;
    }
    if(p.reveal.Step(wall*speed)){
     Check(hit>=0&&elapsed>hit,"pop before contact");
     pops++;
    }
    var m=go.anim.navMatrix;
    if(hit<0){Check(m.m00==small.m00&&m.m11==small.m11,"grew in flight");continue;}
    Check(Math.Abs(floor-m.m12*native-floor*m.m11)<.00005f,"pivot drift");
    if(m==Matrix2x3.identity)break;
   }
   float t=hit-peak;
   Check(peak>.303f&&peak<.468f,"late or early apex "+peak);
   Check(hit>0&&apex>1.535f&&apex<1.546f&&t>.29f&&t<.72f,"timing "+key+" "+hz+" "+mode+" "+t);
   Check(pops==1&&go.anim.navMatrix==Matrix2x3.identity&&go.id.callback==null,"restore "+key);
   cases++;min=Math.Min(min,t);max=Math.Max(max,t);
   if(key=="artifact_teapot"){potMin=Math.Min(potMin,t);potMax=Math.Max(potMax,t);}
  }
  static void Main(){
   System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
   foreach(var item in Catalog.Items){
    if(item[0]=="artifact_officemug")continue;
    foreach(int hz in new[]{24,30,50,60,90,120,144})for(int mode=1;mode<=6;mode++)for(int phase=0;phase<4;phase++)Trial(item[0],hz,mode,phase);
   }
   Check(cases==6888&&potMin>.45f&&potMax<.66f,"missing scenarios");
   Console.WriteLine("V118 deterministic regression. Native 30 Hz gravity model. Independent game run is in game-fall.json.");
   Console.WriteLine("PASS: 41 products x 7 render rates (24,30,50,60,90,120,144 Hz) x 6 speed patterns (1,2,3,3-1-2,1-3-1,variable) x 4 physics clock offsets = {0} cases.",cases);
   Console.WriteLine("Checked {0} pause samples and {1} gravity steps. Original horizontal velocity, one apex, small until contact, constant pivot, one pop, restored.",pauses,ticks);
   Console.WriteLine("Visible descent range for the teapot = {0:F4} to {1:F4} seconds. All items = {2:F4} to {3:F4} seconds.",potMin,potMax,min,max);
  }
 }
}