const prev=require('./state342')
const idleLength=7.2,waitAt=.9
const screen=/(<g id="screen"><path [^>]*\/><path [^>]*\/>)[\s\S]*?(?=<\/g><g id="light")/
const dots=t=>prev.frame('idle',t).match(/<circle cx="23" cy="103.5".*?\/><circle [^>]+\/><circle [^>]+\/>/)[0]
const sprites={
  smile:['.##.......##.','.##.......##.','.##.......##.','.............','...#.....#...','....#####....'],
  blink:['.............','.............','###.......###','.............','...#.....#...','....#####....'],
  curious:['..........##.','..##......##.','..##......##.','..##.........','......###....','......#.#....','......###....'],
  happy:['..#.......#..','.#.#.....#.#.','#...#...#...#','.............','...#######...','....#####....','.....###.....'],
  sleepy:['.............','.............','###.......###','.............','.....###.....','.....#.#.....','.....###.....'],
  notice:['...##......##','...##......##','...##......##','.............','.......###...','.......#.#...','.......###...'],
  wink:['.##..........','.##.......##.','.##......#...','..........##.','...#.....#...','....#####....']
}
const rest=[[1.05,'smile'],[1.16,'blink'],[1.74,'smile'],[2.82,'curious'],[2.93,'blink'],[4.13,'happy'],[4.68,'smile'],[5.08,'wink'],[5.66,'smile'],[6.48,'sleepy'],[6.58,'blink'],[7.2,'smile']]
function face(id){
 const rows=sprites[id]
 let d=''
 rows.forEach((row,y)=>{for(const run of row.matchAll(/#+/g)){const w=run[0].length;d+='M'+run.index+' '+y+'h'+w+'v1h-'+w+'Z'}})
 const y=id==='sleepy'?99.6:98.6
 return '<g transform="matrix(1.39 -.062 -.11 1.39 19.65 '+y+')" fill="#cdffa4" stroke="none"><path d="'+d+'" stroke="#aaff76" stroke-width=".56" opacity=".17"/><path d="'+d+'"/></g>'
}
function frame(state,t=0){
 if(state==='working')return prev.frame(state,t)
 let source=prev.frame(state,t),content
 if(state==='idle') content=face(rest.find(([end])=>(t%idleLength)<end)[1])
 else if(state==='ready')content=dots(t+prev.loadingDuration-waitAt)
 else if(state==='loading')content=t>=waitAt?dots(t-waitAt):face(t<.12?'smile':t<.43?'notice':t<.53?'blink':t<.69?'notice':'happy')
 if(!screen.test(source))throw Error('display not found')
 return source.replace(screen,(_,plate)=>plate+content)
}
module.exports={...prev,frame,idleLength,waitAt}
if(require.main===module){
 const assert=require('assert')
 for(let i=0;i<=72;i++){
 const t=i/60,s=frame('loading',t)
 assert(!s.match(screen)[0].includes('M28 108L24 107'));assert.strictEqual(s.includes('cy="103.5"'),t>=waitAt)
 assert.strictEqual(s.replace(screen,''),prev.frame('loading',t).replace(screen,''))
 }
 assert.strictEqual(frame('loading',0),frame('idle',0))
 assert.strictEqual(frame('loading',1.2),frame('ready',0))
 console.log('display checks passed')
}

