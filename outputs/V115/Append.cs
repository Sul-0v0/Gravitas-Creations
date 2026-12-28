using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Solemn {
 [HarmonyPatch(typeof(KAnimFile),"get_animBytes")]
 static class Append {
  const string Home="Assets/anim/base/human/anim_interacts_fabricator_generic";
  const string PrivateClip="keepsake_v85";
  const int Interacts=unchecked((int)0x83ab417d);

  static void Postfix(KAnimFile __instance,ref byte[] __result){
   if(ReferenceEquals(__instance,null)||__result==null||Entry.Data==null)return;
   // homedirectory is serialized on KAnimFile and can be read without a call
   // into Unity's Object.name getter on a loader thread.
   var path=__instance.homedirectory;
   if(!String.Equals(path,Home,StringComparison.Ordinal)){
    // Some loaders strip the asset directory. In that case only accept the
    // exact known vanilla bytes, never a size signature by itself.
    if(!String.IsNullOrEmpty(path)||__result.Length!=299356)return;
    try{
     using(var sha=System.Security.Cryptography.SHA256.Create()){
      if(Convert.ToBase64String(sha.ComputeHash(__result))!="E5It0oi1UOlRrnTP9CuULkc+3z/Piw/kdcpkQrU9+ZE=")return;
     }
    }catch(Exception){return;}
   }
   try{
    var result=Join(__result,Entry.Data);
    if(ReferenceEquals(result,__result))return;
    __result=result;
    Debug.Log("[Solemn118] appended "+result.Length);
   }catch(Exception ex){
    Debug.LogWarning("[Solemn118] Leaving unsupported fabricator animation intact: "+ex.Message);
   }
  }

  static byte[] Name(BinaryReader b){
   int size=b.ReadInt32();
   if(size<0||size>4096||size>b.BaseStream.Length-b.BaseStream.Position)
    throw new InvalidDataException("Bad animation name length");
   return b.ReadBytes(size);
  }
  static void Symbols(BinaryReader b,Dictionary<int,byte[]> table){
   int count=b.ReadInt32();
   if(count<0||count>(b.BaseStream.Length-b.BaseStream.Position)/8)
    throw new InvalidDataException("Bad animation symbol count");
   for(int i=0;i<count;i++){
    int key=b.ReadInt32();var value=Name(b);byte[] old;
    if(table.TryGetValue(key,out old)){
     if(old.Length!=value.Length)throw new InvalidDataException("Symbol collision");
     for(int k=0;k<old.Length;k++)if(old[k]!=value[k])throw new InvalidDataException("Symbol collision");
    }else table.Add(key,value);
   }
   if(b.BaseStream.Position!=b.BaseStream.Length)throw new InvalidDataException("Unexpected animation table length");
  }
  // KAnimGroupFile consumes this asset at load time. Do not retain a copy
  // of the joined data, or return stale bytes after a mod or asset reload.
  public static byte[] Join(byte[] raw,byte[] extra){
   if(raw==null||raw.Length<20||BitConverter.ToInt32(raw,0)!=0x4d494e41||BitConverter.ToInt32(raw,4)!=5)
    return raw;
   using(var b=new BinaryReader(new MemoryStream(raw,false)))
   using(var x=new BinaryReader(new MemoryStream(extra,false))){
    int frames=x.ReadInt32(),elements=x.ReadInt32(),peak=x.ReadInt32(),size=x.ReadInt32();
    if(size<PrivateClip.Length+16||size>extra.Length-20||
       System.Text.Encoding.UTF8.GetString(Name(x))!=PrivateClip)
     throw new InvalidDataException("Unexpected printer pose");
    x.BaseStream.Position=16+size;
    b.BaseStream.Position=8;
    int parts=b.ReadInt32(),ticks=b.ReadInt32(),n=b.ReadInt32();
    if(n<3||n>raw.Length/16||parts<0||ticks<0)return raw;
    int required=0;
    for(int j=0;j<n;j++){
     var name=System.Text.Encoding.UTF8.GetString(Name(b));
     if(String.Equals(name,PrivateClip,StringComparison.OrdinalIgnoreCase))return raw;
     int bank=b.ReadInt32();
     int flag=name=="working_pre"?1:name=="working_loop"?2:name=="working_pst"?4:0;
     if(flag!=0&&(bank!=Interacts||(required&flag)!=0))return raw;
     required|=flag;
     b.ReadSingle();
     int len=b.ReadInt32();
     if(len<0||len>ticks)return raw;
     ticks-=len;
     for(int k=0;k<len;k++){
      b.BaseStream.Position+=16;
      int used=b.ReadInt32();
      if(used<0||used>parts||used>(raw.Length-b.BaseStream.Position)/60)return raw;
      b.BaseStream.Position+=60L*used;
      parts-=used;
     }
    }
    if(required!=7||parts!=0||ticks!=0)return raw;
    int end=(int)b.BaseStream.Position;
    int maxVisible=b.ReadInt32();
    var table=new Dictionary<int,byte[]>();
    Symbols(b,table);Symbols(x,table);
    using(var stream=new MemoryStream(checked(raw.Length+extra.Length)))
    using(var w=new BinaryWriter(stream)){
     w.Write(raw,0,8);
     w.Write(checked(BitConverter.ToInt32(raw,8)+elements));
     w.Write(checked(BitConverter.ToInt32(raw,12)+frames));
     w.Write(n+1);
     w.Write(raw,20,end-20);
     int offset=4+PrivateClip.Length;
     w.Write(extra,16,offset);w.Write(Interacts);
     w.Write(extra,20+offset,size-offset-4);
     w.Write(Math.Max(maxVisible,peak));w.Write(table.Count);
     foreach(var kv in table){w.Write(kv.Key);w.Write(kv.Value.Length);w.Write(kv.Value);}
     return stream.ToArray();
    }
   }
  }
 }
}
