const old=require('./interrupt344')
const eyes=[
 'M1 0h2v3H1ZM10 0h2v3h-2Z',
 'M0 2h2V1h2v2H2v1H0ZM9 1h2v1h2v2h-2V3H9Z',
 'M0 2h4v1.4H0ZM9 2h4v1.4H9Z'
]
const frown='M3 7V5.45H4.2V4.5H8.8V5.45H10V7H8.4V5.95H4.6V7Z'
const lips=[frown,'M4 7V5.8H4.9V5H8.1V5.8H9V7H7.6V6.2H5.4V7Z','M4.5 5.5h4V7h-4Z']
function revise(s,u,variant=1){
 if(!variant||!s.includes('#ff6258'))return s
 const blink=u>.06&&u<.17
 const d=(blink?'M0 2H4V3H0ZM9 2H13V3H9Z':eyes[variant-1])+' '+lips[variant-1]
 return s.replace(/<path d="[^"]+" fill="#ff6258"[^>]+\/>/,'<path d="'+d+'" fill="#ff6258" stroke="none"/>')
}
function sequence(t,reason='away',at=136/30,hold=1.1,variant=1){
 const s=old.sequence(t,reason,at,hold)
 return reason==='away'?revise(s,t-at,variant):s
}
module.exports={...old,revise,sequence,freeze:(at,u,reason='away',hold=1.1,variant=1)=>revise(old.freeze(at,u,reason,hold),u,variant)}

