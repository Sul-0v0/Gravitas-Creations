// Fix the backing hand in the user's 735-pose operator clip. Never touch a different take.
'use strict';
const fs=require("node:fs"),path=require("node:path"),crypto=require("node:crypto"),assert=require("node:assert/strict");
const file=path.join(__dirname,'pose.bin'),b=fs.readFileSync(file);
const sha=()=>crypto.createHash("sha256").update(b).digest("hex");
const before="f5adfcd4abe1ed86098177589a53a222e3bcb644e36bc814f9c61f7a15427d5b";
const after="1c4eadb723bfceba5edbf37dbc11270ef9d2a2d635124f70c6333ed3088f9066";
const old=sha();
assert.ok([before,after].includes(old),"Unexpected clip. Recheck operator hand assignments before building.");
assert.equal(b.readUInt32LE(0),735);
let p=32+b.readUInt32LE(16),frames=[],names=new Map();
for(let i=0;i<735;i++){
 const n=b.readUInt32LE(p+16); p+=20;
 frames.push(Array.from({length:n},(_,j)=>p+60*j)); p+=60*n;
}
let n=b.readUInt32LE(p);p+=4;
while(n--){
 const hash=b.readInt32LE(p),len=b.readUInt32LE(p+4);p+=8;
 names.set(hash,b.toString("utf8",p,p+len));p+=len;
}
assert.equal(p,b.length);
for(let i=250;i<=361;i++){
 const ptr=frames[i][17];
 assert.equal(names.get(b.readInt32LE(ptr)),"hand_paint");
 const inFix=i>=251 && i<=259;
 const value=b.readInt32LE(ptr+4);
 assert.equal(value,i===250 || i===361 ? 0 : inFix && old===before ? 11 : 10,"wrong grip at "+i);
 if(inFix && old===before)b.writeInt32LE(10,ptr+4);
}
assert.equal(sha(),after);
if(old===before)fs.writeFileSync(file,b);
console.log("V115: back of glove for all 110 lever grip poses. Frames 251-259 "+(old===before?"repaired":"verified")+".");