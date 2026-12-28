const src=require('./motion37.cjs'),{frame}=require('./state347')
const {sin,cos,atan2,hypot,PI,sqrt,max,min}=Math
const plus=([x,y],a,b)=>[x+a,y+b],mix=(a,b,t)=>a.map((v,i)=>v+(b[i]-v)*t)
function smooth(x){x=max(0,min(1,x));return x*x*(3-2*x)}
const ramp=(f,a,b)=>smooth((f-a)/(b-a))
const gate=(f,a,b,c,d)=>ramp(f,a,b)-ramp(f,c,d)
// Original timeline in 30 fps units, sampled at half-frame intervals.
function machine(clock){
 const time=clock-18
 if(time<0)return frame("ready",1.4+time/30)
 return time<18?frame('confirm',time/30,1.4):frame('working',(time-18)/30)
}
function anchor(s){
 const part=s.match(src.big)[0]
 const m=part.match(/transform="translate\(([^ ]+) ([^)]+)\) rotate\([^)]+\)" cx="7" cy="72"/)
 if(!m&&!part.includes('rotate(0 21 88)'))throw Error('Unexpected handle transform')
 return m?[7+Number(m[1]),72+Number(m[2])]:[7,72]
}
function bend(a,b,side,len){
 const x=b[0]-a[0],y=b[1]-a[1],d=hypot(x,y),m=side*sqrt(max(0,len*len-d*d/4))/d
 return plus(mix(a,b,.5),-y*m,x*m)
}
function pose(clock,sv=machine(clock)){
 const time=clock-18
 const f=max(0,time-4)
 const r=src.pose(f,sv),q=r.q
 const p=(...x)=>gate(f,...x),g=(...x)=>gate(q,...x)
 const knob=anchor(sv),z=(knob[1]-72)/27.5
 const hold=p(19,21,37,39)
 const tap=gate(time,-17,-5,6,15)
 const lean=p(0,19,39,54)+.2*tap
 const high=ramp(f,7,19)*(1-ramp(z,0,1))
 const work=p(30,54,229,248)

 const rush=p(78,85,223,231)

 const beat=(f-85)*5/41+.033*sin((f-85)*2*PI/41)
 const t=beat*2*PI
 const cycle=a=>((a%1)+1)%1
 const click=a=>{
  const u=cycle(a)
  const h=gate(u,.09,.555,.56,1)
  return {u,h,hit:1-gate(u,.04,.23,.79,1),arc:sin(2*PI*u)}
 }
 const A=click(beat),B=click(beat+.49)
 const leftRush=rush*A.hit,rightRush=rush*B.hit
 const force=.48*(leftRush-rightRush)+.32*rush*sin(t*.4)
 const hip=[55-11*lean-1.5*work-1.2*force,125-3*high+3.1*(lean-high)+1.3*leftRush]
 const base=plus(hip,-10*lean-3*work,-20-2*high+leftRush)
 const head=plus(base,2.8+1.5*work,-20+1.6*leftRush)
 const look=p(36,52,73,84);head[0]+=look*3;head[1]-=look*2;
 const left=plus(base,-7.5,-3*high+1),right=plus(base,7,-.7)
 const leftAnkle=[40,145],rightAnkle=[63,145]
 const leftKnee=bend(plus(hip,-4,0),leftAnkle,1,12),rightKnee=bend(plus(hip,4,0),rightAnkle,-1,12)
 const grip=0
 const xStick=0,yStick=0
 const stick=plus(r.shift,21+xStick,125+yStick)
 const rest=plus(hip,-13,4)
 let hand=mix(rest,knob,p(0,19,39,52))
 if(f<19)hand[0]-=4*sin(PI*ramp(f,0,19))
 hand=mix(hand,plus(stick,1,-1),p(39,52,223,238))
 const index=gate(time,-13,-4,6,15)
 if(time<23){
  const raised=mix(rest,[32,103],ramp(time,-17,-5))
  const press=gate(time,-4,0,3,8)
  const touch=mix(raised,[28,103],press)
  hand=mix(touch,knob,ramp(time,7,23))
  hand[0]-=2.5*sin(PI*ramp(time,7,23))
 }
 const moving=p(78,85,223,231)
 const tipL=plus(stick,7*A.h-2.5*A.arc,-20*A.h)
 const tipR=[78+8*B.h+3*B.arc,127-19*B.h]
 hand=mix(hand,plus(tipL,5,-4),moving)
 const reach=moving
 const elbow=[]
 elbow[0]=left[0]+(hand[0]-left[0])*.46-2.1+5*high
 elbow[1]=left[1]+(hand[1]-left[1])*.44+6.2*lean+4*work
 elbow[1]+=tap*10; elbow[0]+=tap*2.4
 const twist=atan2(elbow[1]-hand[1],elbow[0]-hand[0])*180/PI
 const wrist=plus(hand,5.5*cos(twist*PI/180),5.5*sin(twist*PI/180))
 const rHand=mix(plus(hip,12.6,4.2+.7*lean),plus(tipR,-5,-4),reach)
 const rElbow=mix(plus(right,4+4*lean,12.6),plus(right,5+3*B.arc,14-7*B.h),reach)
const fore=atan2(rHand[1]-rElbow[1],rHand[0]-rElbow[0])*180/PI
 return {...r,f,index,hip,base,head,left,right,leftAnkle,rightAnkle,leftKnee,rightKnee,heel:0,lift:0,hand,grip,wrist,elbow,twist,rElbow,rHand,fore,upper:atan2(rElbow[1]-right[1],rElbow[0]-right[0])*180/PI,open:0,fist:0,tilt:-19*lean-7*work,angle:8*look-3-9*lean-5*work-4*force+9*high,hair:14*r.shift[0]+9*force+13*(lean-high),leftRush,rightRush,spin:t,reach,hold,knob,z,stick,xStick,yStick,rush,moving,A,B,tipL,tipR,scan:0}
}
module.exports={...src,pose,machine}










