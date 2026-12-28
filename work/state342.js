const existing=require('./state34'),ready=existing.frame('ready')
const duration=1.2
const clamp=x=>Math.max(0,Math.min(1,x))
const ease=x=>clamp(x)**2*(3-2*clamp(x))
const wrap=(s,tr)=>'<g transform="'+tr+'">'+s+'</g>'
const home=[[154,120.6,-4],[167.6,119.8,2]]
const cups=[...ready.matchAll(/<g transform="translate\((?:154 120\.6|167\.6 119\.8)\)rotate\([^"]+\)">(<g class="office".*?<\/g>)<\/g>/g)]
if(cups.length!==2)throw Error('Expected two cups')
function loading(t){
 if(t<=0)return existing.frame('idle',0)
 if(t>=1.16)return ready
 const r=(a,b)=>ease((t-a)/(b-a))
 const pulse=(a,b,c)=>r(a,b)-r(b,c)
 const first=.46,second=.64
 const pressure=-.46*pulse(0,.115,.23)+.86*pulse(.13,.29,.46)-.8*pulse(.43,.5,.59)+.42*pulse(.50,.59,.66)-1.1*pulse(.62,.69,.79)+.47*pulse(.69,.8,.91)-.18*pulse(.81,.92,1.06)+.05*pulse(.94,1.04,1.15)
 const sx=1-.046*pressure,sy=1+.154*pressure
 const mouth='translate(162 127) scale('+sx+' '+sy+') translate(-162 -127)'
 const reaction=(at,w)=>t<at?0:Math.sin((t-at)*w)*Math.exp(-(t-at)*10)*(1-r(.94,1.15))
 const flap=1.32*reaction(first,33)+1.94*reaction(second,32)-.68*reaction(.16,25)
 const pulseY=pressure*1.1
 let s=ready.replace(/<path data-part="1" d="M146 111L[\s\S]*?M146\.5 123\.2[^>]*\/><\/g><\/g>/,m=>wrap(m.replace(cups[0][0],'').replace(cups[1][0],''),mouth))
 const front=[];const placed=home.map(([x,y,a],i)=>{
  const hit=i?second:first, u=clamp((t-hit+.31)/.31),z=t-hit
  if(u<=0)return ''
  const approach=1-ease(u),jump=4*u*(1-u)
  const bounce=pulse(hit,hit+.065,hit+.147)*1.68+.41*pulse(hit+.147,hit+.19,hit+.243)
  const scale=ease(u/.27)*(1+.23*jump)
  const dx=(i?6:-7)*approach+(i?1:-1)*reaction(hit,30)*.68
  const dy=5*approach-9.3*jump-bounce-pulseY*ease(u)
  const angle=a+(i?22:-26)*approach+(i?-1:1)*11*reaction(hit,31)
  const cup=wrap(cups[i][1],'translate('+(x+dx)+' '+(y+dy)+') rotate('+angle+') scale('+scale+')')
  if(u<1){front.push(cup);return ''}return cup
 }).join('')
 // Cups enter from the front. Keep the patch pinned at the taped end.
 s=s.replace('<g id="field-repair">',placed+'<g id="field-repair">')
 s=s.replace(/<g id="field-repair">(.*?)<\/g>/,(_,body)=>{
 const paths=body.split(/(?=<path )/)
 for(let n of [3,4,6])paths[n]=paths[n].replace(/([ML])(1[67]\d) (1\d\d)/g,(_,cmd,x,y)=>cmd+x+' '+(+y+clamp((178-x)/10)*(flap-1.65*pressure)))
 return '<g id="field-repair">'+paths.join('')+'</g>'
 })
 const screen=/<path data-part="6" d="M28 108[^>]*\/><ellipse data-part="6"[^>]*\/>/
 const k=r(.78,.96)
 let dots=existing.frame('idle',t).match(/<circle cx="23" cy="103.5".*?\/><circle [^>]+\/><circle [^>]+\/>/)[0]
 s=s.replace(screen,p=>'<g opacity="'+(1-k)+'">'+dots+'</g><g opacity="'+k+'">'+p+'</g>')
 s=s.replace('fill="#c1db87"','fill="rgb('+[120+73*k,134+85*k,115+20*k].map(Math.round).join(',')+')"')
 return s.replace('</svg>',front.join('')+'</svg>')
}
function frame(state,t=0){return state==='loading'?loading(t):existing.frame(state,t)}
module.exports={...existing,frame,loadingDuration:duration}
if(require.main===module){
 const assert=require('assert')
 assert.strictEqual(loading(0),existing.frame('idle'));assert.strictEqual(loading(duration),ready)
 for(let i=1;i<72;i++){let t=i/60,s=loading(t);assert.strictEqual((s.match(/class="office"/g)||[]).length,Number(t>.15)+Number(t>.33));assert(!/NaN|undefined/.test(s))}
}

