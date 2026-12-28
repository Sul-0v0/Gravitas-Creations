const {scene,apply:outline}=require('./look333')
// Local paint shapes inherit their part's transform. No geometry or outline edits.
const panels=[
 [1,'M44 90L','#445e60',[
 ['#233444','M52 94L55 95L60 136L54 139L14 137L11 134L48 136L51 132L49 113L52 115Z'],
 ['#a6c5ad','M46 94L50 96L51 108L49 106L48 112Z']]],
 [1,'M6 131L','#476364',[
 ['#9cbaaa','M14 89L21 84L47 87L53 92L34 90L30 92L15 94L13 109L10 118Z'],
 ['#789e96','M11 122L18 119L36 121L23 124L19 131L10 130Z M14 132L37 132L33 134L22 135Z']]],
 [1,'M11 97L','#476364',[
 ['#90b9ac','M20 37L39 35L43 42L34 54L29 54L25 64L20 62L16 77L19 50L17 43Z'],
 ['#243b48','M32 56L43 45L42 60L35 66L31 85L19 82L25 79L26 73Z']]],
 [1,'M57 138L','#41595c',[
 ['#243242','M110 139L148 137L159 131L181 129L187 136L183 140Z']]],
 [1,'M22 134L','#476364',[
 ['#98b6a3','M126 134L146 107L177 103L183 108L169 107L165 110L148 111L139 125L134 126L131 135Z M144 132L177 129L168 132L149 135Z'],
 ['#202f42','M183 109L188 112L190 136L184 141L179 138L183 133L181 121L184 123Z']]],
 [1,'M64 141L','#303f47',[
 ['#748983','M69 133L74 130L117 131L111 133L89 132L84 134Z']]],
 [1,'M40 40L','#77776e',[
 ['#ddd3a9','M43 41L80 40.6L74 42L64 42L63 43L43 44Z M112 40L130 40L127 42L108 42Z']]],
 [14,'M81 35L','#dda644',[
 ['#ffe693','M75 45L86 31L103 32L101 35L95 35L92 38L86 39L84 42Z M88 49L100 47L98 50L96 50L93 52L89 52Z'],
 ['#a04b29','M76 51L85 54L95 53L102 49L102 43L105 44L106 33L109 36L106 53L103 56L80 56Z']]],
 [14,'M105 34L','#ae7234',[
 ['#673534','M106 41L109 38L106.5 53L103 56L96 56L103 54Z']]],
 [14,'M91 36L','#ab7734',[
 ['#ffcd65','M92 37L99 37L94 41L92 44Z']]],
 [7,'M141 59L','#595c61',[
 ['#c5b995','M143 58L149 47L164 40L179 43L187 51L174 46L161 46L151 50L144 66Z'],
 ['#212638','M144 70L160 81L177 81L192 67L183 81L170 88L154 85L144 75Z']]],
 [10,'M155 82L','#476364',[
 ['#263645','M151 94L160 96L172 92L175 91L174 96L168 101L155 99Z']]],
 [10,'M156 84L','#516e70',[
 ['#b6c3a9','M156 85L164 88L158 87L154 91Z']]]
]
function apply(s,n,log){
 s=outline(s,1)
 if(!n)return s
 return s.replace(/<path data-part="(\d+)" d="([^"]+)" fill="(#[\da-f]+)"[^>]*\/>/g,(p,id,d,f)=>{
 const row=panels.find(([part,prefix,c])=>id==part&&d.startsWith(prefix)&&f===c)
 if(!row)return p
 if(log)log.push(row[1])
 return p+row[3].map(([color,path])=>'<path stroke="none" fill="'+color+'" fill-opacity="'+(n===1?.23:.52)+'" d="'+path+'"/>').join('')
 })
}
module.exports={scene,apply}
if(require.main===module){
 const seen=new Set()
 for(let i=0;i<576;i++){let a=[];const s=scene(i/60);const b=apply(s,2,a);seen.add(a.join('|'));if(b.replace(/<path stroke="none" fill="#[\da-f]+" fill-opacity="0.52" d="[^"]+"\/>/g,'')!==outline(s,1))throw Error(i)}
 console.log(seen)
}
