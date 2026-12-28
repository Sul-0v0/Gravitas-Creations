using System;
using System.IO;
using System.Collections.Generic;
using System.IO.Compression;
namespace Solemn {
 // Accessed only by the main thread. The clip directory and small, immutable
 // idle patches are shared; each machine owns a single writable RGBA canvas.
 sealed class FrameStream:IDisposable{
  const int Canvas=660*510*4, KeyInterval=60;
  sealed class Index {
   internal readonly int[] offsets,sizes;
   internal readonly byte[][] patches;
   internal Index(Stream stream,bool cache){
    var pos=new List<int>();
    var lengths=new List<int>();
    using(var rd=new BinaryReader(stream)){
     while(stream.Position<stream.Length){
      int size=rd.ReadInt32(),packed=rd.ReadInt32();
      if(size<0||size>Canvas+8||packed<0||packed>stream.Length-stream.Position)
       throw new InvalidDataException("Invalid machine frame");
      pos.Add((int)stream.Position);
      lengths.Add(packed==0?0:size);
      stream.Position+=packed;
     }
    }
    offsets=pos.ToArray();sizes=lengths.ToArray();
    if(cache)patches=new byte[offsets.Length][];
   }
  }
  static readonly Dictionary<string,Index> catalog=new Dictionary<string,Index>();
  static readonly byte[] scratch=new byte[Canvas+8];
  static byte[] idleBase;
  // A random seek in the large work clip replays at most 12 patches. Store
  // just the index and reference image globally. A reader and decompressor
  // are private to the active machine, even if other machines run in sync.
  sealed class WorkIndex {
   internal const int Span=12;
   internal readonly int[] lengths=new int[717];
   internal readonly long[] offsets=new long[(717+Span-1)/Span];
   internal readonly byte[] first=new byte[Canvas];
   internal WorkIndex(Stream s){
    using(var rd=new BinaryReader(s)){
     if(rd.ReadInt32()!=0x31305053||rd.ReadInt32()!=lengths.Length||rd.ReadInt32()!=Span)
      throw new InvalidDataException("Unexpected work clip");
     for(int i=0;i<lengths.Length;i++){
      int v=rd.ReadInt32();
      if(v<0||(v>>1)>scratch.Length)throw new InvalidDataException("Invalid patch length");
      lengths[i]=v;
     }
     int bytes=rd.ReadInt32();
     long end=s.Position+bytes;
     if(bytes<=0||end>s.Length)throw new InvalidDataException("Short work header");
     using(var z=new DeflateStream(s,CompressionMode.Decompress,true))Read(z,first,Canvas);
     s.Position=end;
     for(int i=0;i<offsets.Length;i++){
      int size=rd.ReadInt32();
      if(size<=0||size>s.Length-s.Position)throw new InvalidDataException("Invalid block");
      offsets[i]=s.Position;s.Position+=size;
     }
     if(s.Position!=s.Length)throw new InvalidDataException("Work clip length");
    }
   }
  }
  static WorkIndex work;
  DeflateStream inflater;
  readonly Index index;
  Stream input;
  public readonly string Key;
  public readonly byte[] Pixels;
  public int Count {get{return index==null?work.lengths.Length:index.sizes.Length;}}
  int current=-1;
  public FrameStream(string key):this(key,null){}
  public FrameStream(string key,byte[] canvas){
   Key=key;
   Pixels=canvas??new byte[Canvas];
   if(Pixels.Length!=Canvas)throw new ArgumentException("Wrong machine canvas size");
   if(key=="printer"){
    if(work==null)work=new WorkIndex(Open());
    return;
   }
   if(!catalog.TryGetValue(key,out index)){
    index=new Index(Open(),key!="load");
    catalog.Add(key,index);
   }
  }
  Stream Open(){return typeof(FrameStream).Assembly.GetManifestResourceStream(Key+".frames");}
  void Inflate(int n,byte[] data){
   if(input==null)input=Open();
   input.Position=index.offsets[n];
   using(var z=new DeflateStream(input,CompressionMode.Decompress,true))Read(z,data,index.sizes[n]);
  }
  static void Read(DeflateStream z,byte[] data,int length){
   for(int q=0;q<length;){
    int count=z.Read(data,q,length-q);
    if(count==0)throw new EndOfStreamException();
    q+=count;
   }
  }
  bool SeekWork(int n){
   bool changed=current<0||n<current;
   for(int i=current+1;i<=n&&!changed;i++)changed=(work.lengths[i]&1)!=0;
   int group=n/WorkIndex.Span;
   if(inflater==null||n<current||group!=current/WorkIndex.Span){
    if(inflater!=null)inflater.Dispose();
    if(input==null)input=Open();
    input.Position=work.offsets[group];
    inflater=new DeflateStream(input,CompressionMode.Decompress,true);
    Buffer.BlockCopy(work.first,0,Pixels,0,Canvas);
    current=group*WorkIndex.Span-1;
   }
   while(current<n){
    int len=work.lengths[++current]>>1;
    Read(inflater,scratch,len);
    Apply(scratch,len);
   }
   return changed;
  }
  // The faces and ready screen have a common body. For their infrequent
  // keyframes remember only the differing parts of each row, once per clip.
  static byte[] KeyPatch(){
   if(BitConverter.ToInt32(scratch,0)!=0||BitConverter.ToInt32(scratch,4)!=Canvas)
    throw new InvalidDataException("Incomplete machine keyframe");
   if(idleBase==null){
    idleBase=new byte[Canvas];Buffer.BlockCopy(scratch,8,idleBase,0,Canvas);
    return new byte[0];
   }
   using(var output=new MemoryStream())
   using(var writer=new BinaryWriter(output)){
    const int row=660*4;
    for(int start=0;start<Canvas;start+=row){
     int a=start,b=start+row;
     while(a<b&&idleBase[a]==scratch[a+8])a++;
     if(a==b)continue;
     while(b>a&&idleBase[b-1]==scratch[b+7])b--;
     writer.Write(a);writer.Write(b-a);writer.Write(scratch,8+a,b-a);
    }
    return output.ToArray();
   }
  }
  void Apply(byte[] data,int size){
   for(int q=0;q<size;){
    int dst=BitConverter.ToInt32(data,q),len=BitConverter.ToInt32(data,q+4);
    Buffer.BlockCopy(data,q+8,Pixels,dst,len);q+=8+len;
   }
  }
  public bool Seek(int n){
   if(current==n)return false;
   if(index==null)return SeekWork(n);
   if(n<current||n/KeyInterval!=current/KeyInterval)current=n/KeyInterval*KeyInterval-1;
   bool changed=false;
   while(current<n){
    int i=++current,size=index.sizes[i];
    if(size==0)continue;
    if(index.patches==null){
     Inflate(i,scratch);Apply(scratch,size);
    }else{
     bool key=i%KeyInterval==0;
     byte[] data=index.patches[i];
     if(data==null){
      if(key){Inflate(i,scratch);data=KeyPatch();}
      else{data=new byte[size];Inflate(i,data);}
      index.patches[i]=data;
     }
     if(key)Buffer.BlockCopy(idleBase,0,Pixels,0,Canvas);
     Apply(data,data.Length);
    }
    changed=true;
   }
   return changed;
  }
  public void Dispose(){
   if(inflater!=null)inflater.Dispose();
   if(input!=null)input.Dispose();
  }
 }
}
