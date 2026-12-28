const {sin,cos,PI}=Math,cl=t=>Math.max(0,Math.min(1,t)),ease=t=>cl(t)**2*(3-2*cl(t))
const group=(tr,op,s)=>op<=0?'':'<g opacity="'+cl(op)+'" transform="'+tr+'">'+s+'</g>'
const move=(x,y)=>'translate('+x+' '+y+')',scale=(x,y=x)=>' scale('+x+' '+y+')'
const path=(d,c,w=0,ink='#130e1a')=>'<path d="'+d+'" fill="'+c+'" stroke="'+ink+'" stroke-width="'+w+'"/>'
const el=(x,y,a,b,c,w=0,o=1)=>'<ellipse cx="'+x+'" cy="'+y+'" rx="'+a+'" ry="'+b+'" stroke="#140e1b" stroke-width="'+w+'" fill="'+c+'" opacity="'+cl(o)+'"/>'
const star=(x,y,r,a=0,col='#fff7d3')=>group(move(x,y)+' rotate('+a+')'+scale(r),1,path('M0 -1Q.13 -.12 .72 0Q.09 .16 0 1Q-.14 .15 -.76 .01Q-.14 -.1 0 -1Z',col,.13,'#512956'))
const ink=(d,c)=>'<path d="'+d+'" fill="'+c+'" stroke="none"/>'
const dot=(x,y,a,b,c)=>'<ellipse cx="'+x+'" cy="'+y+'" rx="'+a+'" ry="'+b+'" fill="'+c+'" stroke="none"/>'
function impact(t){
 const light='#fffcdd',mid='#ffdf85'
 if(t<3)return ink('M-17 1Q-6 .2-9-4L-12-9Q-3-2-3-6L-2-10Q0-4 3-16Q2-5 6-6L14-10Q6-2 11-2L18-2Q6 1 8 4Q3 2 0 7Q-3 3-12 5Q-6 2-17 1Z',light)
 const open=(t-3)/5
 let sparks=''
 for(const [x,y,r,l,w] of [[-7,-2,-63,12,2],[-4,-3,-39,11,2.6],[-2,-4,-14,6,1.3],[2,-4,13,14,2.1],[5,-3,46,11,2],[7,-1,74,12,1.6],[6,2,103,6,1.2],[-6,1,-99,10,1.8]]){
 sparks+=group(move(x,y)+' rotate('+r+')'+move(0,-l*open)+scale(w*(1-.7*open),l*(1-open)),1,ink('M-1 0Q-.26-.11 .16-1Q.21-.27 1 0Q0-.07-1 0',t<6?light:mid))
 }
 return sparks
}
function dust(u,b,j){
 const phase=Math.floor(u*12)/12, s=phase, split=ease((s-.2)/.54)
 const back='#706b6b', front='#b1aba1', shade='#918b85'
 let p=''
 // Each billow unrolls from the core and breaks up on twos.
 const lobes=[[-4,0,3.6],[-1,-1,4.1],[3,-.5,3.5],[5,.5,2.9],[1,1,3.4],[-3,2,2.1]]
 for(let k=0;k<lobes.length;k++){
 const [x,y,r]=lobes[k],a=k*2.4+b+j*.63
 const xx=x*(.88+.26*split)+.66*sin(a+4*s),yy=y+1.2*sin(a+2*s)-split*(k%3)
 const rad=r*(.87+.17*sin(a+7*s))*(1-.17*split)
 p+=dot(xx,yy,rad,rad*.89,back)
 }
 for(let k=0;k<5;k++){
 const a=k*2.1+b*.7+j*.45,xx=(k-2)*(2.72+.58*split)+.43*sin(a+4*s),yy=-1.1+.96*cos(a+5*s)-split*(.9+sin(a))
 const rad=(k===1?3.25:k===3?2.76:1.89)*(.98+.22*cos(a-5*s))*(1-.31*split)
 p+=dot(xx,yy,rad*1.08,rad*(.75+.27*split),k===2?shade:front)
 p+=dot(xx+.63,yy+rad*.91+.62*split,rad*.48,rad*.32,shade)
 }
 for(let k=0;k<7;k++){
 const a=k*3.65+b+.5*j,r=(.37+.25*(1+sin(a)))*(1-.33*s)
 p+=dot(6*cos(a)*(1+.6*split),1.2+sin(a)*(2.1+2.7*split)-s,r,r*.91,k%3?front:shade)
 }
 return group(scale([1,.76,.51][b]),.97-.72*ease((u-.49)/.51),p)
}
module.exports={impact,dust}
