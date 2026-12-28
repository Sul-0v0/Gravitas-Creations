const {impact,dust}=require('./art.cjs')
const {sin,cos,PI}=Math,cl=t=>Math.max(0,Math.min(1,t)),ease=t=>cl(t)**2*(3-2*cl(t))
const group=(tr,op,s)=>op<=0?'':'<g opacity="'+cl(op)+'" transform="'+tr+'">'+s+'</g>'
const move=(x,y)=>'translate('+x+' '+y+')',scale=(x,y=x)=>' scale('+x+' '+y+')'
const path=(d,c,w=0,ink='#130e1a')=>'<path d="'+d+'" fill="'+c+'" stroke="'+ink+'" stroke-width="'+w+'"/>'
const el=(x,y,a,b,c,w=0,o=1)=>'<ellipse cx="'+x+'" cy="'+y+'" rx="'+a+'" ry="'+b+'" stroke="#140e1b" stroke-width="'+w+'" fill="'+c+'" opacity="'+cl(o)+'"/>'
const star=(x,y,r,a=0,col='#fff7d3')=>group(move(x,y)+' rotate('+a+')'+scale(r),1,path('M0 -1Q.13 -.12 .72 0Q.09 .16 0 1Q-.14 .15 -.76 .01Q-.14 -.1 0 -1Z',col,.13,'#512956'))
const defs='<defs><radialGradient id="fog"><stop stop-color="#fff5fa"/><stop offset=".29" stop-color="#f478fe" stop-opacity=".79"/><stop offset="1" stop-color="#a529fc" stop-opacity="0"/></radialGradient></defs>'
const cast=/<g id="cast7"[^>]*><clipPath.*?<\/clipPath><g clip-path="url\(#cut\)">(.*?)<\/g><\/g>(?=<g id="screen")/
function gift(s,n){
 if(n<=561||n>=670)return s
 const r=(a,b)=>ease((n-a)/(b-a)),gate=(a,b,c,d)=>r(a,b)*(1-r(c,d))
 const m=s.match(cast),t=n-614
 const lift=10.3*r(573,595)+.65*r(595,601)-10.95*cl((n-603)/11)**2
 const pitch=2*sin(n*1.7)*gate(561,568,574,581)-6*r(575,595)+12*r(595,605)-8*r(605,614)
 const x=95-2*r(576,595)+2*r(600,614),y=109.8-lift
 const flame=gate(571,579,588,592)+.49*gate(592,594,594,596)
 let fx='',shell='',smoke=''
 if(t<2){
 let fire=group(move(95,104)+scale(.9,.15+.95*cl(lift/9)+.1*sin(n*2)),flame,path('M-3 0Q-4 3 -.8 7L0 5L1 9Q4 4 3 0Z','#ed7b3d',.55)+path('M-2 0L.5 5.6L2 0Z','#ffe68f'))
 shell=el(95,109.7,12-lift*.48,1.5,'#221724',0,.44-lift*.02)+group(move(x,y)+' rotate('+pitch+')'+scale(1+.11*r(612,615),1-.32*r(612,615))+move(-95,-104),1,fire+m[1])
 }
 const puff=path('M-5 1Q-7 -2 -4 -3Q-3 -6 0 -4Q3 -6 4 -2Q8 0 4 2Q4 5 1 4Q-1 6 -3 3Q-6 4 -5 1Z','#d8c9ad',.47,'#594744')+path('M-5 .4Q-1 3 1 .7Q4 2 5 0Q4 4 1 3Q-2 5 -3 2L-5 2Z','#ac9986')+path('M-3 -2L-1 -3L.6 -2.7','none',.64,'#fff1d4')
 for(let i=0;i<5;i++){
 let u=cl((n-591-i*1.8)/14)
 if(u>0&&u<1)smoke+=group(move(93+4*sin(i*4)*u,100+6*u)+scale(.12+.24*u),sin(PI*u)*.8,puff)
 }
 if(n>595&&n<607)fx+=group(move(103,86)+scale(gate(595,598,604,607)),1,path('M-1 -4L1.6 -4L.42 .5L-.6 .7Z','#ffe9a1',.5)+el(0,2,1,1,'#ffe9a1',.45))
 if(t>=0){
 const flash=gate(613,616,617,623)
 if(flash)fx+=group(move(95,102)+scale(flash),1,impact(t))
 for(const [dx,dy,delay,duration,z,b] of [[-18,2,0,24,1.22,0],[15,1,0,20,1.24,0],[26,4,2,23,.91,1],[-27,5,3,23,.9,1],[-11,6,1,18,.83,1],[9,4,2,17,.77,1],[-32,9,8,19,.6,2],[31,6,6,16,.64,2],[19,9,9,21,.57,2],[-21,6,10,17,.51,2]]){
 const u=cl((t-delay)/duration)
 if(!u||u>=1)continue
 const d=1-(1-u)**3,j=Math.sign(dx),size=z*(.42+.58*ease(u/.26))*(1-ease((u-.44)/.56))
 smoke+=group(move(95+dx*d,106-dy*d-8*u*u)+' rotate('+j*(9-32*u)+')'+scale(j*size*(1.33-.49*u),size*(.64+.5*d)),1,dust(u,b,j))
 }
 }
 return s.replace(/<g id="foot-shadow"[^>]*>.*?<\/g>/,'').replace(m[0],smoke+shell+fx)
}
module.exports=gift



