const prev=require('./state343'),stop=require('./interrupt345')
const span=.6,cl=x=>Math.max(0,Math.min(1,x)),ease=x=>(x=cl(x),x*x*(3-2*x))
function lever(s){
 return s.replace(/<(?:path|ellipse) data-part="5" transform="rotate\(([^ ]+) 21 88\)"[^>]+\/>/g,(m,a)=>{
 const z=+a/51
 if(!z||/cx="21"|M20.3 88/.test(m))return m
 const x=7+.6*z-.84*Math.sin(Math.PI*z),y=72+27.5*z
 const base=m.replace('rotate('+a+' 21 88)','translate(0 0)')
 if(m.includes('M21 88L7 73'))return base.replace('M21 88L7 73','M21 88L'+x+' '+y)
 return base.replace('translate(0 0)','translate('+(x-7)+' '+(y-72)+') rotate('+(-21*z)+' 7 72)')
 })
}
const screen=/(<g id="screen">)(<path [^>]+\/><path [^>]+\/>)(.*?)(?=<\/g><g id="light")/
const ready=prev.frame('ready'),working=prev.frame('working',0)
const rocket=working.match(screen)[3]
const tr=(x,y)=>'translate('+x+' '+y+')'
function confirm(t,wait=0){
 if(t<=0)return prev.frame('ready',wait)
 if(t>=span)return working
 const r=(a,b)=>ease((t-a)/(b-a))
 const tap=r(0,.095)-r(.115,.20)-.24*(r(.13,.205)-r(.205,.30))
 const pop=.4+.8*r(.11,.245)-.24*r(.245,.33)+.04*r(.33,.41)
 const lit=r(.09,.16)-r(.20,.41)
 const dots=prev.frame('ready',wait+t).match(screen)[3]
 const face='<g transform="'+tr(28,103)+' scale('+(1-.09*tap)+' '+(1-.18*tap)+') '+tr(-28,-103)+'">'
 return working.replace(screen,(_,group,glass)=>{
 const ripple='<path d="M0 -4L4 0L0 4L-4 0Z" fill="none" stroke="#ddffb1" stroke-width="1.15" opacity="'+(.93*(r(.03,.085)-r(.11,.205)))+'" transform="translate(28 103) scale('+(.25+1.12*r(.03,.21))+')"/>'
 const icon='<g opacity="'+r(.095,.155)+'" transform="'+tr(28,103)+' scale('+pop+') '+tr(-28,-103)+'">'+rocket.replaceAll('#b0c68d',lit>.01?'rgb('+[176+48*lit,198+56*lit,141+48*lit].map(Math.round).join(',')+')':'#b0c68d')+'</g>'
 return group+'<path d="M18 95L40 94L39 111L16 112Z" fill="#15181a" stroke="none"/>'+face+glass+'<g opacity="'+(1-r(.04,.115))+'">'+dots+'</g>'+ripple+icon+'</g>'
 })
}
function frame(state,t=0,wait=0){
 if(state==='confirm')return confirm(t,wait)
 if(state==='working')return lever(prev.frame('working',t))
 return prev.frame(state,t)
}
const sequence=(...args)=>lever(stop.sequence(...args))
const freeze=(...args)=>lever(stop.freeze(...args))
module.exports={...prev,frame,sequence,freeze,span,lever}
if(require.main===module){
 const assert=require('assert')
 assert.strictEqual(confirm(0,1),frame('ready',1))
 assert.strictEqual(confirm(.6),frame('working',0))
 for(let i=0;i<576;i++){
 const old=prev.frame('working',i/60),v=lever(old)
 const strip=s=>s.replace(/<(?:path|ellipse) data-part="5"[^>]*\/>/g,'')
 assert.strictEqual(strip(old),strip(v))
 assert(!/NaN|undefined/.test(v))
 }
 console.log('576 frames OK')
}

