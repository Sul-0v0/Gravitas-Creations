const {scene,apply}=require('./look334')
const fs=require('fs')
// Only the game spawns the craft, one cell above the building reference cell after working ends.
const duration=9.60
const idleSource=fs.readFileSync('take328-approved.js','utf8').replace('const cups=t<1.40?', 'const cups=false?')
const empty=apply(new Function('module',idleSource+';return scene')({})(0),2)
function standby(s,u){
 const dots=[0,1,2].map(i=>'<circle cx="'+(23+i*5)+'" cy="103.5" r="1.22" stroke="none" fill="#b0c68d" opacity="'+(.54+.28*Math.cos(Math.PI*(u-i*.26)))+'"/>').join('')
 return s.replace(/<path data-part="6" d="M28 108[^>]*\/><ellipse data-part="6"[^>]*\/>/,dots).replace('fill="#c1db87"','fill="#788673"')
}
function frame(state,u=0){
 if(state==='idle')return standby(empty,u)
 if(state==='ready')return apply(scene(0),2)
 if(state!=='working')throw Error(state)
 const s=apply(scene(u),2)
 return u>=9.0666666?standby(s,u-duration):s
}
module.exports={frame,duration}
if(require.main===module){
 const assert=require('assert')
 assert.strictEqual(frame('ready'),frame('working',0))
 assert(!frame('idle').includes('class="office"'))
 assert.strictEqual(frame('ready').match(/class="office"/g).length,2)
 for(let i=0;i<576;i++){
 const t=i/60,s=frame('working',t)
 const original=apply(scene(t),2); assert.strictEqual(s,t>=9.0666666?standby(original,t-duration):original)
 if(i>=531&&i<=536||i===575)console.log(t,s.match(/id="cast7" opacity="[^"]+/)?.[0],s.match(/id="head" transform="[^)]+/)[0],s.includes('cy="103.5"'))
 }
}

