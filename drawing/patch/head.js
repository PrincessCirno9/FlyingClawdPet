// where is the head in a frame: a 16 wide box; arms beside or above it do not count. px = flat array of colours, prev = box of the frame before
const W=56,H=37,B='d97757',D='bf694d',K='000000',body=c=>c===B||c===D||c===K;
module.exports=(px,prev)=>{const at=(x,y)=>y<0||y>=H||x>=W?null:x<0?'off':px[y*W+x];const eyes=[];for(let y=0;y<H;y++)for(let x=0;x<W;x++)if(px[y*W+x]===K)eyes.push([x,y]);
 const n=px.filter(c=>c===B).length;if(n<40)return null;let best=null;const clipped=[...Array(H)].some((_,y)=>body(px[y*W]));
 for(let t=3;t<34;t++)for(let l=clipped?-14:0;l<W-12;l++){let s=0,fill=0,off=0;for(let y=t;y<t+6;y++)for(let x=l;x<l+16;x++){const c=at(x,y);if(c==='off'){off++;continue}if(body(c))fill++;else s-=1.2}
  if(fill<(clipped?14:46))continue;s+=fill+off*.55;for(let x=l+3;x<l+13;x++)if(body(at(x,t-1)))s-=3.2;for(let y=t;y<t+4;y++){if(clipped&&body(at(l+16,y)))s-=4}
  const inb=eyes.filter(([x,y])=>x>=l&&x<l+16&&y>=t&&y<t+9);if(eyes.length){if(!clipped&&inb.length){const xs=inb.map(e=>e[0]);const c=(Math.min(...xs)+Math.max(...xs)+1)/2;s-=Math.abs(c-(l+8))*1.1}s-=(eyes.length-inb.length)*.6}
  if(prev)s-=Math.min(6,Math.abs(prev[0]-l)*.35+Math.abs(prev[1]-t)*.1);if(!best||s>best[2])best=[l,t,s]}
 return best&&[best[0],best[1]]};
