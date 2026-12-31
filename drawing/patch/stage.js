// The shared objects all stand just beyond a resting hand. Bounds are half-open.
// The head, feet and outfit remain on the normal 56 x 37 grid throughout.
const shared = { piano:26, dj:24, fishbowl:22, channels:13 };
const unfolding = new Set([
  'logs','buildWait','scrollDocs','checklist','mergePaths','indent','notFound','reportChart',
  'cloudPush','copyPages','ping','fileAway','recharge','steamer','jelly','duck','snowglobe',
  'burger','picnic','umbrella','noodles','popcorn','cocoa','boba','violin','stargaze',
  'hourglass','pancake','dozeBook','thumb','pizza','royal'
]);
// Floating notes, stars, drops and steam are separate from the objects that
// produce them. Reveal them in the air only once the item is almost in place.
const effectsAbove={cocoa:25,violin:15,stargaze:13,umbrella:11,ping:22,recharge:22,
  cloudPush:22,popcorn:24,notFound:16,dozeBook:17,royal:10};
function prepare(name, frames, {blank,rect,body,B,D,K}) {
  const tabletop = shared[name];
  if (!tabletop && !unfolding.has(name)) return;
  const isProp=c=>c && c!==B && c!==D && c!==K;
  const stand=frames[0], first=frames[2];
  const contents=frames.slice(2,-2);
  const makePose=(bend,handY,look=1)=>{
    const q=blank();
    body(q,{up:-bend,ex:look,ey:1,r:null});
    rect(q,B,35,handY,4,4);
    return q;
  };
  // Move a solid object up from the shelf or the hand. Reveal it at a fixed
  // baseline, with a short reach first. No tweening through the eyes or hat.
  function setDown(source) {
    const cells=[], sky=[];
    const split=effectsAbove[name]||0;
    for(let y=0;y<37;y++)for(let x=0;x<56;x++){
      const c=source[y][x];
      if(isProp(c))(y<split?sky:cells).push([x,y,c]);
    }
    if(!cells.length)return [];
    const floor=Math.max(...cells.map(p=>p[1]));
    const top=Math.min(...cells.map(p=>p[1]));
    const span=floor-top+1;
    const steps=Math.max(6,Math.min(16,Math.ceil(span*.72)));
    const grip=Math.min(29,Math.max(22,Math.round((top+floor)/2)-1));
    const out=[{g:makePose(0,26),ms:48},{g:makePose(1,27),ms:48}];
    for(let j=1;j<=steps;j++){
      const t=j/steps, lift=t*t*(3-2*t);
      const dy=Math.round((span-1)*(1-lift));
      const handY=Math.round(27+(grip-27)*lift+3*Math.sin(Math.PI*t));
      const q=makePose(j<steps?1:0,handY);
      for(const [x,y,c] of cells){
        const y1=y+dy, x1=name==='royal' && dy>0?x+1:x;
        if(y1<=floor && !q[y1][x1])q[y1][x1]=c;
      }
      for(const [x,y,c] of sky)
        if(y>=split*(steps-j)/3 && !q[y][x])q[y][x]=c;
      const prev=out[out.length-1];
      if(prev.g.every((row,y)=>row.every((p,x)=>p===q[y][x])))prev.ms+=30;
      else out.push({g:q,ms:30});
    }
    return out;
  }
  const enter=setDown(frames.rest||first.g);
  if(!enter.length)throw Error('Missing prop pose '+name);
  const ready=frames.rest && {ms:70,g:makePose(0,25)};
  if(ready){
    for(let y=tabletop;y<37;y++)for(let x=39;x<55;x++){
      const c=frames.rest[y][x];
      if(isProp(c))ready.g[y][x]=c;
    }
    const begin=1+enter.length;
    frames.scene=[begin,begin+contents.length+1,39,tabletop,55];
    contents.unshift(ready);contents.push(ready);
  }
  // Mark the exact instant at which the prop is still available for the
  // native puff effect. Never search the empty final standing frame for it.
  frames.vanish=1+enter.length+contents.length;
  const release=Array.from({length:10},(_,i)=>({
    ms:34, g:makePose(i<3?1:0,i<3?27:25,i<6?1:0)
  }));
  frames.splice(0,frames.length,stand,...enter,...contents,...release,stand);
  delete frames.rest;
}
module.exports={shared,prepare};
