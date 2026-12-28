using System;
using System.IO;
using System.IO.Compression;
namespace Solemn {
 // The active frame remains the source of geometry, including the tray and print.
 // Each record contains only the changes needed to extinguish lights, remove
 // extrusion and motion blur, and paint the LCD at its current transform.
 static class PausedFrame {
  static readonly byte[] panels=Read("screens.bin",true);
  static readonly byte[] edits=Read("halt.bin",false);
  static byte[] Read(string name,bool compressed){
   using(var s=typeof(PausedFrame).Assembly.GetManifestResourceStream(name))
   using(var b=new BinaryReader(s)){
    if(!compressed)return b.ReadBytes((int)s.Length);
    byte[] data=new byte[b.ReadInt32()];
    using(var z=new DeflateStream(s,CompressionMode.Decompress)){
     for(int i=0;i<data.Length;){
      int count=z.Read(data,i,data.Length-i);
      if(count==0)throw new EndOfStreamException();
      i+=count;
     }
    }
    return data;
   }
  }
  internal static byte[] Render(byte[] live,int n,string mode){
   var result=(byte[])live.Clone();
   if(n>=0){
    int first=BitConverter.ToInt32(edits,n*4),end=BitConverter.ToInt32(edits,n*4+4);
    if(first<end){
     using(var mem=new MemoryStream(edits,first,end-first,false))
     using(var z=new DeflateStream(mem,CompressionMode.Decompress))
     using(var b=new BinaryReader(z)){
      for(int low=z.ReadByte();low!=-1;low=z.ReadByte()){
       int dst=low|(b.ReadByte()<<8)|(b.ReadByte()<<16)|(b.ReadByte()<<24);
       int len=b.ReadInt32();
       while(len>0){
        int count=b.Read(result,dst,len);
        if(count<=0)throw new EndOfStreamException();
        dst+=count;len-=count;
       }
      }
     }
    }
   }
   int variant=mode=="away2"?1:mode=="away3"?2:0;
   int start=717*6+BitConverter.ToUInt16(panels,2*(717*variant+Math.Max(0,n)))*86*66*4;
   for(int y=0;y<66;y++)
    Buffer.BlockCopy(panels,start+344*y,result,((509-312-y)*660+71)*4,344);
   return result;
  }
 }
}

