using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace HarmonyLib {
 public class HarmonyPatch:Attribute {
  public HarmonyPatch(Type t,string m){}
 }
}
namespace UnityEngine {
 public static class Debug {
  public static void Log(string line){}
  public static void LogWarning(string line){}
 }
}
public class KAnimFile {public string homedirectory;}
namespace Solemn {
 public static class Entry { public static byte[] Data; }
 public static class Check {
  static string Home="Assets/anim/base/human/anim_interacts_fabricator_generic";
  static MethodInfo hook=typeof(Append).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static);
  static void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
  static int checks;
  static void Pass(string name){ Console.WriteLine("ok: "+name);checks++; }
  static byte[] Patch(byte[] raw,string path){
   object[] args={new KAnimFile(){homedirectory=path},raw};
   hook.Invoke(null,args);return (byte[])args[1];
  }
  static byte[] Change(byte[] raw,int pos,int value){
   var b=(byte[])raw.Clone();BitConverter.GetBytes(value).CopyTo(b,pos);return b;
  }
  static bool Same(byte[] a,byte[] b){
   if(a.Length!=b.Length)return false;
   for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
   return true;
  }
  static void Skip(byte[] raw,string path,string reason){
   var copy=(byte[])raw.Clone();
   Assert(ReferenceEquals(Patch(raw,path),raw)&&Same(raw,copy),reason);
   Pass(reason);
  }
  static int Read(byte[] b,int p){return BitConverter.ToInt32(b,p);}
  static int ClipsEnd(byte[] raw){
   int p=20;
   for(int j=0;j<Read(raw,16);j++){
    p+=Read(raw,p)+12;
    int n=Read(raw,p);p+=4;
    for(int k=0;k<n;k++)p+=20+Read(raw,p+16)*60;
   }
   return p;
  }
  static int Find(byte[] b,string text){
   var key=Encoding.ASCII.GetBytes(text);
   for(int i=4;i<=b.Length-key.Length;i++){
    if(b[i]!=key[0]||Read(b,i-4)!=key.Length)continue;
    int k=1;while(k<key.Length&&b[i+k]==key[k])k++;
    if(k==key.Length)return i;
   }
   throw new Exception("Missing "+text);
  }
  static byte[] Native(string data){
   var b=File.ReadAllBytes(Path.Combine(data,"sharedassets0.assets"));
   int p=Find(b,"anim_interacts_fabricator_generic_kanim");
   int q=Find(b,Home);
   Assert(q-p>0&&q-p<256,"serialized KAnimFile home mismatch");
   int start=Find(b,"anim_interacts_fabricator_generic_anim");
   int off=(start+"anim_interacts_fabricator_generic_anim".Length+3)/4*4;
   int size=Read(b,off);byte[] raw=new byte[size];Buffer.BlockCopy(b,off+4,raw,0,size);
   Assert(size==299356&&Read(raw,0)==0x4d494e41,"test target must be known game layout");
   return raw;
  }
  public static void Main(string[] args){
   byte[] raw=Native(args[0]);Pass("actual serialized KAnimFile directory and ANIM bytes");
   var asm=Assembly.LoadFile(Path.GetFullPath(Path.Combine(args[1],"Mod/SolemnCreations.dll")));
   var old=asm.GetType("Solemn.Append").GetMethod("Join");
   Entry.Data=File.ReadAllBytes(Path.Combine(args[1],"pose.bin"));
   int off=24+Read(Entry.Data,16);
   BitConverter.GetBytes(735/23.25f).CopyTo(Entry.Data,off);
   var pose=(byte[])Entry.Data.Clone();var untouched=(byte[])raw.Clone();
   var expected=(byte[])old.Invoke(null,new object[]{raw,Entry.Data});
   var joined=Patch(raw,Home);
   Assert(Same(joined,expected)&&Same(untouched,raw)&&Same(pose,Entry.Data),"original differs");
   Pass("V115 released Join identical across all "+joined.Length+" output bytes, input arrays intact");
   Assert(Same(Patch(raw,null),expected),"no path");
   Pass("stripped directory with exact known original");
   Skip(raw,Home+"_other","foreign path, exact original bytes");
   var edit=Change(raw,47,Read(raw,47)^1);
   Skip(edit,null,"stripped directory with modified bytes");
   var fresh=Patch(edit,Home);
   Assert(fresh[47]==edit[47]&&!Same(fresh,joined),"reloaded bytes cached");
   Pass("updated pose with identical size is not stale");
   Skip(joined,Home,"already appended");
   Skip(Change(raw,0,123),Home,"unsupported magic");
   Skip(Change(raw,4,6),Home,"unsupported format");
   Skip(Change(raw,8,Read(raw,8)-1),Home,"element count mismatch");
   Skip(Change(raw,12,Read(raw,12)+1),Home,"frame count mismatch");
   Skip(Change(raw,16,int.MaxValue),Home,"impossible clip count");
   Skip(Change(raw,20,int.MaxValue),Home,"bad name size");
   Skip(Change(raw,35,0),Home,"unexpected root bank");
   Skip(Change(raw,43,int.MaxValue),Home,"bad frame total");
   Skip(Change(raw,63,int.MaxValue),Home,"bad frame element count");
   Skip(Change(raw,24,0),Home,"missing required clip");
   Skip(Change(raw,ClipsEnd(raw)+4,int.MaxValue),Home,"bad symbol table count");
   var conflict=(byte[])raw.Clone();conflict[Find(conflict,"pelvis")]=(byte)'z';
   Skip(conflict,Home,"symbol collision");
   var truncated=(byte[])raw.Clone();Array.Resize(ref truncated,raw.Length-1);
   Skip(truncated,Home,"truncated symbol table");
   var more=Change(raw,12,Read(raw,12)+1);
   more=Change(more,43,Read(raw,43)+1);
   var inserted=new byte[more.Length+20];
   Buffer.BlockCopy(more,0,inserted,0,47);Buffer.BlockCopy(more,47,inserted,67,more.Length-47);
   Assert(Same(Patch(inserted,Home),(byte[])old.Invoke(null,new object[]{inserted,Entry.Data})),"new frame");
   Pass("updated source with a different frame count and length");
   byte[] added;
   using(var stream=new MemoryStream())
   using(var w=new BinaryWriter(stream)){
    var n=Encoding.ASCII.GetBytes("other_mod_clip");
    w.Write(raw,0,12);w.Write(Read(raw,12)+1);w.Write(4);w.Write(n.Length);w.Write(n);
    w.Write(1234);w.Write(20f);w.Write(1);w.Write(new byte[20]);
    w.Write(raw,20,raw.Length-20);
    added=stream.ToArray();
   }
   var appended=Patch(added,Home);
   Assert(Read(appended,16)==5&&Read(appended,ClipsEnd(added)+16)==unchecked((int)0x83ab417d),"other clip");
   int end=ClipsEnd(added);
   for(int i=20;i<end;i++)Assert(added[i]==appended[i],"other clip changed");
   Pass("another mod's leading clip, reordered variable offsets and root preserved");
   Console.WriteLine(checks+" compatibility checks passed");
  }
 }
}
