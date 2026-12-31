'use strict';
// tests/activity.cmd --scene-preview exports the same layered frames used on the desktop.
// Per clip: first approach, frame count, arrival, end of the shortened idle wait.
(() => {
  const timings = {
    piano:[108,260,145,237], channels:[127,291,164,268],
    fishbowl:[113,268,150,245], dj:[105,253,142,230], agents:[76,240,46,160]
  };
  player('agent','agents',64);
  player('share','piano',42);
  function player(prefix,first,height) {
    const el = name=>document.getElementById(prefix+name);
    const canvas = el('Canvas');
    const ctx = canvas.getContext('2d');
    ctx.imageSmoothingEnabled = false;
    const options = [...document.querySelectorAll('#'+prefix+'Options button')];
    const play = el('Play');
    const bar = el('Time');
    const label = el('Phase');
    const replay = el('Replay');
    const tr = (zh,en) => document.documentElement.lang === 'en' ? en : zh;
    let item = first, image, ms=0, last=0, shown=-1, visible=false, raf=0;
    let running = !matchMedia('(prefers-reduced-motion: reduce)').matches;
    function draw(force=false) {
      const [walk,count,arrival,cleanup] = timings[item];
      const frame = Math.min(count-1,Math.floor(ms/40));
      play.textContent=running?tr('暂停','Pause'):tr('播放','Play');
      if(!image || !image.naturalWidth || (!force && frame===shown))return;
      shown=frame; bar.value=String(frame);
      ctx.clearRect(0,0,canvas.width,canvas.height);
      ctx.drawImage(image,(frame%12)*196,Math.floor(frame/12)*height,196,height,0,0,canvas.width,canvas.height);
      const text = item==='agents' ? (
        frame<34?tr('叫个帮手！','A little help?'):
        frame<76?tr('我也来！','Me too!'):
        frame<108?tr('拎我去哪儿？','Where to?'):
        frame<142?tr('收工，等你 5 分钟','Off duty for five minutes'):
        frame<160?tr('右边那只又有活了','Back to work on the right!'):
        frame<184?tr('5 分钟后，左边这只回家了','Five minutes later … home!'):
        tr('我还在忙呢。','Still working here.')
      ) : frame<walk-18?tr('先让我试试！','My turn first!'):
        frame<walk?tr('留在这儿吧。','I’ll leave it here.'):
        frame<arrival?tr('等我一下！','Here I come!'):
        frame<cleanup-24?tr('轮到我了！','My turn!'):
        frame<cleanup?tr('快进约 80 秒…','Skipping about 80 seconds…'):
        tr('收起来啦。','All tidied up.');
      if(label.textContent!==text)label.textContent=text;
    }
    function next(now) {
      raf=0;
      if(!visible || !running || !image || !image.naturalWidth)return;
      if(last)ms+=Math.min(100,now-last);
      last=now;
      if(ms>=timings[item][1]*40)running=false;
      draw();
      if(running)raf=requestAnimationFrame(next);
    }
    function update() {
      if(raf)cancelAnimationFrame(raf);
      last=0;raf=0;draw(true);
      if(running && visible)raf=requestAnimationFrame(next);
    }
    function load(key,animate) {
      item=key; running=animate;shown=-1;
      bar.max=String(timings[item][1]-1);
      ms=animate?0:(timings[item][2]+12)*40;
      options.forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.prop===key)));
      const img=new Image();image=img;
      img.onload=()=>{if(img===image)update()};
      img.src=key==='agents'?'media/agents.png':'media/share-'+key+'.png';
      update();
    }
    for(const b of options)b.onclick=()=>load(b.dataset.prop,true);
    replay.onclick=()=>{running=true;ms=0;update()};
    play.onclick=()=>{if(shown>=Number(bar.max))ms=0;running=!running;update()};
    bar.oninput=()=>{running=false;ms=Number(bar.value)*40;update()};
    new MutationObserver(update).observe(document.documentElement,{attributes:true,attributeFilter:['lang']});
    new IntersectionObserver(entries=>{
      visible=entries[0].isIntersecting;
      if(visible && !image)load(item,running);else update();
    }).observe(canvas);
  }
})();
