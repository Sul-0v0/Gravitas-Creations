using System;
using System.IO;
using System.IO.Compression;
namespace Solemn {
 // Only used during deceleration and re-engagement. All painting and the
 // immediately following synchronous Unity texture upload run on the main thread.
 internal static class ReelPixels {
  const int Side=160,X=450,Y=148,Area=Side*Side,Hi=320,Square=Hi*Hi;
  const int First=ReelMotion.First,Last=ReelMotion.Last;
  struct Source {
   internal float hub,coil,sway,blur;
   internal int offset,length;
  }
  static readonly Source[] frames=new Source[Last+1];
  static readonly uint[] atlas=new uint[4*Square];
  static readonly uint[] plate=new uint[3*Area];
  static readonly byte[] temp=new byte[3*Area*4];
  static readonly byte[] canvas=new byte[660*510*4];
  static int cached=-1;
  static Stream Open(){return typeof(ReelPixels).Assembly.GetManifestResourceStream("reel.bin");}
  static void Expand(Stream s,uint[] dest){
   using(var z=new DeflateStream(s,CompressionMode.Decompress,true)){
    int bytes=dest.Length*4;
    for(int i=0;i<bytes;){
     int got=z.Read(temp,0,Math.Min(temp.Length,bytes-i));
     if(got<=0)throw new EndOfStreamException("Missing reel pixels");
     Buffer.BlockCopy(temp,0,dest,i,got);
     i+=got;
    }
   }
  }
  static ReelPixels(){
   using(var s=Open())using(var b=new BinaryReader(s)){
    if(b.ReadInt32()!=0x31505352||b.ReadInt32()!=First||b.ReadInt32()!=Last)throw new InvalidDataException("Reel clip");
    int bytes=b.ReadInt32();
    for(int i=First;i<=Last;i++){
     frames[i]=new Source{hub=b.ReadSingle(),coil=b.ReadSingle(),sway=b.ReadSingle(),blur=b.ReadSingle(),
        offset=b.ReadInt32(),length=b.ReadInt32()};
    }
    if(s.Position+bytes!=frames[First].offset||frames[Last].offset+frames[Last].length!=s.Length)throw new InvalidDataException("Reel index");
    Expand(s,atlas);
   }
  }
  // Sample the real drive curve. At start-up the unplugged wheel cannot
  // continue to accelerate, so also cap its travel by its incoming tangent.
  internal static void Angles(int n,ReelPose pose,out double hub,out double coil,out int blur){
   double extra=pose.Advance/256.0;
   double at=Math.Min(Last,n+extra);
   int i=(int)at,j=Math.Min(Last,i+1);
   double f=at-i;
   Source a=frames[i],b=frames[j],now=frames[n],prev=frames[n-1];
   hub=Math.Max(now.hub+(now.hub-prev.hub)*extra,a.hub+(b.hub-a.hub)*f);
   coil=Math.Max(now.coil+(now.coil-prev.coil)*extra,a.coil+(b.coil-a.coil)*f);
   blur=(int)Math.Round(Math.Min(now.blur,a.blur+(b.blur-a.blur)*f)*pose.Speed*256/255.0);
  }
  // The data is premultiplied RGBA. Interpolate two byte lanes at once.
  const uint Pair=0x00ff00ffu;
  static uint Mix(uint a,uint b,int q){
   uint t=(uint)q,u=256u-t;
   return ((((a&Pair)*u+(b&Pair)*t)>>8)&Pair)|((((a>>8)&Pair)*u+((b>>8)&Pair)*t)&0xff00ff00u);
  }
  static uint Over(uint bottom,uint top){
   if(top==0)return bottom;
   uint a=top>>24;
   if(a==255)return top;
   uint t=256-a-(a>>7);
   return top+((((bottom&Pair)*t)>>8)&Pair)+((((bottom>>8)&Pair)*t)&0xff00ff00u);
  }
  static uint Pixel(int p,int x,int y){
   return Mix(Mix(atlas[p],atlas[p+1],x),Mix(atlas[p+Hi],atlas[p+Hi+1],x),y);
  }
  static uint Sample(int plane,int x,int y,int mix){
   int at=plane+(y>>8)*Hi+(x>>8);
   x&=255;y&=255;
   if(mix==0)return Pixel(at,x,y);
   if(mix==256)return Pixel(at+Square,x,y);
   return Mix(Pixel(at,x,y),Pixel(at+Square,x,y),mix);
  }
  internal static byte[] Render(byte[] live,int n,ReelPose pose){
   if(!pose.Active||n<=First||n>=Last)return live;
   Source source=frames[n];
   if(cached!=n){
    using(var s=Open()){
     s.Position=source.offset;
     Expand(s,plate);
    }
    cached=n;
   }
   double hub,coil;
   int blur;
   Angles(n,pose,out hub,out coil,out blur);
   const double rad=Math.PI/180;
   double cr=Math.Cos(source.sway*rad),sr=Math.Sin(source.sway*rad);
   double cx=69+10.5*cr+90*sr-.5,cy=170+10.5*sr-90*cr-.5;
   double ca=(source.sway+coil)*rad,ha=(source.sway+hub)*rad;
   double c0=Math.Cos(ca)*512,c1=Math.Sin(ca)*512,h0=Math.Cos(ha)*512,h1=Math.Sin(ha)*512;
   const int center=(Hi-1)*128;
   Buffer.BlockCopy(live,0,canvas,0,live.Length);
   for(int y=0;y<Side;y++){
    double dy=y-cy,sq=75*75-dy*dy;
    if(sq<=0)continue;
    double width=Math.Sqrt(sq);
    int from=(int)Math.Ceiling(cx-width),end=(int)(cx+width);
    int dst=((509-Y-y)*660+X+from)*4,p=y*Side+from;
    for(int x=from;x<=end;x++,p++,dst+=4){
     uint color=plate[p];
     if((color>>24)!=255)continue;
     double dx=x-cx;
     if(dx*dx+dy*dy<61*61)color=Over(color,Sample(0,(int)(center+dx*c0+dy*c1),(int)(center+dy*c0-dx*c1),blur));
     color=Over(color,plate[p+Area]);
     color=Over(color,Sample(2*Square,(int)(center+dx*h0+dy*h1),(int)(center+dy*h0-dx*h1),blur));
     color=Over(color,plate[p+Area*2]);
     canvas[dst]=(byte)color;canvas[dst+1]=(byte)(color>>8);canvas[dst+2]=(byte)(color>>16);canvas[dst+3]=255;
    }
   }
   return canvas;
  }
 }
}
