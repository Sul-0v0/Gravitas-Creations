// Bake three fixed plates for the source frame and a small shared pair of
// rotating layers. Reads the original vector drawing in the project.
const {scene,Resvg,join}=require('./tests/machine.cjs');
const fs=require('node:fs'),z=require('node:zlib'),assert=require('node:assert/strict');
const first=129,last=567,left=450,top=148,edge=160;
function group(s,index){
 let level=0;
 for(let item of s.slice(index).matchAll(/<\/?g\b[^>]*>/g)){
  level+=item[0].startsWith('</')?-1:1;
  if(level===0)return s.slice(index,index+item.index+item[0].length);
 }
 throw Error('unbalanced layer');
}
function grab(s,p){let i=s.indexOf(p);assert(i>=0,p);return group(s,i)}
function strip(s){return s.slice(s.indexOf('>')+1,-4)}
function split(s){
 const reel=grab(s,'<g id="reel"'),body=strip(reel),tilt=reel.slice(0,reel.indexOf('>')+1);
 const ci=body.indexOf('<g class="coil"'),hi=body.indexOf('<g class="hub"');
 let c=ci;
 while(body.startsWith('<g class="coil"',c))c+=group(body,c).length;
 const a=group(body,hi),b=group(body,body.lastIndexOf('<g class="hub"'));
 const cover=body.slice(hi+a.length,body.lastIndexOf('<g class="hub"'));
 const spin=+a.match(/rotate\(([^ ]+)/)[1],coil=+body.slice(ci).match(/rotate\(([^ ]+)/)[1],sway=+tilt.match(/rotate\(([^ ]+)/)[1];
 const blur=+a.match(/class="sweep" opacity="([^"]+)/)[1];
 const turn=t=>t.replace(/ transform="rotate\([^"]+ 166\.5 64\)"(?=>)/g,'');
 const wind=body.slice(ci,c).replace(/(<g class="coil") transform="[^"]+"/g,'$1');
 const hub=strip(a)+strip(b);
 const parts=[tilt+body.slice(0,ci)+'</g>',tilt+body.slice(c,hi)+'</g>',tilt+cover+'</g>'+grab(s,'<g id="collar"')+grab(s,'<g id="line3"')+grab(s,'<g id="pull0"')];
 const change=(g,speed)=>g.replace(/class="(sweep|solid|gloss)" opacity="[^"]+"/g,(_,key)=>'class="'+key+'" opacity="'+(key==='solid'?1-speed:key==='gloss'?1-speed*.76:speed)+'"');
 let layers=[change(wind,0),change(wind,1),change(hub,0),change(hub,1)];
 return {parts,spin,coil,sway,blur,layers};
}
function raster(g,res=1,center=false){
 const size=edge*res,tx=center?edge*.5-166.5*3:30-left,ty=center?edge*.5-64*3:36-top;
 const s='<svg xmlns="http://www.w3.org/2000/svg" width="'+size+'" height="'+size+'" viewBox="0 0 '+edge+' '+edge+'"><g transform="translate('+tx+' '+ty+') scale(3)" stroke="#0c0c0e" stroke-linejoin="round" stroke-linecap="round">'+g+'</g></svg>';
 return new Resvg(s,JSON.stringify({font:{loadSystemFonts:false}})).render().pixels;
}
function generate(){
 const count=last-first+1;let parts=[],head=Buffer.alloc(16+count*24);
 head.writeUInt32LE(0x31505352);head.writeUInt32LE(first,4);head.writeUInt32LE(last,8);
 const ref=split(scene('printer',271));
 let atlas=Buffer.concat(ref.layers.map(l=>raster(l,2,true)));
 const packed=z.deflateRawSync(atlas,{level:8});head.writeUInt32LE(packed.length,12);
 parts.push(head,packed);
 let at=head.length+packed.length,maxradius=0;
 for(let j=0;j<4;j++)for(let i=0;i<320*320;i++)if(atlas[(j*320*320+i)*4+3])maxradius=Math.max(maxradius,Math.hypot(i%320-159.5,(i/320|0)-159.5)/2);
 assert(maxradius<77);
 for(let n=first;n<=last;n++){
  const q=split(scene('printer',n));
  assert.deepEqual(q.layers,ref.layers,'unexpected rotor at '+n);
  const offset=16+(n-first)*24;
  for(let [k,val] of [q.spin,q.coil,q.sway,q.blur].entries()){assert(Number.isFinite(val));head.writeFloatLE(val,offset+4*k)}
  const [base,middle,fore]=q.parts.map(x=>raster(x));
  const rad=q.sway*Math.PI/180,sin=Math.sin(rad),cos=Math.cos(rad),cx=69+10.5*cos+90*sin,cy=170+10.5*sin-90*cos;
  for(let i=0;i<edge*edge;i++){
   const x=i%edge+.5-cx,y=(i/edge|0)+.5-cy;
   if(x*x+y*y>76.9**2){for(const layer of [base,middle,fore])layer.writeUInt32LE(0,i*4);}
  }
  const block=z.deflateRawSync(Buffer.concat([base,middle,fore]),{level:6});
  head.writeUInt32LE(at,offset+16);head.writeUInt32LE(block.length,offset+20);
  at+=block.length;parts.push(block);
 }
 console.log({maxradius,atlasBytes:packed.length,bytes:at,frames:count});fs.writeFileSync(join(__dirname,'reel.bin'),Buffer.concat(parts));
}
module.exports={split,group,generate};
if(require.main===module)generate();
