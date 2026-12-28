// Original printer layers in the project only. No game character or atlas dependency.
const fs=require('node:fs'),path=require('node:path'),z=require('node:zlib'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../../..'), W=path.join(root,'work','graphics'), V=path.join(root,'outputs/V115'), out=path.join(root,'宣传片素材');
const join=(...p)=>path.join(...p), dir=f=>{fs.mkdirSync(f,{recursive:true});return f};
const {Resvg}=require(join(root,'work/package/resvgjs.win32-x64-msvc.node'));
const early=require(join(root,'work/art/display/controls.cjs'));
const here=process.cwd();process.chdir(join(root,'work'));
const {machine}=require(join(root,'work/motion48.cjs')),state=require(join(root,'work/state347.js'));
const {idle}=require(join(root,'work/art/idle/idle.cjs')),controls=require(join(root,'work/art/controls/controls.cjs')),gift=require(join(root,'work/art/body/gift.cjs'));
process.chdir(here);
const ranges={idle:60,happy:90,curious:82,wink:64,sleepy:100,load:120,ready:60,printer:717};
const taps=fs.readFileSync(join(V,'ButtonTap.cs'),'utf8'), hits=taps.match(/Hits=\{([\d,]+)\}/)[1].split(',').map(Number);
const tiles=z.inflateRawSync(Buffer.from(taps.match(/FromBase64String\("([^"]+)"\)/)[1],'base64'));
function stage(n){for(const f of hits)if(n>=f&&n<f+8)return n-f+1;return 0}
function* native(key){
 const b=fs.readFileSync(join(V,key+'.frames')),p=Buffer.alloc(660*510*4);let a=0;
 for(let n=0;n<ranges[key];n++){
  let size=b.readInt32LE(a+4);a+=8;
  if(size){
   let d=z.inflateRawSync(b.subarray(a,a+size));
   for(let k=0;k<d.length;){
    const at=d.readInt32LE(k),bytes=d.readInt32LE(k+4);
    d.copy(p,at,k+8,k+8+bytes);k+=8+bytes;
   }
  }
  a+=size;
  const q=Buffer.allocUnsafe(p.length);
  for(let j=0;j<510;j++)p.copy(q,j*2640,(509-j)*2640,(510-j)*2640);
  const f=key==='printer'?stage(n):0;
  if(f)for(let y=0;y<32;y++)tiles.copy(q,4*((395+y)*660+77),4096*f+y*128,4096*f+(y+1)*128);
  yield q;
 }
 assert.equal(a,b.length)
}
// Apply the same 8 stages as the packed button patch. Re-render from vector
// for the macro plates, then compare every stage to the actual native image.
function tap(svg,f){
 const [depth,light]=[[0,0],[.55,.8],[1,1],[.91,1],[.67,.95],[.38,.86],[.12,.72],[0,.47],[0,.19]][f];
 const wrap=s=>'<g transform="translate(21 '+(125+depth)+') scale(1 '+(1-.29*depth)+') translate(-21 -125)">'+s+'</g>';
 const rgb=[190,88,64].map((v,i)=>Math.round(v+([102,244,113][i]-v)*light));
 return svg.replace(/<ellipse data-part="1" cx="21" cy="125"[^>]+\/>/,s=>
  '<ellipse cx="21" cy="125.5" rx="4.6" ry="4.2" fill="#a0ff7a" opacity="'+(.2*light)+'" stroke="none"/>'+wrap(s.replace('#be5840','rgb('+rgb.join(',')+')')))
  .replace(/<path data-part="1" d="M19.5 124.7l1.3 -1"[^>]+\/>/,s=>wrap(s.replace('#f7c5a2',light>.6?'#efffe7':'#f7c5a2')))
}
const panel=/(<g id="screen"[^>]*><path [^>]*\/><path [^>]*\/>)[\s\S]*?(?=<\/g><g id="handle")/;
function scene(key,n){
 if(key==='load')return early.draw(state.frame('loading',n/60),-1);
 if(key==='ready'){
  let i=0;return scene('load',119).replace(/<circle cx="(23|28|33)" cy="103.5"[^>]+\/>/g,d=>{
    const t=Math.max(0,Math.min(1,(n-9*i++)/41));
    return d.replace('cy="103.5"','cy="'+(103.5-1.65*Math.sin(Math.PI*t)**2)+'"');
  });
 }
 if(key!=='printer')return early.draw(idle(key,n),-1);
 let k=n<588?n:n<652?588:Math.min(647,n-64);
 let s=(n<88?early:controls).draw(machine(k/2),k);
 if(n>=503)s=gift(s,Math.min(n,711));
 if(n>=591){
  const face=(n<712?controls.draw(machine(294),588):controls.draw(idle('idle',0),-1)).match(panel);
  s=s.replace(panel,(_,plate)=>plate+face[0].slice(face[1].length));
 }
 if(stage(n))s=tap(s,stage(n));return s;
}
function render(svg,scale=1){
 if(scale!==1)svg=svg.replace('width="660" height="510"','width="'+660*scale+'" height="'+510*scale+'"');
 return new Resvg(svg,JSON.stringify({font:{loadSystemFonts:false}})).render()
}
function plain(px){
 for(let k=0;k<px.length;k+=4){
  let a=px[k+3];if(!a||a===255)continue;
  for(let c=k;c<k+3;c++)px[c]=Math.min(255,Math.round(px[c]*255/a));
 }return px;
}
function report(test){
 const stats={};let ts=Date.now();
 for(let key of Object.keys(ranges)){
  let dif=0,total=0,groups=[],map={},i=-1;
  for(let q of native(key)){
   let n=++i;if(test&&![0,21,35,70,94,119,153,181,215,218,274,400,496,503,533,572,587,594,612,616,646,678,711,716].includes(n))continue;
   const s=scene(key,n),p=render(s),px=plain(p.pixels);total++;
   if(!px.equals(q)){
    let x0=660,x1=0,y0=510,y1=0,num=0,max=0;
    for(let j=0;j<px.length;j+=4)if(px.readUInt32LE(j)!==q.readUInt32LE(j)){
     let x=(j/4)%660,y=Math.floor(j/2640);num++;
     x0=Math.min(x0,x);y0=Math.min(y0,y);x1=Math.max(x1,x);y1=Math.max(y1,y);
     for(let c=0;c<4;c++)max=Math.max(max,Math.abs(px[j+c]-q[j+c]));
    }
    dif++;let box=[x0,y0,x1,y1].join(',');map[box]=(map[box]||0)+1;
    if(groups.length<5)groups.push([n,num,max,box]);
   }
   if(test&&[0,35,70,94,119,181,215,274,503,572,594,616,678].includes(n)){
    fs.writeFileSync(join(W,'qa',key+n+'.svg'),s);
    fs.writeFileSync(join(W,'qa',key+n+'.png'),render(s).asPng())
   }
  }
  console.log(key,total,dif,JSON.stringify(groups.slice(0,3)),Object.entries(map).sort((a,b)=>b[1]-a[1]).slice(0,1));
  stats[key]={dif,total,groups,map};
 }
 fs.writeFileSync(join(W,'qa',test?'sample.json':'vector.json'),JSON.stringify(stats,null,1));console.log(Date.now()-ts);
}
module.exports={root,W,V,out,join,dir,native,ranges,render,plain,scene,hits,stage,Resvg};
if(require.main===module)report(process.argv.includes('test'));
