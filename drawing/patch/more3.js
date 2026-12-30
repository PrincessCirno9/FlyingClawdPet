// messages between sessions: launch from a phone, catch and read a letter, whisper, listen (all facing right)
module.exports=(A,{blank,rect,body,B,D,K})=>{
const W='faf9f5',S='d2d1c7',G='8b8b8b',Y='f2b84b',R='c6413f',P='9ec5f4',X='30302e',U='6a9bcc',H=37,Wd=56;
const g=(name,n,ms,fn)=>{A[name]=[...Array(n)].map((_,f)=>{let q=blank();const r=fn(q,f);if(r)r.head=[q.head[0]+2*r.by,q.head[1]];return{ms,g:r||q}})};
const shift=(q,n)=>{const o=q.map(r=>r.map((_,x)=>r[x-n]??null));o.by=n;return o};
const env=(q,x,y,open)=>{rect(q,G,x,y,12,8);rect(q,W,x+1,y+1,10,6);if(open){rect(q,G,x+1,y+1,10,1);rect(q,S,x+1,y+2,10,1)}else{for(let i=0;i<4;i++){rect(q,G,x+1+i,y+1+i,1,1);rect(q,G,x+10-i,y+1+i,1,1)}rect(q,R,x+5,y+3,2,2)}};
g('send',27,90,(q,f)=>{const shot=f>=10,kick=f===10||f===11;body(q,{ex:shot?1:1,ey:shot?-1:0,l:shot&&f<16?2:4,r:null,up:kick?-1:0,eyes:kick?'shut':f>20&&f%6<1?'shut':'open'});const o=kick?1:0;rect(q,B,35,18+o,4,8);const px=36,py=8+o;rect(q,X,px,py,8,11);rect(q,P,px+1,py+1,6,8);rect(q,G,px+3,py+9,2,1);
 if(!shot){const e=Math.max(0,f-4),y=py+5-Math.min(3,Math.floor(e/2));rect(q,W,px+2,y,4,3);rect(q,R,px+3,y+1,1,1);if(f%4<2)rect(q,W,px+2,py+8,1,1)}
 else{const a=f-10;if(a<9){const r=2+a;for(const[dx,dy]of[[-r,-1],[r,-1],[-r+1,-2-(r>>1)],[r-1,-2-(r>>1)]])rect(q,Y,px+4+dx,py-1+dy,1,2)}if(a<5){rect(q,S,px-3-a,py+10,2,2);rect(q,S,px+9+a,py+10,2,2)}rect(q,W,px+2,py+3,4,1);rect(q,W,px+2,py+5,a%6<3?4:3,1)}});
g('mail',32,95,(q,f)=>{if(f<5){body(q,{l:-4,r:-4,ey:-1,eyes:f<3?'wide':'happy'});env(q,21,8+f*2,false)}
 else if(f<11){body(q,{l:null,r:null,ey:1,eyes:f===8?'shut':'open'});env(q,21,26,false);rect(q,B,17,28,4,4);rect(q,B,33,28,4,4)}
 else{const up=Math.min(9,(f-10)*3);body(q,{l:null,r:null,ey:1,ex:f%8<4?-1:1,eyes:f>=28?'happy':'open'});rect(q,W,22,30-up,10,up+1);rect(q,S,31,30-up,1,up+1);for(let i=0;i<3;i++)if(up>2+i*2)rect(q,G,23,32-up+i*2,i===2?4:7,1);env(q,21,29,true);rect(q,B,17,30,4,4);rect(q,B,33,30,4,4)}});
g('whisper',28,100,(q,f)=>{const n=f%8<4;body(q,{ex:1,l:5,r:null,eyes:f%14<2?'shut':'open'});rect(q,B,35,23,4,4);rect(q,D,35,23,1,4);const k=f%9;for(const[i,y]of[[0,23],[3,25],[6,22]]){const a=(k+i)%9;if(a<6)rect(q,W,41+a,y,a<3?2:1,1)}return shift(q,n?3:2)});
g('listen',28,100,(q,f)=>{const nod=f%10<2,wow=f>=12&&f<17;body(q,{up:nod?-1:0,ex:1,ey:0,l:4,r:null,eyes:wow?'wide':f>=23?'happy':f%11<1?'shut':'open'});const t=nod?1:0;rect(q,B,35,20+t,4,4);rect(q,D,35,20+t,1,4);if(wow){rect(q,Y,12,17,1,3);rect(q,Y,9,20,2,1);rect(q,Y,9,24,3,1)}return shift(q,2)});
return{send:[18,26],mail:[11,27],whisper:[0,27],listen:[0,27]}};
