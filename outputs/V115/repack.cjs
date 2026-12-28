// Re-encode the original 717 RGBA frames as independent groups of 12.
// The first patch in each group uses the shared reference. Other patches
// refer to the preceding frame. Preserve the original refresh bit separately.
const fs=require('fs'),z=require('zlib'),path=require('path');
const src=fs.readFileSync(path.join(__dirname,'printer.frames'));
const K=12,N=660*510*4,can=Buffer.alloc(N),out=[],sizes=[],gap=6;
function num(v){const b=Buffer.alloc(4);b.writeInt32LE(v);return b}
function def(b){return z.deflateRawSync(b,{level:6})}
const prior=Buffer.alloc(N),tmp=Buffer.alloc(2*N),p=new Uint32Array(can.buffer,can.byteOffset,N/4);
function diff(b){
 const prev=new Uint32Array(b.buffer,b.byteOffset,N/4);
 let q=0;
 for(let i=0;i<p.length;){
  while(i<p.length&&p[i]===prev[i])i++;
  if(i>=p.length)break;
  let start=i,last=i++;
  while(i<p.length&&i-last<=gap){if(p[i]!==prev[i])last=i;i++}
  tmp.writeInt32LE(4*start,q);tmp.writeInt32LE(4*(last+1-start),q+4);q+=8;
  q+=can.copy(tmp,q,4*start,4*(last+1));
 }
 return Buffer.from(tmp.subarray(0,q));
}
let block=[],base,total=0,max=0;
function group(){if(!block.length)return;let buf=def(Buffer.concat(block));out.push(num(buf.length),buf);block=[];}
for(let i=0,n=0;i<src.length;n++){
 let raw=src.readInt32LE(i),packed=src.readInt32LE(i+4);i+=8;
 if(packed){
  const d=z.inflateRawSync(src.subarray(i,i+packed));if(d.length!==raw)throw Error();
  for(let q=0;q<raw;){let a=d.readInt32LE(q),b=d.readInt32LE(q+4);q+=8;d.copy(can,a,q,q+b);q+=b}
 }
 i+=packed;
 if(!n){base=Buffer.from(can);let f=def(base);out.push(num(f.length),f)}
 if(n%K===0)group();
 const bytes=diff(n%K===0?base:prior);
 can.copy(prior);block.push(bytes);
 sizes.push(num(bytes.length*2+(packed?1:0)));
 total+=bytes.length;max=Math.max(max,bytes.length);
}
group();
if(sizes.length!==717||max>N+8)throw Error('Unexpected machine clip');
const result=Buffer.concat([Buffer.from('SP01'),num(sizes.length),num(K),...sizes,...out]);
fs.writeFileSync(path.join(__dirname,'printer.packed'),result);
console.log({frames:sizes.length,K,gap,old:src.length,now:result.length,raw:total,max});
