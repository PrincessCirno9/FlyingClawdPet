const fs=require('fs'),A=require('./load.js'),P=require('./png.js');const W=56,H=37,B='d97757',D='bf694d',K='000000';
const near=(c,t)=>c&&[0,2,4].every(i=>Math.abs(parseInt(c.slice(i,i+2),16)-parseInt(t.slice(i,i+2),16))<=8);const uni=new Proxy({},{get:(_,c)=>near(c,B)?B:near(c,D)?D:near(c,K)?K:undefined});for(const f of Object.values(A))for(const x of f)x.g=x.g.map(r=>r.map(c=>uni[c]||c));
// line every animation up on the same standing spot (columns 19-34)
const stand=A.wave[0].g;const left=g=>{const r=g.findIndex(r=>r.filter(c=>c===B||c===K).length>=16);return g[r].findIndex(c=>c===B||c===K)};
for(const n of ['stretch','snooze','laptop','dance','jump','happy','race']){const d=19-left(A[n][0].g);if(d){console.log('shift',n,d);for(const x of A[n])x.g=x.g.map(r=>r.map((_,i)=>r[i-d]??null))}}
// ---------- our own drawings, same grid and palette
const blank=()=>[...Array(H)].map(()=>Array(W).fill(null)),rect=(g,c,x,y,w,h)=>{for(let j=y;j<y+h;j++)for(let i=x;i<x+w;i++)if(j>=0&&j<H&&i>=0&&i<W)g[j][i]=c};
const body=(g,o={})=>{const u=o.up||0,t=21-u;g.head=[54,t];const l=o.l===undefined?4:o.l,r=o.r===undefined?4:o.r;rect(g,B,19,t,16,12);if(l!==null)rect(g,B,15,t+l,4,l<0?6:4);if(r!==null)rect(g,B,35,t+r,4,r<0?6:4);for(const x of[19,23,29,33])rect(g,B,x,33-u,2,4);
  const ex=o.ex||0,ey=o.ey||0;for(const x of[21,31]){if(o.eyes==='shut')rect(g,K,x+ex,t+3,2,1);else if(o.eyes==='happy'){rect(g,K,x-1,t+3,1,1);rect(g,K,x,t+2,2,1);rect(g,K,x+2,t+3,1,1)}else if(o.eyes==='wide')rect(g,K,x+ex,t+1,2,3);else rect(g,K,x+ex,t+2+ey,2,2)}};
const think=[];for(let f=0;f<24;f++){const g=blank(),bob=f%12<6?0:1;body(g,{ex:1,ey:-1,r:null});rect(g,D,31,28,8,3);rect(g,D,31,26,3,2);const w='f0eee6',y=6-bob;rect(g,w,39,y+1,15,7);rect(g,w,40,y,13,9);rect(g,w,37,y+11,3,3);rect(g,w,36,y+15,2,2);const n=Math.floor(f/4)%4;for(let i=0;i<n;i++)rect(g,B,42+i*4,y+4,2,2);think.push({ms:110,g})}
const call=[];for(let f=0;f<12;f++){const g=blank(),h=[0,2,3,2,0,0][f%6],s=f<6;body(g,{up:h,eyes:'wide',l:s?-4:4,r:s?4:-4});const y=7-(f%6<3?1:0);rect(g,'f2b84b',26,y,2,5);rect(g,'f2b84b',26,y+6,2,2);call.push({ms:90,g})}
const coffee=[];for(let f=0;f<44;f++){const g=blank(),sip=(f>=14&&f<22)||(f>=32&&f<40);body(g,{eyes:sip?'shut':f>=40?'happy':'open',ex:f<14?1:0,r:null});const cx=sip?31:36,cy=sip?24:26;rect(g,'faf9f5',cx,cy,6,6);rect(g,'d2d1c7',cx,cy+5,6,1);rect(g,'faf9f5',cx+6,cy+1,2,1);rect(g,'faf9f5',cx+7,cy+2,1,2);rect(g,'faf9f5',cx+6,cy+4,2,1);rect(g,'5e5d59',cx+1,cy,4,1);rect(g,B,sip?35:35,sip?29:28,4,3);if(!sip)for(let i=0;i<2;i++){const p=(f+i*4)%8;rect(g,'8b8b8b',cx+1+i*3+(p%4<2?0:1),cy-2-p,1,2)}coffee.push({ms:110,g})}
Object.assign(A,{think,call,coffee});const moreSeg=require('./more.js')(A,{blank,rect,body,B,D,K});const seg2=require('./more2.js')(A,{blank,rect,body,B,D,K}),seg3=require('./more3.js')(A,{blank,rect,body,B,D,K}),seg4=require('./own.js')(A,{blank,rect,body,B,D,K}),seg5=require('./sand.js')(A,{blank,rect,body,B,D,K}),extra3=['send','mail','whisper','listen'];const extra=['look','walk','read','music','ball','sneeze','flower','bubbles','snack','cmd','search','love'],extra2=['write','web','helper','hammer','dizzy','sit','fishing','guitar','phone','sweep','sparkler'];
const companions=require('./companions.js')(A,{blank,rect,body,B,D,K});
// Cosmetic moves only. Sitting, working, window physics and alerts are shared.
for(const [move,hat] of Object.entries({
  skate:'beanie', fishing:'straw', guitar:'cowboy', flower:'daisy', snowman:'santa',
  sparkler:'party', ball:'cap', dance:'bow', bubbles:'halo'
})) A[move].onlyHat=hat;
// ---------- hats: rows of palette letters, b = rows that overlap the head
const pal={W:'faf9f5',w:'d2d1c7',R:'c6413f',r:'9c2f2e',Y:'f2b84b',y:'c98a2e',P:'6a9bcc',C:'faf9f5',G:'7a9a5b',M:'9c4a2e',K:'30302e',Z:'4a4a63',J:'2f4a7c',p:'e79ab0',N:'104281',n:'5598e7'};
const festivals=require('./festivals.js');
Object.assign(pal,festivals.colors);
const bean=[];const sk=A.skate[0].g;for(let y=0;y<H;y++){const r=sk[y].map(c=>c==='104281'?'N':c==='5598e7'?'n':'.').slice(15,39).join('');bean.push(r)}while(/^\.*$/.test(bean[0]))bean.shift();let firstRow=sk.findIndex(r=>r.some(c=>c==='104281'));while(/^\.*$/.test(bean.at(-1)))bean.pop();
const top=sk.findIndex((r,i)=>r.some(c=>c===K))-2;const hats={beanie:{own:0,b:firstRow+bean.length-top,rows:bean},
 crown:{own:1,b:0,rows:['Y..Y...YY...Y..Y','YY.YY.YYYY.YY.YY','YYYYYYYYYYYYYYYY','YRYYYPYYYYPYYYRY','yyyyyyyyyyyyyyyy']},
 party:{own:1,b:0,rows:['....WW....','...WWWW...','....PP....','...PPCC...','...CCPP...','..PPPCCC..','..CCCPPP..','.PPPPCCCC.','.CCCCPPPP.']},
 santa:{own:1,b:1,rows:['............WWW.','......RRRRR.WWW.','....RRRRRRRRWWW.','...RRRRRRRRRR...','..RRRRRRRRRRRR..','..RRRRRRRRRRRR..','WWWWWWWWWWWWWWWW','wWWWWWWWWWWWWWWw']},
 chef:{own:1,b:1,rows:['...WWWW..WWWW...','..WWWWWWWWWWWW..','.WWWWWWWWWWWWWW.','.WWWWwWWWWwWWWW.','..WWWwWWWWwWWW..','...WWWWWWWWWW...','...wwwwwwwwww...','...WWWWWWWWWW...']}};
Object.assign(hats,{
 cowboy:{own:1,b:1,rows:['......MMMM..MMMM......','.....MMMMMMMMMMMM.....','.....MMMMMMMMMMMM.....','.....YYYYYYYYYYYY.....','MM..MMMMMMMMMMMMMM..MM','MMMMMMMMMMMMMMMMMMMMMM','..MMMMMMMMMMMMMMMMMM..']},
 tophat:{own:1,b:1,rows:['...ZZZZZZZZZZ...','...ZZZZZZZZZZ...','...ZZZZZZZZZZ...','...ZZZZZZZZZZ...','...ZZZZZZZZZZ...','...RRRRRRRRRR...','...ZZZZZZZZZZ...','ZZZZZZZZZZZZZZZZ']},
 straw:{own:1,b:1,rows:['.....yYyYyYyYyYyY.....','....YyYyYyYyYyYyYy....','....RRRRRRRRRRRRRR....','YyYyYyYyYyYyYyYyYyYyYy','.yYyYyYyYyYyYyYyYyYyY.']},
 cap:{own:1,b:1,rows:['...PPPPPPPPPP.......','..PPPPPWWPPPPP......','.PPPPPPWWPPPPPP.....','.PPPPPPPPPPPPPP.....','.PPPPPPPPPPPPPPNNNNN']},
 grad:{own:1,b:1,rows:['........JJ........','.....JJJJJJJJ.....','.JJJJJJJJJJJJJJJJ.','JJJJJJJJJJJJJJJJJJ','...JJJJJJJJJJJJ.Y.','...JJJJJJJJJJJJ.Y.','...JJJJJJJJJJJJ.YY']},
 bow:{own:1,b:1,rows:['pp........pp','pppp.RR.pppp','pppppRRppppp','pppp.RR.pppp','pp........pp']},
 cat:{own:1,b:1,rows:['..W..........W..','.WWW........WWW.','.WpWW......WWpW.','WWppW......WppWW','WWWWW......WWWWW']},
 halo:{own:1,b:-2,rows:['...YYYYYYYYYY...','.YYy........yYY.','.YYy........yYY.','...YYYYYYYYYY...']},
 daisy:{own:1,b:1,rows:['..pp.pp..','.pppYppp.','..pYYYp..','.pppYppp.','..pp.pp..','....G....']},
 ...festivals.hats});for(const[n,h]of Object.entries(hats)){const w=Math.max(...h.rows.map(r=>r.length));h.rows=h.rows.map(r=>r.padEnd(w,'.'))}
const HN='104281',Hn='5598e7';for(const x of A.skate){const g=x.g.map(r=>[...r]),ks=[];for(let y=12;y<30;y++)for(let i=0;i<W;i++)if(g[y][i]===K)ks.push([i,y]);const ey=Math.min(...ks.map(k=>k[1])),row=ks.filter(k=>k[1]===ey).map(k=>k[0]);let l,e,side=0;if(row.length>=4){e=Math.max(...row);l=e-15}else{const on=i=>[B,D,K].includes(g[ey][i]);l=row[0];while(on(l-1))l--;e=row[0];while(on(e+1))e++;side=row[0]-l<3?1:0}
 for(let y=0;y<H;y++)for(let i=0;i<W;i++)if(g[y][i]===HN||g[y][i]===Hn)g[y][i]=null;for(let y=ey-2;y<ey;y++)for(let i=l;i<=e;i++)g[y][i]=g[ey][i]===K?B:g[ey][i];for(let y=0;y<ey-2;y++)for(let i=l-3;i<=e+3;i++)if([B,D].includes(g[y]?.[i])&&y>ey-5&&i>=l&&i<=e)g[y][i]=null;g.head=[l+e+1,ey-2,side];x.g=g}
const wear=(g,h)=>{const q=g.map(r=>[...r]);for(let y=0;y<H;y++){let run=0;for(let x=0;x<=W;x++){const c=g[y][x];if(c===B||c===D||c===K)run++;else{if(run>=12){const cx=x-run/2;h.rows.forEach((row,j)=>[...row].forEach((ch,i)=>{if(ch==='.')return;const X=Math.round(cx-row.length/2)+i,Y=y+h.b-h.rows.length+j;if(Y>=0&&Y<H&&X>=0&&X<W)q[Y][X]=pal[ch]}));return q}run=0}}}return q};
const pick=(f,n)=>[...Array(n)].map((_,i)=>f[Math.floor(i*(f.length-1)/(n-1))].g);
P.sheet(__dirname+'/../pet/own.png',[pick(think,8),pick(call,8),pick(coffee,8),[...Object.values(hats).map(h=>wear(stand,h)),wear(A.laptop[20].g,hats.santa),wear(A.snooze[20].g,hats.beanie),wear(A.happy[9].g,hats.crown)]],3);
P.sheet(__dirname+'/../pet/more.png',extra.map(n=>pick(A[n],n==='walk'?4:9)),3);
P.sheet(__dirname+'/../pet/more2.png',extra2.map(n=>pick(A[n],9)),3);
P.sheet(__dirname+'/../pet/hats.png',[Object.values(hats).slice(0,7).map(h=>wear(stand,h)),Object.values(hats).slice(7).map(h=>wear(stand,h))],3);
P.sheet(__dirname+'/../pet/more3.png',extra3.map(n=>pick(A[n],9)),3);
// ---------- where the head is in every frame: the hat hangs there. [twice the middle column, top row, 1 = looking left]
const find=require('./head.js'),fix={snowman:{2:[54,21]}},bare={race:i=>i>5&&i<41,lurk:i=>i<9||i>61};for(const[n,f]of Object.entries(A)){let p=null;f.forEach((x,i)=>{if(bare[n]?.(i)){x.head=null;return}const h=x.g.head||fix[n]?.[i];if(h){x.head=h;p=[(h[0]>>1)-8,h[1]];return}const b=find(x.g.flat(),p);if(b)p=b;if(!b){x.head=null;return}
 // the head's highest edge, columns with a raised arm left out
 const bc=c=>c===B||c===D||c===K,tops=[];for(let i=4;i<12;i++){const X=b[0]+i;if(X<0||X>=W||bc(x.g[b[1]-4]?.[X])||bc(x.g[b[1]-3]?.[X]))continue;let y=b[1]-2;while(y<H&&!bc(x.g[y]?.[X]))y++;tops.push(y)}const top=n==='lurk'||n==='snowman'?b[1]:[b[1]-2,b[1]-1,b[1],b[1]+1].find(y=>tops.filter(t=>t<=y).length>=3)??b[1];x.head=[2*b[0]+16,top]})}
// ---------- write art.txt
const cols=['-'],id=c=>{if(!c)return '.';let i=cols.indexOf(c);if(i<0){cols.push(c);i=cols.length-1}return String.fromCharCode(64+i)};
const segs={laptop:[17,31],snooze:[10,54],dance:[1,19],wave:[7,14],think:[0,23],call:[0,11],...moreSeg,...seg2,...seg3,race:[12,34],skate:[0,70],...seg4,...seg5,...companions.loops},own=[...companions.names,'sand','think','call','coffee',...extra,...extra2,...extra3];const out=[];
for(const[n,f]of Object.entries(A)){
  const s=segs[n]||[-1,-1];
  if(f.onlyHat!=null&&!Object.prototype.hasOwnProperty.call(hats,f.onlyHat))throw new Error('Unknown hat for '+n);
  out.push(`A ${n} ${own.includes(n)?1:0} ${s[0]} ${s[1]}`+(f.onlyHat?' hat='+f.onlyHat:''));
  if(f.scene)out.push('S '+f.scene.join(' '));
  if(f.vanish)out.push('V '+f.vanish);
  const seen={};f.forEach((x,i)=>{const s=x.g.flat().map(id).join('');const hd=x.head?' '+x.head.join(','):'';if(s in seen)return out.push(`F ${x.ms} =${seen[s]}${hd}`);seen[s]=i;out.push(`F ${x.ms} ${s.replace(/(.)\1*/g,(m,c)=>(m.length>1?m.length:'')+c)}${hd}`)})}
for(const[n,h]of Object.entries(hats)){out.push(`H ${n} ${h.own} ${h.b} ${h.rows.map(r=>[...r].map(c=>c==='.'?'.':id(pal[c])).join('')).join('/')}`)}
out.unshift('P '+cols.slice(1).join(' '));if(cols.length>62)throw 'too many colours '+cols.length;fs.writeFileSync(__dirname+'/../pet/art.txt',out.join('\n')+'\n');console.log('colours',cols.length-1,'KB',Math.round(fs.statSync(__dirname+'/../pet/art.txt').size/1024),'beanie overlap',hats.beanie.b);
