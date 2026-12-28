const ease=t=>(t=Math.min(1,Math.max(0,t)),t*t*(3-2*t))
const ratio=40/31
const world=([x,y])=>[21+(x-21)*ratio,149+(y-149)*ratio]
const knob=([x,y])=>[9+(x-7)*.8,86.5+(y-72)*18/27.5]
const press=n=>ease((n-180)/1)*(1-ease((n-183)/7))
const button=n=>world([21,125+1.35*press(n)])
function draw(svg,n){
 // Preserve the original handle clock, rocker and chassis shake. Mount the
 // shorter lever at the upper edge of the console for normal-sized dupes.
 svg=svg.replace(/<g id="handle"[^>]*>.*?(?=<g id="bed")/,part=>{
 const m=part.match(/translate\(([^ ]+) ([^)]+)\) rotate\([^)]+\)" cx="7" cy="72"/)
 const [x,y]=knob(m?[7+Number(m[1]),72+Number(m[2])]:[7,72])
 const z=(y-86.5)/18
 return part.replace(/<(?:path|ellipse) data-part="5"[^>]*\/>/g,item=>{
 if(item.includes('M21 88L'))return item.replace(/transform="[^"]+"/,'transform="translate(0 0)"').replace(/M21 88L[^"]+/,'M21 91.5L'+x+' '+y)
 if(item.includes('cx="21"')||item.includes('M20.3'))return item.replace('transform="','transform="translate(0 3.5) ')
 return item.replace(/transform="[^"]+"/,'transform="translate('+x+' '+y+') rotate('+(-21*z)+') scale(.87) translate(-7 -72)"')
 })
 })
 const lever=svg.match(/<g id="handle"[^>]*>.*?(?=<g id="bed")/)[0]
 svg=svg.replace(lever,"").replace('<g id="light"',lever+'<g id="light"')
 if(n<181||n>=211)return svg
 const p=press(n),light=1-ease((n-199)/12)
 const rgb=(a,b)=>'rgb('+a.map((v,i)=>Math.round(v+(b[i]-v)*light)).join(',')+')'
 const cap=/<ellipse data-part="1" cx="21" cy="125"[^>]*\/>/,shine=/<path data-part="1" d="M19.5 124.7l1.3 -1"[^>]*\/>/
 if(!cap.test(svg)||!shine.test(svg))throw Error('missing button')
 const wrap=s=>'<g transform="translate(21 '+(125+1.35*p)+') scale(1 '+(1-.36*p)+') translate(-21 -125)">'+s+'</g>'
 svg=svg.replace(shine,s=>wrap(s.replace('#f7c5a2','#eeffe0')))
 return svg.replace(cap,s=>{
 const t=(n-181)/14,alpha=(1-ease(t))*Math.min(1,.5+t*5)
 const glow='<ellipse cx="21" cy="126" rx="5.2" ry="4.4" fill="#99ff8b" stroke="none" opacity="'+(.22*light)+'"/>'
 const rays=t>=1?'':'<g transform="translate(21 126) scale('+(.85+.45*t)+')" stroke="#ecffbd" opacity="'+alpha+'" stroke-width="1.05" stroke-linecap="round"><path d="M-5 -2L-8 -3.3M-2.7 -5L-4 -8M4.8 -3.6L6.7 -5.3" fill="none"/><path d="M-6 2l.5 1.4L-4 4l-1.5 .5L-6 6l-.5-1.5L-8 4l1.5-.6Z" fill="#fff7b3" stroke="none"/></g>'
 return glow+wrap(s.replace('#be5840',rgb([190,88,64],[103,250,109])))+rays
 })
}
module.exports={world,ratio,knob,button,draw,press,ease}
