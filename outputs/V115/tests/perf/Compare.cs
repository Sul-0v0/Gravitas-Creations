using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;

// Actual release decoders, each bound to the resources of its own DLL. Build
// delegates only once so no reflection allocations appear in timed sections.
sealed class Decoder {
    public readonly string Label;
    public readonly bool Reusable;
    public readonly Func<string,byte[],IDisposable> New;
    public readonly Func<IDisposable,byte[]> Data;
    public readonly Func<IDisposable,int> Count;
    public readonly Func<IDisposable,int,bool> Seek;
    public Decoder(string path,string label) {
        Label=label;
        var asm=Assembly.Load(File.ReadAllBytes(path));
        var type=asm.GetType("Solemn.FrameStream",true);
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        var key=Expression.Parameter(typeof(string));
        var pixels=Expression.Parameter(typeof(byte[]));
        var target=Expression.Parameter(typeof(IDisposable));
        var obj=Expression.Convert(target,type);
        var frame=Expression.Parameter(typeof(int));
        var ctor=type.GetConstructor(flags,null,new Type[]{typeof(string),typeof(byte[])},null);
        Reusable=ctor!=null;
        var factory=Reusable?Expression.New(ctor,key,pixels):Expression.New(type.GetConstructor(flags,null,new Type[]{typeof(string)},null),key);
        New=Expression.Lambda<Func<string,byte[],IDisposable>>(factory,key,pixels).Compile();
        Data=Expression.Lambda<Func<IDisposable,byte[]>>(Expression.PropertyOrField(obj,"Pixels"),target).Compile();
        Count=Expression.Lambda<Func<IDisposable,int>>(Expression.PropertyOrField(obj,"Count"),target).Compile();
        Seek=Expression.Lambda<Func<IDisposable,int,bool>>(Expression.Call(obj,type.GetMethod("Seek",flags),frame),target,frame).Compile();
        Console.WriteLine("{0} {1} {2} shared-canvas={3}",label,path,asm.ManifestModule.ModuleVersionId,Reusable);
    }
}

static class Compare {
    const int Size=660*510*4;
    static readonly string[] Keys={"printer","load","ready","idle","happy","curious","wink","sleepy"};
    static readonly string[] Faces={"idle","happy","idle","curious","idle","wink","idle","sleepy"};
    static readonly int[] Jumps={0,17,119,123,192,215,277,359,374,421,494,495,572,597,616,652,716,120,59,60,364,19,682,0};
    static long checksum;
    [DllImport("msvcrt.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int memcmp(byte[] a,byte[] b,UIntPtr size);
    static void Require(bool cond,string why) {if(!cond)throw new InvalidOperationException(why);}
    static void Equal(byte[] x,byte[] y,string name,int n) {
        Require(x.Length==Size&&y.Length==Size,"wrong texture size");
        if(memcmp(x,y,(UIntPtr)Size)==0)return;
        for(int i=0;i<Size;i++)if(x[i]!=y[i])throw new Exception(name+" frame "+n+" at byte "+i+": "+x[i]+" vs "+y[i]);
    }
    static void Validate(Decoder a,Decoder b) {
        int frames=0,other=0;
        byte[] canvas=new byte[Size];
        for(int i=0;i<canvas.Length;i++)canvas[i]=0x93;
        foreach(string key in Keys) {
            using(var x=a.New(key,null))
            using(var y=b.New(key,canvas)){
                int count=a.Count(x);
                Require(count==b.Count(y),key+" count");
                if(b.Reusable)Require(Object.ReferenceEquals(canvas,b.Data(y)),"canvas not reused");
                var seq=new List<int>();
                for(int n=0;n<count;n++)seq.Add(n);
                frames+=count;
                foreach(int n in Jumps)seq.Add(n%count);
                seq.AddRange(new[]{count-1,0,count-1,0,1,0});
                foreach(int n in seq){
                    bool original=a.Seek(x,n),candidate=b.Seek(y,n);
                    Require(original==candidate,key+" dirty flag "+n);
                    Equal(a.Data(x),b.Data(y),key,n);
                    Require(!b.Seek(y,n),key+" duplicate frame marked dirty");
                    Equal(a.Data(x),b.Data(y),key,n);
                }
                other+=seq.Count-count;
                Console.WriteLine("OK {0}: {1} sequential + {2} seeks with repeated calls",key,count,seq.Count-count);
            }
        }
        Console.WriteLine("PASS all RGBA bytes + dirty flags: {0} sequential, {1} jumps, {2} repeat calls",frames,other,frames+other);
        using(var x=a.New("printer",null))
        using(var y=b.New("printer",canvas))
        using(var z=b.New("printer",new byte[Size])){
            for(int i=0;i+1<Jumps.Length;i+=2){
                b.Seek(y,Jumps[i]);b.Seek(z,Jumps[i+1]);
                a.Seek(x,Jumps[i]);Equal(a.Data(x),b.Data(y),"left machine",Jumps[i]);
                a.Seek(x,Jumps[i+1]);Equal(a.Data(x),b.Data(z),"right machine",Jumps[i+1]);
            }
        }
        Console.WriteLine("PASS two independent printers");
    }
    static void Touch(Decoder d,IDisposable p,int n){
        if(d.Seek(p,n))checksum+=d.Data(p)[Size/2+3]+1;
    }
    static void Run(Decoder d,string test,byte[] buffer) {
        switch(test){
            case "steady":
                using(var p=d.New("printer",buffer)){
                    int count=d.Count(p);
                    for(int i=0;i<count;i++)Touch(d,p,i);
                }
                break;
            case "faces":
                // Isolate stream switches. One imported frame per transition.
                for(int k=0;k<8;k++)foreach(string name in Faces){
                    using(var f=d.New(name,buffer))Touch(d,f,0);
                }
                break;
            case "idle-loop":
                // Eight consecutive idle expressions, each held for 160 ticks.
                foreach(string name in Faces){
                    using(var f=d.New(name,buffer)){
                        int last=d.Count(f)-1;
                        for(int n=0;n<160;n++)Touch(d,f,Math.Min(n,last));
                    }
                }
                break;
            case "ready-loop":
                using(var f=d.New("ready",buffer)){
                    for(int n=0;n<480;n++)Touch(d,f,n%60);
                }
                break;
            case "jumps":
                using(var p=d.New("printer",buffer))foreach(int n in Jumps)Touch(d,p,n);
                break;
            case "visible":
                // An explicit simulation of three camera visits. Both versions
                // receive the same 128 visible frames. Compare to full 'steady'
                // to isolate the potential impact of suppressing offscreen work.
                using(var p=d.New("printer",buffer)){
                    for(int n=0;n<717;n++){
                        if(n<36 || (n>=285&&n<320) || n>=660)Touch(d,p,n);
                    }
                }
                break;
        }
    }
    static void Measure(Decoder[] list,int rounds,string test) {
        var canvas=new byte[Size];
        double[][] elapsed=new double[list.Length][];
        long[][] bytes=new long[list.Length][];
        var sw=new Stopwatch();
        for(int j=0;j<list.Length;j++){
            elapsed[j]=new double[rounds];bytes[j]=new long[rounds];
            Run(list[j],test,canvas);
        }
        for(int i=0;i<rounds;i++){
            for(int k=0;k<list.Length;k++){
                int j=(k+i)%list.Length;
                GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                sw.Restart();
                Run(list[j],test,canvas);
                sw.Stop();
                bytes[j][i]=GC.GetAllocatedBytesForCurrentThread()-allocated;
                elapsed[j][i]=sw.Elapsed.TotalMilliseconds;
            }
        }
        for(int j=0;j<list.Length;j++){
            Array.Sort(elapsed[j]);Array.Sort(bytes[j]);
            Console.WriteLine("{0,-10} {1,-10} median-ms {2,9:F2} allocated-bytes {3,12} min-ms {4,9:F2} max-ms {5,9:F2}",
                test,list[j].Label,elapsed[j][rounds/2],bytes[j][rounds/2],elapsed[j][0],elapsed[j][rounds-1]);
        }
    }
    static int Main(string[] args){
        try{
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            int rounds=int.Parse(args[0]);
            Console.WriteLine("Offline .NET Framework x64, {0} rounds, {1} bytes per preallocated reusable canvas",rounds,Size);
            var a=new Decoder(args[1],"baseline");
            Decoder[] list={a};
            if(args.Length>2){
                var b=new Decoder(args[2],"candidate");
                Validate(a,b);
                list=new Decoder[]{a,b};
            }
            foreach(string key in new[]{"steady","faces","idle-loop","ready-loop","jumps","visible"})Measure(list,rounds,key);
            Console.WriteLine("checksum={0}",checksum);
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
