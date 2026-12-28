const scene=require('./take328-approved')
const controls=[
[1,'M19 46','597578','739396','M19 46L21 36L39 35L41 40L24 41L21 57L17 65Z'],
[1,'M65 131','587476','739396','M65 131L100 131L94 133L64 134ZM140 120L147 108L175 105L166 108L150 110Z'],
[1,'M10 128','607e80','739396','M12 109L14 89L21 83L45 87L35 88L20 87L16 92Z'],
[1,'M44 90','394e53','445e60'],[1,'M57 138','394e53','41595c'],
[1,'M40 40','858478','77776e'],[1,'M27 54','828174','696d65'],
[1,'M70 133','515458','42474c'],
[7,'M142 60','858477','979589','M146 55L149 47L164 40L176 43L161 44L152 49Z'],
[9,'M151 49','807f77','696c69'],[10,'M156 84','5d7779','516e70'],
[14,'M75 44','e9b74f','f4c766','M75 44L82 36L86 30L103 31L95 34L88 35L82 43Z'],
[14,'M76 44','f7d273','ffe494','M80 40L86 31L98 32L87 33L84 38Z'],
[14,'M103 32','b77d36','ae7234','M105 34L110 36L107 54L103 57L85 57L100 55L104 47Z'],
[14,'M88 24','858375','716f68'],
[17,'M81 59','88857b','979589','M81 59L98 59L94 60L83 60.4Z'],
[17,'M81 62','898679','7a7b71'],[17,'M84 66','75756c','636563'],
[22,'M119 99','afa993','969486'],[21,'M65 102','858377','79796e']
]
function apply(s,n,stats){
 if(!n)return s
 return s.replace(/<path data-part="(\d+)"[^>]*? d="([^"]+)" fill="(#[\da-f]+)"[^>]*>/g,(p,part,d,c)=>{
 if(c==='#0c0c0e')return p
 let index=controls.findIndex(([i,k])=>i==part&&d.startsWith(k))
 if(index<0)return p
 if(stats)stats.push(index)
 const rule=controls[index]
 if(n===2&&rule[4])p=p.replace(d,rule[4])
 return p.replace(c,'#'+rule[n+1])
 })
}
module.exports={scene,apply}
if(require.main===module){
 const seen=new Set()
 for(let f=0;f<576;f++){let s=scene(f/60),a=[];apply(s,2,a);seen.add(a.join(','))}
 console.log(seen.size,[...seen].slice(0,5))
}

