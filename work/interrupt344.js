const fs=require('fs'),original=require('./state343'),{apply}=require('./look334')
const raw=fs.readFileSync('take328-approved.js','utf8'),j=raw.lastIndexOf('function scene(')
let code=raw.slice(j)
function edit(a,b){if(!code.includes(a))throw Error(a);code=code.replace(a,b)}
edit('mode="B"){','mode="B",q){')
edit('let x=printX+flex',`flex=flex*q.flex+q.jolt; tilt=tilt*q.flex+q.jolt*.68; lag=lag*q.flex-2*q.jolt
let x=printX+flex`)
edit('const raise=release','const raise=q.raise+release')
edit('let lock=', 'rock=rock*q.swing+q.egg;let lock=')
edit('const [reel,winding,blur]=drive(seconds,hub,coil,prior)','const [reel,winding,blur]=q.rotor')
code=code.replaceAll('sway(seconds,prior)','q.sway')
edit('const route=drape(seconds,prior)','const route=q.route')
edit('const hum=r(.95,1.26)-(staged?shutdown:r(6.03,6.45))','const hum=q.power*(r(.95,1.26)-(staged?shutdown:r(6.03,6.45)))')
edit('const power=(r(.95','const power=q.power*(r(.95')
edit('const lagged=motion','const lagged=q.flex*motion')
edit('lagged+motion','lagged+q.flex*motion')
edit('const dip=.72','const dip=q.dip+.72')
edit("'+fade+'\">'+heat","'+(fade*q.strand)+'\">'+heat")
edit('glow=molten(t,x,raise,drop,true,sample,false,"B")',`glow=q.strand?'<g opacity="'+Math.sqrt(q.strand)+'" transform="translate(0 '+(79.14-raise)*(1-q.strand)+') scale(1 '+q.strand+')">'+molten(t,x,raise,drop,true,sample,false,"B")+'</g>':''`)
edit('monitor(t,drop,"B",revised)','q.screen(monitor(t,drop,"B",revised))')
edit("extra+glow+","q.meter(extra)+glow+")
edit('const part=(id,tf)', 'display=q.lamp(display);const part=(id,tf)')
const {scene,drive,sway,drape,motion}=new Function('module',raw.slice(0,j)+code+';return {scene,drive,sway,drape,motion}')({})
const clamp=x=>Math.min(1,Math.max(0,x)),ease=x=>(x=clamp(x),x*x*(3-2*x))
const {sin,cos,exp,PI}=Math
const stop=.84,warm=.56
function freeze(at,u,reason='away',hold=1.1){
 if(!(at>=2.4&&at<=6.6)||hold<0||!['away','power'].includes(reason))throw Error('Expected an active printing time, hold and interruption reason')
 const resume=stop+hold,end=resume+warm
 if(u<=0||u>=end-1e-9)return original.frame('working',at)
 const off=reason==='power',v=u-resume
 const r=(x,a,b)=>ease((x-a)/(b-a)),down=(a,b,c,d)=>1-r(u,a,b)+r(v,c,d)
 const damp=(t,w,k,limit)=>t<0?0:sin(t*w)*exp(-t*k)*(1-r(t,limit*.65,limit))
 const kick=damp(u,33,8,.6)-.6*damp(v,33,9,.39)
 const flex=(1-r(u,0,.53))*cos(u*19)*exp(-6*u)+r(v,.38,.56)
 const swing=(1-r(u,.4,.84))*exp(-3.85*u)*(cos(u*12)+.28*sin(u*12))+r(v,.38,.56)
 const egg=5.4*damp(u,13,3.2,.84)-3.4*damp(v,14,4,.54)
 const raise=3.45*(r(u,.075,.265)-r(v,.2,.46))+.53*damp(u-.265,30,10,.42)
 const power=down(0,off?.067:.16,.015,.235),strand=down(0,.1,.455,.56)
 // Coast and pre-roll add two complete turns each, with zero velocity at rest.
 const base=drive(at),speed=1-r(u,0,stop)+r(v,0,warm)
 const spin=(i,n)=>{
   const rate=360*n/(5.4-.95-.15+.625+.05)
   const h=clamp(u/stop),w=clamp(v/warm)
   const integral=z=>z**3-.5*z**4
   const correction=z=>z**3*(10-15*z+6*z*z)
   const diff=720/(stop+warm)-rate*.5
   return base[i]-stop*(rate*(h-integral(h))+diff*correction(h))-warm*(rate*integral(w)+diff*correction(w))
 }
 const rotor=[spin(0,16),spin(1,13),speed]
 const angle=sway(at)*down(0,.56,.29,.56)+.83*kick
 const slack=1-speed*(.24+.073*sin(-rotor[0]*PI/180-.9)+.048*sin(11.42*at))+.05*kick
 const low=84+.28*angle+3.05*slack
 const route=['M156.8 84.6C162.4 82.9',167.5,low,172.3,low,'C',184+slack,low,205.4+.62*slack,65.7+1.25*slack,192,49].join(' ')
 const lit=down(0,.08,0,.12),active=down(0,.1,.16,.31)
 const fade=(s,a)=>'<g opacity="'+clamp(a)+'">'+s+'</g>'
 const pout='<g transform="matrix(1.39 -.062 -.11 1.39 19.65 98.35)" stroke="none"><path d="M0 1H2V0H4V1H2V2H0Z M9 0H11V1H13V2H11V1H9Z M2 2H4V4H2Z M9 2H11V4H9Z M3 7V6H4V5H9V6H10V7H8V6H5V7Z" fill="#ff6258" stroke="#fd4439" stroke-width=".08" stroke-linejoin="miter"/></g>'
 const screen=s=>fade(s,active)+(off?'':fade(pout,1-active))
 const meter=s=>off?s.replace(/<rect [^>]*\/>/,m=>fade(m,lit)):s
 const lamp=c=>off&&lit<.5?'#414544':!off&&active<.5?'#ff6657':c
 const dip=off?0:2.8*(r(u,0,.07)-r(u,.07,.21)+r(v,0,.065)-r(v,.065,.19))
 const q={power,strand,flex,swing,egg,raise,rotor,sway:angle,route,screen,meter,lamp,dip,jolt:1.14*kick}
 let result=scene(at,16,13,false,'B',q)
 if(off&&lit<.5)result=result.replace(/<g id="light"[^>]*>.*?<\/g>/,x=>x.replace('#fbffcd','#595d57'))
 return apply(result,2)
}
function sequence(t,reason='away',at=136/30,hold=1.1){
 const delay=stop+warm+hold
 if(t<at)return original.frame('working',t)
 if(t>=at+delay)return original.frame('working',t-delay)
 return freeze(at,t-at,reason,hold)
}
module.exports={freeze,sequence,stop,warm}
if(require.main===module){
 const assert=require('assert')
 for(const reason of ['away','power'])for(const at of [3.1,136/30,5.85]){
 const frame=original.frame('working',at)
 const pick=s=>s.match(/<g id="bed"[^>]+>|<g id="cast7"[^>]+>|<clipPath id="cut">.*?<\/clipPath>/g)
 for(let i=0;i<=75;i++){
 let svg=freeze(at,i/30,reason)
 assert.deepStrictEqual(pick(svg),pick(frame));assert(!/NaN|undefined/.test(svg))
 }
 assert.strictEqual(freeze(at,1,reason),freeze(at,1.7,reason))
 assert.strictEqual(freeze(at,2.5,reason),frame)
 }
 console.log('OK')
}

