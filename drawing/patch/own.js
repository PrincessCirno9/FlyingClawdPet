// second pass over my own moves: a hand really holds the thing and moves with it. Replaces the first versions.
module.exports=(A,{blank,rect,body:raw,B,D,K})=>{
const W='faf9f5',S='d2d1c7',G='8b8b8b',N='5e5d59',X='30302e',R='c6413f',O='c6613f',Y='f2b84b',T='c98a2e',M='9c4a2e',C='ebdbbc',U='6a9bcc',P='9ec5f4',I='c2d9f0',L='7a9a5b',Z='5a3a22',J='2f4a7c';
const map={W,S,G,N,X,R,O,Y,T,M,C,U,P,I,L,Z,J,K,B,D};const g=(name,n,ms,fn)=>{A[name]=[...Array(n)].map((_,f)=>{const q=blank();fn(q,f);return{ms,g:q}})};
const sp=(q,x,y,rows)=>rows.forEach((r,j)=>[...r].forEach((c,i)=>{if(c!=='.')rect(q,map[c],x+i,y+j,1,1)}));
const ln=(q,c,x0,y0,x1,y1,w=1,h=1)=>{const n=Math.max(Math.abs(x1-x0),Math.abs(y1-y0),1);for(let i=0;i<=n;i++)rect(q,c,Math.round(x0+(x1-x0)*i/n),Math.round(y0+(y1-y0)*i/n),w,h)};
// body with its feet on the ground: when it bobs up the legs stretch
const body=(q,o)=>{raw(q,o);const u=o.up||0;if(u>0)for(const x of[19,23,29,33])rect(q,B,x,33,2,4)};
const arm=(q,x0,y0,x1,y1,t=4)=>ln(q,B,x0,y0,x1,y1,t,t);const sin=(f,n)=>Math.sin(f/n*2*Math.PI);
// ---------- broom: held right at the short hand, it turns around the hand
g('sweep',32,80,(q,f)=>{const s=sin(f,16),v=Math.cos(f/16*2*Math.PI),b=f%8<4?0:1,hy=23+b;body(q,{ex:1,ey:1,r:null,up:b,l:4+b});const px=37,tx=Math.round(px-3*s),bx=Math.round(px+2+4*s);ln(q,M,tx,10,bx,30,2,1);
 rect(q,N,bx-1,30,4,2);for(let j=0;j<5;j++){const w=[6,7,8,8,9][j],x=bx+1-(w>>1)-Math.round(v*j*.55);for(let i=0;i<w;i++)rect(q,(i+1)%3?Y:T,x+i,32+j,1,1)}
 rect(q,B,35,hy,4,4);if(v>.2&&s>-.4)for(const[i,j]of[[6,35],[8,33],[9,36],[11,34]]){const k=Math.round((s+.4)*4);if(k>1&&bx+i+k<56)rect(q,S,bx+i+k-2,j-(k>3?1:0),i%2?1:2,1)}});
// ---------- watering can: tipped by its handle, then put down next to the pot
const can=['..NNN......','.N...N.....','.N.UUUUU..U','.N.UUUUU.UU','..NUUUUUUU.','...UUUUUU..','...UUUUU...','...SUUUU...'],tip=['..NNN......','.N..UUU....','.N.UUUUU...','..NUUUUUU..','...UUUUUUU.','....UUU.UUU','....SU...UU'];
g('flower',64,105,(q,f)=>{const w=f<34,fin=f>=48;body(q,{ex:1,ey:f<14||fin?0:1,r:null,eyes:fin?'happy':f===20||f===40?'shut':'open',l:fin&&f%8<4?-4:4});
 if(w){const t=f>=3;sp(q,37,t?17:20,t?tip:can);rect(q,B,35,t?17:22,4,t?6:4);if(f>4)for(let i=0;i<4;i++){const d=(f*2+i*3)%10;rect(q,P,47+(i%2),24+d,1,2)}}else{sp(q,36,19+Math.min(10,(f-34)*4),can);rect(q,B,35,25,4,4)}
 rect(q,O,46,34,8,3);rect(q,M,45,33,10,1);const h=Math.min(9,Math.max(0,Math.floor((f-14)/3)));if(h)rect(q,L,49,33-h,1,h);if(h>4){rect(q,L,47,30,2,1);rect(q,L,50,29,2,1)}if(f>43){const y=33-h-3,o=f>45;rect(q,R,48,y+(o?-1:0),3,o?5:3);if(o)rect(q,R,47,y,5,3);rect(q,Y,49,y+1,1,1)}});
// ---------- magnifier: scans the ground, then a look through it with one huge eye
const lens=(q,x,y)=>{sp(q,x,y,['...NNNNN...','.NN.....NN.','.N.......N.','N.........N','N.........N','N.........N','N.........N','N.........N','.N.......N.','.NN.....NN.','...NNNNN...'])};
// The lens follows the hand all the way to the eye and back. The magnified
// pupil is clipped to the moving glass rather than swapped in as a new pose.
g('search',110,38,(q,f)=>{
  const s=f<=56?sin(f,56):0;
  const p=.5-.5*Math.cos(Math.PI*Math.max(0,Math.min(1,(f-56)/16,(110-f)/16)));
  const x=Math.round(41+2*s-14*p),y=Math.round(15+2*Math.abs(s)+3*p);
  const hy=Math.round(25+Math.abs(s)+2*p),blink=f===21||f===22||(f>=81&&f<=83);
  body(q,{ex:p<.6?1:0,ey:Math.abs(s)>.55?1:0,r:null,eyes:blink?'shut':'open'});
  const cx=x+5,cy=y+5,dx=37-cx,dy=hy+1-cy,len=Math.max(1,Math.hypot(dx,dy));
  ln(q,M,37,hy+1,Math.round(cx+dx*5/len),Math.round(cy+dy*5/len),2,2);
  for(let v=-4;v<=4;v++)for(let u=-4;u<=4;u++){
    if(u*u+v*v>=25)continue;
    const xx=cx+u,yy=cy+v,face=xx<=34&&yy>=21;
    const pupil=Math.abs(xx-32)<=2 && Math.abs(yy-23)<=(blink?0:2);
    rect(q,pupil&&p>.6?K:face?'d98977':I,xx,yy,1,1);
  }
  lens(q,x,y);rect(q,W,x+2,y+2,2,1);rect(q,W,x+2,y+3,1,2);
  rect(q,B,35,hy,4,4);
});
// ---------- writing: a typewriter on the desk, the page climbs out line by line (a white pad on the belly looked like teeth)
const desk=q=>{rect(q,M,35,30,21,2);rect(q,M,37,32,2,5);rect(q,M,52,32,2,5)};
g('write',36,95,(q,f)=>{const out=f>=32,r=out?3:Math.floor(f/8),p=out?7:f%8,ding=!out&&p===7,k=f%2;body(q,{ex:1,ey:out?-1:p<4?1:0,r:null,l:4+(f%4<2?0:1),eyes:f===13?'shut':out?'happy':'open'});desk(q);const c=out?0:2-Math.round(p*4/7),x=43+c,h=6+r*2,up=out?(f-31)*4:0,top=20-h-up;
 if(top>-12){rect(q,W,x,Math.max(0,top),10,Math.min(20,20-up)-Math.max(0,top));rect(q,S,x+9,Math.max(0,top),1,Math.min(20,20-up)-Math.max(0,top));for(let i=0;i<=r;i++){const w=i<r||out?[7,5,7,4][i]:Math.min(p,[7,5,7,4][i]),y=18-(r-i)*2-up;if(w&&y>=0)rect(q,i===3&&out?R:G,x+1,y,w,1)}}
 rect(q,G,40+c,19,1,3);rect(q,G,56+c-1,19,1,3);rect(q,X,41+c,19,Math.min(14,15-c),2);rect(q,U,41,21,13,4);rect(q,J,41,24,13,1);rect(q,U,39,25,15,4);rect(q,J,39,29,15,1);for(let i=0;i<6;i++){rect(q,i===(f*5)%6?J:W,41+i*2,25,1,1);rect(q,i===(f*5+2)%6?J:W,40+i*2,27,1,1)}if(ding){rect(q,Y,54,14,1,3);rect(q,Y,53,15,3,1)}
 if(out)rect(q,B,35,17,4,6);else rect(q,B,35,24+k,4,4)});
// ---------- a small desk at hand height: screen on it, keyboard or mouse right under the hand
const screen=(q,c)=>{desk(q);rect(q,N,41,13,15,13);rect(q,c,42,16,13,9);rect(q,R,42,14,1,1);rect(q,Y,44,14,1,1);rect(q,L,46,14,1,1);rect(q,G,47,26,3,3);rect(q,G,45,29,7,1)};
g('cmd',32,100,(q,f)=>{const k=[0,2,0,1][f%4],run=f>=26;body(q,{ex:1,ey:run?-1:f%16<8?1:0,r:null,l:4+(f%4<2?0:1),eyes:f===14?'shut':'open'});screen(q,X);const w=[7,4,9,6,3,8,5,7],top=Math.floor(f/4);for(let i=0;i<4;i++){const j=(top+i)%8,last=i===3;rect(q,L,43,17+i*2,1,1);const n=last?Math.min(w[j],(f%4)*3):w[j];if(n)rect(q,last?W:G,45,17+i*2,Math.min(9,n),1)}
 rect(q,S,35,28,8,2);for(let x=36;x<43;x+=2)rect(q,G,x,28,1,1);rect(q,B,35,24-(k>1?1:0)+(k===0?0:0),4,4)});
g('web',32,110,(q,f)=>{const m=Math.round(1.2*sin(f,20)),click=f%16>13;body(q,{ex:1,ey:f%16<8?-1:0,l:4,r:null,eyes:f===11?'shut':'open'});screen(q,W);const o=Math.floor(f/4)%8;for(let i=0;i<4;i++){const y=17+i*4-o;if(y<16||y>24)continue;if(i%2){rect(q,G,43,y,10,1);if(y<24)rect(q,S,43,y+1,7,1)}else{rect(q,[P,Y][i>>1],43,y,4,Math.min(3,25-y));rect(q,G,48,y,6,1);if(y<23)rect(q,S,48,y+2,4,1)}}
 const cx=47+m*2,cy=19+Math.round(1.4*Math.cos(f/5));sp(q,cx,cy,['K..','KK.','KKK','K..']);rect(q,W,36+m,27,5,3);rect(q,S,36+m,29,5,1);rect(q,click?R:G,39+m,27,1,1);rect(q,B,35,(click?25:24),4,4)});
// ---------- guitar across the belly: one hand on the neck, the other strums
const box=['..........MMMM..','..MMMMMMMMTTTTM.','.MTTTTTTTTTTTTTM','.MTTTTXXXTTTTTTM','.MTTTXXXXXTTTTM.','.MTTTXXXXXTTTM..','.MTTTTXXXTTTTM..','.MTTTTTTTTTTM...','..MMTTTTTTMM....','....MMMMMM......'];
g('guitar',32,95,(q,f)=>{const u=f%8<4?0:1,s=[0,2,3,2][f%4],c=f%16<8?0:3;body(q,{eyes:'happy',l:null,r:null,up:u,ex:0});const y=26-u;sp(q,19,y,box);ln(q,M,34,y+2,47,y-7,2,2);for(let i=0;i<4;i++)rect(q,T,36+i*3,y+1-i*2,1,1);rect(q,Z,47,y-10,4,4);rect(q,T,48,y-9,2,2);for(const[i,j]of[[46,-9],[46,-7],[51,-10],[51,-8]])rect(q,G,i,y+j,1,1);ln(q,C,22,y+5,33,y+3);
 rect(q,B,35,(c?22:23)-u,4,4);rect(q,B,20,y+1+s,4,4);rect(q,D,20,y+5+s,4,1);for(const[t,x,k]of[[0,42,U],[11,51,Y],[21,12,O]]){const a=(f-t+32)%32;if(a<11){const z=(t===0?15:t===11?15:17)-a;rect(q,k,x,z,2,2);rect(q,k,x+1,z-4,1,5);rect(q,k,x+2,z-4,2,1)}}});
// ---------- cookie on the hand, bitten from the mouth side, the last bit goes in with the hand
const bite=[['..TTTT..','.TTTTTT.','TTZTTTTT','TTTTTZTT','TTTTTTTT','TZTTTTZT','.TTTTTT.','..TTTT..'],['........','....TTT.','...TTTTT','.TTTTZTT','TTTTTTTT','TZTTTTZT','.TTTTTT.','..TTTT..'],['........','.....TT.','....TTTT','....TZTT','...TTTTT','....TTZT','...TTTT.','....TT..'],['........','........','......TT','......TT','.....TTT','.....TZT','......T.','........']];
g('snack',46,95,(q,f)=>{const b=Math.floor(f/9),chew=f<36&&f%9>=4,fin=f>=36;body(q,{eyes:fin?'happy':chew&&f%9<6?'wide':chew?'shut':'open',ex:chew?0:1,r:null,up:chew&&f%9>5&&f%2?1:0,l:fin&&f%6<3?-4:4});if(fin){rect(q,B,35,25,4,4);if(f<41)for(const[x,y]of[[37,31],[40,32],[36,33]])rect(q,T,x,Math.min(36,y+(f-36)*2),1,1);return}
 const n=Math.min(3,b+(chew&&f%9>5?1:0)),gone=b===3&&f%9>5,x=chew?[35,34,32,30][b]:36,y=chew?20:19;if(!gone)sp(q,x,y,bite[n]);rect(q,B,35,y+8,4,4);if(chew&&f%9>5)for(let i=0;i<3;i++)rect(q,i%2?Z:T,36+i*2+(f%2),Math.min(36,31+((f*2+i*3)%6)),1,1)});
// ---------- blowing bubbles, none cut off at the side
g('bubbles',54,100,(q,f)=>{const blow=f%18<7;body(q,{ex:1,eyes:blow?'shut':'open',ey:blow?0:-1,r:null,up:blow&&f%18>1?1:0});rect(q,G,38,22,1,5);rect(q,U,37,17,3,1);rect(q,U,37,21,3,1);rect(q,U,36,18,1,3);rect(q,U,40,18,1,3);rect(q,B,35,25,4,4);
 for(let i=0;i<3;i++){const a=f-i*18-4;if(a<0||a>30)continue;const r=Math.min(6,2+Math.floor(a/2)),x=Math.min(55-r,41+Math.floor(a*.3)+(a%10<5?0:1)),y=17-Math.floor(a*.5);if(a>28){for(const[p,z]of[[0,0],[5,0],[0,5],[5,5]])rect(q,P,x+p,y+z,1,1);continue}const m=Math.max(1,r-2);rect(q,P,x+1,y,m,1);rect(q,P,x+1,y+r-1,m,1);rect(q,P,x,y+1,1,m);rect(q,P,x+r-1,y+1,1,m);if(r>3)rect(q,W,x+1,y+1,1,1)}});
// ---------- dribbling a ball at its side (a ball on the head would go through hats)
g('ball',36,60,(q,f)=>{const p=f%12,d=p<5?p/5:p<6?1:1-(p-6)/6,e=p<5?d*d:p<6?1:1-Math.pow(1-d,2)*1,y=Math.round(23+8*(p<5?d*d:p<6?1:1-Math.pow((p-6)/6,.6))),flat=p===5;const hy=p<4?y-4:p<8?22:19+((p-8)>>1)*0;body(q,{ex:1,ey:y>28?1:0,l:p<4?5:3,r:null,up:p<4?0:1});rect(q,B,35,p<4?Math.min(25,y-3):p<8?20:19,4,4);
 const x=37;if(flat){rect(q,R,x-1,33,8,3);rect(q,R,x,32,6,5);rect(q,W,x+1,33,2,1)}else{rect(q,R,x+1,y,4,6);rect(q,R,x,y+1,6,4);const s=Math.floor(f/3)%4;rect(q,W,x+[1,3,3,1][s],y+[1,1,3,3][s],2,2)}});
// ---------- a letter: catch it, open it, read it at the side, held in the short hand
const env=(q,x,y,open)=>{rect(q,G,x,y,14,9);rect(q,W,x+1,y+1,12,7);if(open){rect(q,G,x+1,y+1,12,1);rect(q,S,x+1,y+2,12,1)}else{for(let i=0;i<5;i++){rect(q,G,x+1+i,y+1+i,1,1);rect(q,G,x+12-i,y+1+i,1,1)}rect(q,R,x+6,y+4,2,2)}};
g('mail',34,95,(q,f)=>{if(f<4){body(q,{l:-4,r:-4,ey:-1,eyes:f<3?'wide':'happy'});env(q,20,[0,3,7,11][f],false);return}
 body(q,{l:4,r:null,ex:1,ey:f<14?0:f%12<4?-1:f%12<8?0:1,eyes:f>=30?'happy':f===9||f===22?'shut':'open'});if(f<10)env(q,f<5?33:37,f<5?15:18,false);else if(f<14){const n=(f-9)*2;rect(q,W,39,20-n,10,n+1);env(q,37,19,true)}
 else{rect(q,W,38,13,12,15);rect(q,S,49,13,1,15);rect(q,S,38,27,12,1);for(let i=0;i<5;i++)rect(q,G,40,15+i*2,[7,8,5,8,4][i],1);rect(q,R,45,24,2,2)}rect(q,B,35,f<5?17:24,4,f<5?6:4)});
// ---------- reading: the cover faces you, now and then a page goes over
g('read',46,120,(q,f)=>{const p=f%16-13;body(q,{ex:f%8<4?-1:1,ey:0,l:null,r:null,eyes:f===20?'shut':'open'});rect(q,J,18,26,18,10);rect(q,W,19,25,16,1);rect(q,U,19,27,7,8);rect(q,U,28,27,7,8);rect(q,'5598e7',19,27,7,1);rect(q,'5598e7',28,27,7,1);rect(q,Y,29,29,5,1);rect(q,Y,30,31,3,1);if(p===0)rect(q,W,29,24,4,1);else if(p===1){rect(q,W,25,22,4,3);rect(q,S,25,22,1,3)}else if(p===2)rect(q,W,21,24,4,1);rect(q,B,15,28,4,4);rect(q,B,35,28,4,4)});
// ---------- calling you: the mark stays beside the head, clear of any hat
g('call',12,90,(q,f)=>{const h=[0,2,3,2,0,0][f%6],s=f<6;raw(q,{up:h,eyes:'wide',l:s?-4:4,r:s?4:-4});const y=(f%6<3?9:10)-(h>1?1:0),x=s?41:12;rect(q,Y,x,y,2,5);rect(q,Y,x,y+6,2,2)});
// ---------- launching a message from the phone
g('send',27,90,(q,f)=>{const shot=f>=10,kick=f===10||f===11,o=kick?1:0;body(q,{ex:1,ey:shot?-1:0,l:shot&&f<16?2:4,r:null,up:kick?-1:0,eyes:kick?'shut':f>20&&f%6<1?'shut':'open'});const x=37,y=8+o;rect(q,X,x,y,8,12);rect(q,P,x+1,y+1,6,9);rect(q,G,x+3,y+10,2,1);rect(q,B,35,17+o,4,6);
 if(!shot){const e=Math.max(0,f-4),z=y+6-Math.min(4,Math.floor(e/2));rect(q,W,x+2,z,4,3);rect(q,R,x+3,z+1,1,1)}else{const a=f-10;if(a<9){const r=2+a;for(const[dx,dy]of[[-r,-1],[r,-1],[-r+1,-2-(r>>1)],[r-1,-2-(r>>1)]])rect(q,Y,x+4+dx,y-1+dy,1,2)}if(a<5)rect(q,S,x+9+a,y+10,2,2);rect(q,W,x+2,y+3,4,1);rect(q,W,x+2,y+5,a%6<3?4:3,1)}});
// ---------- small ones: phone, sparkler: feet stay on the ground
g('phone',40,120,(q,f)=>{const lol=f%20>=14,u=lol&&f%2?1:0;body(q,{ex:1,ey:1,l:4,r:null,eyes:lol?'happy':'open',up:u});rect(q,X,37,20,8,12);rect(q,P,38,21,6,10);const o=f%7;for(let i=0;i<3;i++){const y=21+((i*3+7-o)%9);rect(q,W,39,y,3+(i%2),1)}if(f%10>6)rect(q,R,42,22,1,1);rect(q,B,35,26-u,4,4)});
g('sparkler',40,80,(q,f)=>{const s=f%8<4;body(q,{eyes:'happy',l:s?3:4,r:-4,up:f%8<2?1:0});ln(q,N,37,17,41,9);const x=42,y=7;rect(q,W,x-1,y-1,2,2);for(let i=0;i<9;i++){const a=i*.7+f*1.3,d=2+((i*5+f*3)%6);rect(q,[Y,O,W,'f0eee6'][i%4],x+Math.round(d*Math.cos(a)),y+Math.round(d*Math.sin(a)*.85),1,1)}});
return{sweep:[0,31],search:[0,109],write:[0,35],cmd:[0,31],web:[0,31],ball:[0,35],mail:[14,29],read:[0,45],call:[0,11],send:[18,26]}};
