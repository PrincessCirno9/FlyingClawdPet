module.exports=(A,{blank,rect,body,B,D,K})=>{
const W='faf9f5',S='d2d1c7',G='8b8b8b',Y='f2b84b',U='6a9bcc',N='5e5d59',R='c6413f',L='7a9a5b',O='c6613f',C='ebdbbc',M='9c4a2e',P='9ec5f4',X='30302e';
const g=(name,n,ms,fn)=>{A[name]=[...Array(n)].map((_,f)=>{const q=blank();fn(q,f);return{ms,g:q}})};
const ln=(q,c,x0,y0,x1,y1)=>{const n=Math.max(Math.abs(x1-x0),Math.abs(y1-y0),1);for(let i=0;i<=n;i++)rect(q,c,Math.round(x0+(x1-x0)*i/n),Math.round(y0+(y1-y0)*i/n),1,1)};
// Live helpers use independent windows and are counted from per-session events.
// writing a letter with a quill
g('write',36,110,(q,f)=>{const row=Math.floor(f/9)%4,px=f%9;body(q,{ex:1,ey:1,r:null});rect(q,S,37,21,14,16);rect(q,W,37,20,14,16);for(let r=0;r<=row;r++){const w=r<row?[10,8,10,6][r]:px+1;rect(q,G,39,23+r*3,Math.min(10,w),1)}const hx=39+px,hy=23+row*3;ln(q,U,hx+1,hy-1,hx+5,hy-7);rect(q,U,hx+4,hy-8,3,3);rect(q,P,hx+6,hy-9,1,2);rect(q,B,35,27+(px%2),3,4)});
// a little browser window with a page that scrolls
g('web',32,120,(q,f)=>{body(q,{ex:1,ey:f%16<8?-1:0,l:4,r:f%8<4?2:4});rect(q,N,39,8,16,17);rect(q,W,40,11,14,13);rect(q,S,40,9,14,1);rect(q,R,40,9,1,1);rect(q,Y,42,9,1,1);rect(q,L,44,9,1,1);const o=f%16;for(let i=0;i<6;i++){const y=12+i*4-Math.floor(o/4);if(y<11||y>22)continue;if(i%3===0){rect(q,[P,Y,L][i%2],41,y,5,Math.min(3,24-y));rect(q,G,47,y,6,1)}else{rect(q,G,41,y,12-(i%2)*3,1);if(y<23)rect(q,S,41,y+1,9,1)}}const cx=46+Math.round(3*Math.sin(f/5)),cy=17+Math.round(2*Math.cos(f/4));rect(q,K,cx,cy,1,4);rect(q,K,cx+1,cy+1,1,2);rect(q,K,cx+2,cy+2,1,1)});
// Only the main crab waves. The number of helpers comes from the session.
g('helper',60,40,(q,f)=>{
  const t=f%30,lift=Math.round(3*Math.cos(2*Math.PI*f/10));
  body(q,{eyes:'open',ex:t<14?-1:t<16?0:t<29?1:0,l:null,r:null});
  rect(q,B,15,20-lift,4,4);rect(q,B,35,20+lift,4,4);
  for(const side of [-1,1]){
    const x=(side<0?3:44)-side*Math.round((1-Math.cos(Math.PI*t/15))*.5);
    if(t<10){const height=Math.min(3,t,10-t);rect(q,Y,x+3,26-height,1,height);rect(q,Y,x+3,27,1,1)}
  }
});
// hammering on a small box
g('hammer',40,32,(q,f)=>{
  const t=f%20,hit=t>=7&&t<=9;
  const drop=t<7?(t/7)**2:hit?1:.5+.5*Math.cos((t-9)/11*Math.PI);
  const a=-.97*(1-drop),cs=Math.cos(a),sn=Math.sin(a);
  const hy=Math.round(19+8*drop),x=37+Math.round(10*cs),y=hy+Math.round(10*sn);
  body(q,{ex:1,ey:1,r:null,eyes:hit?'shut':'open'});
  rect(q,N,42,31,11,6);rect(q,G,43,32,9,4);rect(q,Y,46,33,3,2);
  ln(q,M,37,hy,x,y);ln(q,M,37,hy+1,x,y+1);
  for(let v=-4;v<=4;v++)for(let u=-4;u<=4;u++){
    const along=u*cs+v*sn,cross=-u*sn+v*cs;
    if(Math.abs(along)<=1.9&&Math.abs(cross)<=3.6)
      rect(q,cross<-2?G:N,x+u,y+v,1,1);
  }
  rect(q,B,35,hy-1,4,4);
  if(hit)for(const [sx,sy]of [[41,28],[50,26],[51,29]])rect(q,Y,sx+(sx<45?-1:1)*(t-7),sy-(t-7),1,1);
});
// dizzy: stars circling, body swaying
g('dizzy',30,90,(q,f)=>{const s=[0,1,1,0,-1,-1][Math.floor(f/2)%6];body(q,{eyes:'shut',l:4+s,r:4-s});for(const x of[21,31]){rect(q,B,x-1,22,4,4);const k=f%4;rect(q,K,x,23,1,1);rect(q,K,x+[1,1,0,-1][k],22+[0,2,2,1][k],1,1);rect(q,K,x+[0,1,1,0][k],24,1,1)}for(let i=0;i<3;i++){const a=f/30*Math.PI*4+i*2.1,x=27+Math.round(12*Math.cos(a)),y=15+Math.round(3*Math.sin(a));rect(q,Y,x-1,y,3,1);rect(q,Y,x,y-1,1,3)}});
// sitting on an edge (the dangling legs are drawn by the program)
g('sit',40,110,(q,f)=>{const e=f%40;body(q,{up:-4,l:5,r:5,ex:e<12?-1:e<26?1:0,ey:e<26?-1:0,eyes:[12,13,26,27].includes(e)?'shut':'open'})});
g('fishing',60,110,(q,f)=>{const pull=f>=44;body(q,{up:-4,l:5,r:null,ex:1,ey:pull?-1:1,eyes:pull?(f>=50?'happy':'wide'):f%20<2?'shut':'open'});rect(q,B,35,27,4,4);ln(q,M,37,29,51,pull?12:18);rect(q,N,40,28,2,2);if(pull){ln(q,G,51,12,51,20);rect(q,U,48,20,6,4);rect(q,U,46+(f%2),21,2,2);rect(q,P,49,22,4,1);rect(q,K,52,21,1,1)}else ln(q,G,51,18,51,36)});
g('guitar',32,100,(q,f)=>{const s=f%4;body(q,{eyes:'happy',l:4,r:null,up:f%8<4?0:1});const u=f%8<4?0:1;rect(q,M,26,28-u,10,7);rect(q,'c98a2e',27,29-u,8,5);rect(q,X,30,30-u,3,3);ln(q,M,35,29-u,46,22-u);ln(q,M,35,30-u,46,23-u);rect(q,X,46,20-u,3,3);rect(q,B,28+(s<2?0:1),27-u+(s<2?0:3),4,3);rect(q,B,38,26-u,3,4);for(const[t,x,c]of[[0,42,U],[11,49,Y],[21,12,O]]){const a=(f-t+32)%32;if(a<14){const y=16-a;rect(q,c,x,y,2,2);rect(q,c,x+1,y-4,1,5);rect(q,c,x+2,y-4,2,1)}}});
g('phone',40,120,(q,f)=>{const lol=f%20>=14;body(q,{ex:1,ey:1,l:4,r:null,eyes:lol?'happy':'open',up:lol&&f%2?1:0});rect(q,X,36,22,7,11);rect(q,P,37,23,5,9);const o=f%7;for(let i=0;i<3;i++){const y=23+((i*3+7-o)%9);rect(q,W,37,y,3+(i%2),1)}if(f%10>6)rect(q,R,41,24,1,1);rect(q,B,35,28,3,4)});
g('sweep',32,95,(q,f)=>{const t=f%16<8?f%8:7-f%8,x=36+Math.round(t*1.2);body(q,{ex:1,ey:1,r:null,up:f%4<2?0:1});rect(q,B,35,25,3,4);ln(q,M,37,19,x+5,31);rect(q,Y,x+2,31,8,2);for(let i=0;i<4;i++)rect(q,'c98a2e',x+2+i*2,33,1,4);for(const[i,a]of[[47,34],[50,32],[53,35]])if(t>4)rect(q,S,i+(t-4),a-(f%3),2,1)});
g('sparkler',40,80,(q,f)=>{const s=f%8<4;body(q,{eyes:'happy',l:s?3:4,r:-4,up:f%8<2?1:0});ln(q,N,37,18,40,9);const cx=41,cy=7;rect(q,W,cx-1,cy-1,2,2);for(let i=0;i<9;i++){const a=i*0.7+f*1.3,d=2+((i*5+f*3)%6);rect(q,[Y,O,W,'f0eee6'][i%4],cx+Math.round(d*Math.cos(a)),cy+Math.round(d*Math.sin(a)*.85),1,1)}});
return{write:[0,35],web:[0,31],helper:[0,59],hammer:[0,39]}};
