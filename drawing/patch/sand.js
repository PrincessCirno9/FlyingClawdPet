// digging itself into the sand when the cache is about to run out: dig in, stay buried with only the eyes out, pop out again
module.exports=(A,{blank,rect,body,B,D,K})=>{const E='ebc88f',F='d3a866',L='f7e2b8';const g=[];
const grain=(q,x,y,c)=>{if(x>=0&&x<56&&y>=0&&y<37)rect(q,c,x,y,1,1)};
// a heap of sand h rows high in front of the body
const heap=(q,h,slide)=>{for(let j=0;j<h;j++){const y=36-j,w=[17,16,15,14,13,12,11,9][Math.min(7,j)]-(h<4?3-h:0);rect(q,E,27-w,y,w*2,1);rect(q,F,27+w-3,y,3,1);if(j===h-1)rect(q,L,27-w+2,y,w*2-5,1)}if(h>4)for(const[x,y,c]of[[16,35,F],[22,34,F],[31,33,F],[36,35,E],[25,36,F],[19,32,L],[34,36,E]])rect(q,c,x,y,2,1);if(slide>=0&&h>5){grain(q,18+slide,31+slide,L);grain(q,19+slide,31+slide,L)}};
const add=(ms,fn)=>{const q=blank();fn(q);g.push({ms,g:q})};
for(let f=0;f<16;f++)add(80,q=>{const d=f<2?0:Math.min(6,Math.floor((f-1)*.55)),w=f>1&&f<13?(f%2?1:-1):0,t=blank();body(t,{up:-d,ex:0,ey:f<13?1:0,eyes:f===14?'shut':'open',l:f<12?(f%2?4:6):null,r:f<12?(f%2?6:4):null});for(let y=0;y<37;y++)for(let x=0;x<56;x++){const c=t[y][x];if(c&&x+w>=0&&x+w<56)q[y][x+w]=c}q.head=[t.head[0]+2*w,t.head[1]];if(f>1)heap(q,Math.min(6,Math.floor((f-1)*.55)),-1);
 if(f>1&&f<13)for(const s of[-1,1])for(let i=0;i<3;i++){const a=(f*2+i*3)%8;grain(q,27+s*(13+a+i),33-Math.round(6*Math.sin(a/8*Math.PI))-i,[E,L,F][i]);grain(q,27+s*(14+a+i),33-Math.round(6*Math.sin(a/8*Math.PI))-i,E)}});
for(let f=0;f<40;f++)add(130,q=>{const e=f<8?-1:f<14?0:f<24?1:0,shut=[7,14,23].includes(f)||f>=28,b=f>=28&&f%8<4?0:0;body(q,{up:-6,ex:shut&&f>=28?0:e,ey:0,eyes:shut?'shut':'open',l:null,r:null});heap(q,6,f>=16&&f<21?f-16:-1)});
for(let f=0;f<9;f++)add(75,q=>{const h=[-6,-2,2,5,5,3,0,0,0][f];body(q,{up:h,eyes:f<6?'happy':'open',l:f>0&&f<7?-4:4,r:f>0&&f<7?-4:4});if(h>0)for(const x of[19,23,29,33])for(let y=37-h;y<37;y++)q[y][x]=q[y][x+1]=null;heap(q,[6,6,5,4,3,2,1,0,0][f],-1);if(f>0&&f<7)for(let i=0;i<9;i++){const s=i%2?1:-1,a=f+i*.4;grain(q,Math.round(27+s*(6+a*2.1+i)),Math.round(30-a*4.4+a*a*.62+i%3),[E,L,F][i%3]);if(i%3===0)grain(q,Math.round(28+s*(6+a*2.1+i)),Math.round(30-a*4.4+a*a*.62),E)}});
A.sand=g;return{sand:[16,55]}};
