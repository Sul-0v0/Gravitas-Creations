const {scene,apply:metal}=require('./look332')
const outlines=[
 [1,'M6 131L',2.75,'M12 86Q6 117 4.35 131L10 141.3Q31 143.2 54.4 144.2L64.7 139.7Q64 121 60 95L62 138L54 142L12 139L7 131Z'],
 [1,'M22 134L',2.76,'M54 142Q126 143.5 184.6 144.2L193.5 138Q192 120 190 110L191 137L184 142L121 141Z M129 128Q141 114 144 105L127 127L69 127Z'],
 [1,'M11 97L',2.45,'M11 97Q12 77 18 49L12.5 97Z M48 40Q49 52 47 62L39 68L45 60Z'],
 [1,'M28 45L',2.1,'M43 36Q75 34.8 127 37L75 37Z'],
 [1,'M143 130L',2.25,'M181 79Q184 97 181 109Z'],
 [1,'M126 36L',1.9,'M136 40Q137 53 134 60L127 59L133 57Z'],
 [1,'M64 141L',1.9,'M64 141Q95 142 125 141Z'],
 [7,'M139 60L',2.95,'M192 50Q196 56 198.7 65L192.4 80L175 91.6L157 91.2Q147 86 143 80L158 89L174 89L190 78L196 65Z'],
 [7,'M141 59L',2.2,'M141 59Q143 51 147 45L164 38L181 42L164 40L149 47Z'],
 [14,'M81 35L',2.4,'M73 44Q72 49 73 54L78 59.5Q98 60 105 59L109 55Q112 45 111 35L106.9 54L103 57L80 57L75 53Z M81 35L84.5 28Q94 27.9 105 30L86 30Z'],
 [14,'M86 26L',1.6,'M87 23Q93 20 101 23Z'],
 [10,'M155 82L',1.95,'M149 94L153 101Q160 103 169 103L155 99Z']
]
function apply(s,n,log){
 s=metal(s,2)
 if(!n)return s
 return s.replace(/<path data-part="(\d+)"[^>]*? d="([^"]+)" fill="([^"]+)" stroke="#0c0c0e" stroke-width="([\d.]+)"[^>]*\/>/g,(p,id,d,f,w)=>{
 const rule=outlines.find(([part,start])=>part==id&&d.startsWith(start))
 if(rule){
  if(log)log.push(rule[1])
  const width=n===1?rule[2]:(+w+.36).toFixed(2)
  return p.replace('stroke-width="'+w+'"','stroke-width="'+width+'"')+(n===2?'<path fill="#0c0c0e" stroke="none" d="'+rule[3]+'"/>':'')
 }
 if(n===2&&[1,7,10,13,14,15,17,21,22].includes(+id)&&f==='none'&&+w<=1.4&&!p.includes('opacity='))return p.replace('stroke="#0c0c0e"','stroke="#0c0c0e" stroke-opacity="'+(+w<=.8?.62:.8)+'"')
 return p
 })
}
module.exports={apply,scene}
if(require.main===module){
 const seen=new Set()
 for(let i=0;i<576;i++){let a=[];apply(scene(i/60),2,a);seen.add(a.join('|'))}
 console.log(seen)
}

