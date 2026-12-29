using System;
using System.IO;
using System.Collections.Generic;
using System.Collections;
using HarmonyLib;
using UnityEngine;
namespace Solemn {
 public sealed class Entry : KMod.UserMod2 {
   public override void OnLoad(Harmony h) {
    using(var s=typeof(Entry).Assembly.GetManifestResourceStream("pose.bin"))
    using(var b=new BinaryReader(s)) Data=b.ReadBytes((int)s.Length);
    // Only change the private interaction clip in memory. Leave vanilla clips untouched.
    int rateOffset=24+BitConverter.ToInt32(Data,16);
    if(BitConverter.ToInt32(Data,rateOffset+4)!=Printer.PoseCount)throw new InvalidDataException("Unexpected action length");
    BitConverter.GetBytes(Printer.PoseCount/Printer.WorkSeconds).CopyTo(Data,rateOffset);
    PrinterOptions.Register(this);
    Registry.StringsForPrinter();base.OnLoad(h);
    Debug.Log("[Solemn118] armed");
   }
   public override void OnAllModsLoaded(Harmony h, IReadOnlyList<KMod.Mod> mods) {
    base.OnAllModsLoaded(h,mods);
    PreviewCompatibility.Install(h,mods);
   }
   public static byte[] Data;
 }
 partial class Machine : IDisposable {
  readonly GameObject go=new GameObject("SolemnPrinterDisplay");
  readonly Texture2D tex=new Texture2D(660,510,TextureFormat.RGBA32,false);
  readonly NativeSurface surface;
  readonly SpriteRenderer sr;
  FrameStream current;

  readonly SpriteRenderer[] icons=new SpriteRenderer[3];
  static readonly string[] names={"ui_vhs","ui_teapot","ui_egg_rock_rainbow"};
  static readonly float[] dx={-31,29,6},dy={22,24,29},angle={38,-32,-64},spin={-155,161,185};
  void BindIcons(){
   var bank=Assets.GetAnim("artifacts_kanim");
   if(bank==null)return;
   for(int i=0;i<3;i++){
    try{
     var sprite=Def.GetUISpriteFromMultiObjectAnim(bank,names[i],false,"");
     if(sprite==null||sprite==Assets.GetSprite("unknown"))continue;
     var child=new GameObject(names[i]);child.layer=go.layer;
     child.transform.SetParent(go.transform,false);
     var icon=child.AddComponent<SpriteRenderer>();icon.enabled=false;
     icon.sprite=sprite;icon.sortingLayerID=sr.sortingLayerID;icon.sortingOrder=sr.sortingOrder+2;
     icons[i]=icon;
    }catch(Exception e){Debug.LogWarning(names[i]+": "+e.Message);}
   }
  }
  int lastBurst=664;
  public void Burst(int frame){
   // Only rewrite the 24 sprites on a new effect frame. This also clears
   // them when the camera skips past the reset or to a different order.
   if(frame<560||frame>=664)frame=664;
   if(frame==lastBurst)return;
   lastBurst=frame;
   StepPaper(frame);
   for(int i=0;i<3;i++){
    var icon=icons[i];if(icon==null)continue;
    float u=(frame-623-i*2)/36f;
    icon.enabled=u>0&&u<1;if(!icon.enabled)continue;
    float x=-5+dx[i]*u*(2-u),y=-29+dy[i]*4*u*(1-u);
    var b=icon.sprite.bounds;
    float s=11f/Mathf.Max(.001f,b.size.x,b.size.y)*Mathf.SmoothStep(0,1,u/.18f)*Mathf.SmoothStep(0,1,(1-u)/.37f);
    var q=Quaternion.Euler(0,0,-angle[i]-spin[i]*u);
    icon.transform.localScale=new Vector3(s,s,1);
    icon.transform.localRotation=q;
    icon.transform.localPosition=new Vector3(x,y,-.001f)-q*(b.center*s);
   }
  }

  public Machine(GameObject owner, Vector3 center){
   go.layer=owner.layer;
   sr=go.AddComponent<SpriteRenderer>();
   tex.wrapMode=TextureWrapMode.Clamp;
   surface=new NativeSurface(owner.GetComponent<KBatchedAnimController>(),tex);
   sr.enabled=false;
   // V79 local origin (54,149), SVG centre (100,73). 200 by 150 artwork units at 50 units per cell.
   float unit=.02f;
   go.transform.position=center;
   go.transform.localScale=new Vector3(unit,unit,1f);BindIcons();
  }
  public void Visible(bool value){if(go.activeSelf!=value)go.SetActive(value);}
  string lastPanel;
  internal ReelPose Wheel;
  ReelPose lastWheel;
  byte[] stopped;
  int lastTap,lastFrame=-1;
  public void Draw(string key,int frame,string panel=null){
   if(current==null||current.Key!=key){
    byte[] canvas=current==null?null:current.Pixels;
    if(current!=null)current.Dispose();
    current=new FrameStream(key,canvas);
    lastFrame=-1;
   }
   int n=Math.Min(frame,current.Count-1);
   if(n==lastFrame&&panel==lastPanel&&Wheel.Same(lastWheel))return;
   int tap=panel==null&&key=="printer"?ButtonTap.Stage(n):0;
   if(current.Seek(n)||panel!=lastPanel||tap!=lastTap||!Wheel.Same(lastWheel)||Wheel.Active){
    if(panel==null||n!=lastFrame||panel!=lastPanel)stopped=null;
    var pixels=panel==null?current.Pixels:stopped??PausedFrame.Render(current.Pixels,key=="printer"?n:-1,panel);
    stopped=panel!=null&&Wheel.Active&&Wheel.Speed!=0?pixels:null;
    if(Wheel.Active)pixels=ReelPixels.Render(pixels,n,Wheel);
    // Restore the frame decoder's exact source tile after the texture upload.
    if(tap!=0)ButtonTap.Copy(pixels,tap);
    try{tex.LoadRawTextureData(pixels);tex.Apply(false,false);}
    finally{if(tap!=0)ButtonTap.Copy(pixels,0);}
    lastTap=tap;lastPanel=panel;
   }
   // Let the independent burst follow its own clock even with a dark LCD.
   Burst(key=="printer"&&(panel==null||(n>=Printer.Ignition&&n<Printer.ResetStart))?Math.Min(n,664):664);
   lastFrame=n;lastWheel=Wheel;
  }
  public void Dispose(){
   if(current!=null)current.Dispose();
   ReleasePaper();
   UnityEngine.Object.Destroy(go);
   surface.Dispose();
   UnityEngine.Object.Destroy(tex);
  }
 }
 class Fx : IDisposable {
  BinaryReader rd=new BinaryReader(typeof(Entry).Assembly.GetManifestResourceStream("fx.bin"));
  GameObject obj=new GameObject("V87.5 motion");
  SpriteRenderer sr;
  Texture2D tex=new Texture2D(456,360,TextureFormat.RGBA32,false);
  Sprite sp;
  public Fx(KBatchedAnimController c){
   obj.layer=c.gameObject.layer;sr=obj.AddComponent<SpriteRenderer>();sr.sortingOrder=100;
   sp=Sprite.Create(tex,new Rect(0,0,456,360),new Vector2(.5f,.5f),3f,0,SpriteMeshType.FullRect);
   sr.sprite=sp;sr.enabled=false;
  }
  int next;
  public void Step(KBatchedAnimController c,int n){
   if(n==next-1)return;
   if(n<next){rd.BaseStream.Position=0;next=0;}
   while(next<n){
    rd.BaseStream.Position+=16;
    int length=rd.ReadInt32();rd.BaseStream.Position+=length;next++;
   }
   next++;
   rd.ReadInt32();float x=rd.ReadSingle(),y=rd.ReadSingle(),dy=rd.ReadSingle();int size=rd.ReadInt32();
   sr.enabled=false;if(size==0)return;
   var png=rd.ReadBytes(size);bool ok,ok2;
   var hip=c.GetSymbolTransform(new KAnimHashedString("pelvis"),out ok);
   var head=c.GetSymbolTransform(new KAnimHashedString("snapto_headshape"),out ok2);
   if(!ok||!ok2||!ImageConversion.LoadImage(tex,png,false))return;
   float sy=(head.m13-hip.m13)/dy,sx=Mathf.Sign(head.m00)*Mathf.Abs(sy);
   obj.transform.position=new Vector3(hip.m03+(54-x)*sx,hip.m13+(y-108)*sy,c.transform.position.z-.12f);
   obj.transform.localScale=new Vector3(sx,sy,1);
   sr.enabled=true;
  }
  public void Hide(){if(next==0)return;sr.enabled=false;next=0;rd.BaseStream.Position=0;}
  public void Dispose(){
   rd.Dispose();sr.enabled=false;UnityEngine.Object.Destroy(obj);UnityEngine.Object.Destroy(sp);UnityEngine.Object.Destroy(tex);
  }
}
}
