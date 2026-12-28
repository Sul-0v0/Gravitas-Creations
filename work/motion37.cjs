'use strict'
const {frame}=require('./state347')
const fs=require('fs'),assert=require('assert'),{Resvg}=require('./package/resvgjs.win32-x64-msvc.node')
const {sin,cos,PI,atan2,hypot,min,max,sqrt,abs,exp}=Math,deg=PI/180
const clamp=(x,a=0,b=1)=>min(b,max(a,x)),ease=x=>(x=clamp(x),x*x*(3-2*x))
const rise=(f,a,b)=>ease((f-a)/(b-a)),pulse=(f,a,b,c,d)=>rise(f,a,b)-rise(f,c,d)
const off=([x,y],dx,dy)=>[x+dx,y+dy],mix=(a,b,u)=>a.map((x,i)=>x+(b[i]-x)*u)
const add=(a,b)=>off(a,...b),sub=(a,b)=>off(a,-b[0],-b[1])
const rot=([x,y],a)=>[x*cos(a*deg)-y*sin(a*deg),x*sin(a*deg)+y*cos(a*deg)]
const direction=(a,b)=>atan2(b[1]-a[1],b[0]-a[0])/deg
function track(f,keys){
 if(f<=keys[0][0])return keys[0].slice(1)
 for(let i=1;i<keys.length;i++){
   let a=keys[i-1],b=keys[i]
   if(f>b[0])continue
   const t=(f-a[0])/(b[0]-a[0]),dt=b[0]-a[0],l=keys[i-2]||a,r=keys[i+1]||b
   function tangent(y0,y1,y2,h0,h1){
     if(h0*h1<=0)return 0
     let u=(y1-y0)/h0,v=(y2-y1)/h1
     return u*v<=0?0:2*u*v/(u+v)
   }
   return a.map((y,j)=>y+(b[j]-y)*ease(t)+dt*t*(1-t)*((1-t)*tangent(l[j],y,b[j],a[0]-l[0],dt)-t*tangent(y,b[j],r[j],dt,r[0]-b[0]))).slice(1)
 }
 return keys.at(-1).slice(1)
}
function ik(a,b,len,side,depth=1){
 const [x,y]=sub(b,a),d=hypot(x,y)
 const m=side*sqrt(max(0,len*len-d*d*.25))*depth/d
 return off(mix(a,b,.5),-y*m,x*m)
}
const big=/<g id="handle"[^>]*>.*?(?=<g id="bed")/
const locked=frame('ready',0).match(big)[0]
function machine(f){
 const source=f<27?frame('ready',f/30):f<39?frame('confirm',(f-27)/20,.9):frame('working',min(9.6,(f-39)/30))
 return source.replace(big,locked)
}
const red=/(<ellipse data-part="1" cx="21" cy="125"[^>]+\/>|<path data-part="1" d="M19\.5 124\.7[^>]+\/>)/g
const chassis=sv=>{
 const m=sv.match(/<g transform="translate\(([^ ]+) ([^)]+)\)"><ellipse data-part="1" cx="21" cy="125"/)
 return m?[+m[1],+m[2]]:[0,0]
}
// Read the approved head's scan in advance. An input precedes its reaction by two frames.
const travel=Array.from({length:332},(_,i)=>+machine(i).match(/id="head" transform="translate\(([^ ]+)/)[1])
const carriage=f=>{let i=clamp(Math.floor(f),0,330);return travel[i]+(travel[i+1]-travel[i])*clamp(f-i)}
function pose(f,sv=machine(f)){
 const c=(...keys)=>track(f,keys),p=(...a)=>pulse(f,...a)
 const t=clamp(f-67,0,205),q=t%41
 const b=(...a)=>track(q,a)[0],u=(...a)=>pulse(q,...a)
 // Two shifts on the stick and one higher stroke. Shoulders lag the control hand.
 const beat=b([0,0],[3,.08],[9,1],[11,.95],[15,0],[17,.05],[21,1],[23,.85],[27,0],[29,.05],[33,.96],[36,.78],[41,0])
 const swing=b([0,0],[4,-.18],[9,-1],[15,.05],[21,.9],[27,0],[33,-.8],[41,0])
 const load=p(27,33,264,272),scan=u(25,32,35,40)
 const jump=p(12,18,20,27),hop=p(32,38,41,49),bye=p(301,307,310,318)
 const chest=c([0,62,125],[5,60,129],[10,56,126],[12,56,129],[18,54,110],[20,53,111],[27,52,132],[30,52,133],[33,53,126],[38,55,120],[41,55,121],[48,53,130],[53,53,128],[62,54,124],[67,54,125],[272,54,125],[278,53,130],[285,54,124],[294,55,125],[301,55,130],[307,59,108],[310,60,109],[318,62,131],[322,62,126],[326,62,124],[330,62,125])
 const hip=off(chest,1.8*swing,2.8*beat)
 const tilt=-2-5*load+4.2*swing-3*beat+6*jump-7*bye
 const base=off(hip,-2.6*load-1.6*scan+.8*swing,-19.6+1.4*beat+1.2*p(22,27,31,37)+1.7*p(313,318,319,324))
 const left=add(base,rot([-7.35,.6],tilt)),right=add(base,rot([7.35,.5],tilt))
 const head=off(base,3+.85*swing-1.2*scan,-20+1.5*beat+2.3*p(25,29,30,37)+2*p(316,319,320,324))
 const angle=-3-4*load-4*beat+2.7*swing+6*jump-4*bye+5*scan
 const hair=12*swing+6*beat-19*jump+20*p(22,27,28,34)-16*hop+15*p(43,48,49,53)-20*bye+20*p(314,318,320,326)
 const lf=c([0,54,145],[5,54,145],[8,48,140],[12,44,145],[18,41,124],[20,41,126],[27,44,145],[33,44,145],[38,44,142],[41,44,142],[48,44,145],[301,44,145],[307,46,128],[310,47,127],[318,54,145])
 const rf=c([0,70,145],[8,70,145],[12,66,145],[18,65,130],[20,65,131],[27,63,145],[34,63,145],[39,65,142],[41,65,142],[48,63,145],[301,63,145],[307,71,122],[310,72,124],[318,70,145])
 const heel=1.75*max(0,-swing)+1.7*jump+1.3*bye
 const leftAnkle=off(lf,0,-1.55*max(0,swing)),rightAnkle=off(rf,-.25*heel,-heel)
 const leftKnee=ik(off(hip,-4,0),leftAnkle,13.6,1,.32+.36*jump)
 const rightKnee=ik(off(hip,4,0),rightAnkle,13.6,-1,.34+.4*bye)
 const grip=p(22,27,274,282)*(1-u(24,30,36,41))
 const drive=b([0,0],[4,-.25],[8,-1],[14,0],[20,1],[24,0],[41,0])
 const xStick=grip*(1.45*drive-.95*p(26,31,47,56)),yStick=grip*(.54+.35*beat)
 const shift=chassis(sv),stick=off(shift,21+xStick,125+yStick)
 const control=c([0,48,128],[5,45,122],[12,34,121],[18,28,94],[20,27,93],[24,22,109],[27,21,125],[274,21,125],[281,32,116],[286,40,112],[293,40,119],[298,36,128],[307,31,85],[310,32,82],[318,39,126],[324,45,121],[330,48,128])
 const trace=track(q,[[0,21,125],[24,21,125],[28,22,112],[31,24,104],[33,28,102],[35,31,103],[38,27,116],[41,21,125]])
 const hand=mix(f>=67&&f<272?trace:control,stick,grip)
 const twist=-74+50*p(5,21,277,292)+50*scan+24*jump+80*bye+11*drive+25*hop
 const wrist=add(hand,rot([6.8,0],twist))
 let elbow=mix(off(left,-5,11.2),ik(left,wrist,15.6,-1,.77),p(5,13,315,327))
 if(f>=67&&f<272){
   const arc=track(q,[[0,42,121],[23,42,121],[27,39,119],[32,34,117],[35,35,117],[38,40,120],[41,42,121]])
   elbow=mix(elbow,arc,u(22,27,38,41))
 }
 const u1=c([0,55,102],[6,39,116],[10,35,107],[16,9,48],[19,4,18],[22,8,29],[28,32,91],[32,35,100],[38,14,38],[41,13,28],[49,39,116],[60,32,131],[67,30,128],[272,30,128],[282,28,117],[295,38,98],[300,26,58],[307,13,36],[310,12,29],[318,28,55],[324,41,107],[330,55,102])
 const upper=u1[0]-19*beat+4*swing,fore=u1[1]-32*beat+12*swing
 const rElbow=add(right,rot([13.9,0],upper)),rHand=add(rElbow,rot([13.4,0],fore))
 return {f,xStick,yStick,shift,hip,base,left,right,head,angle,tilt,hair,leftAnkle,rightAnkle,leftKnee,rightKnee,heel,hand,stick,grip,wrist,elbow,twist,rElbow,rHand,upper,fore,drive,open:jump,fist:bye,lift:bye,steer:load,scan,beat,q}
}
module.exports={pose,machine,red,carriage,big,locked}

