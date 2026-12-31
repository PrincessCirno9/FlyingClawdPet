'use strict';
// Each tile comes from Canvas.DrawFrame + Canvas.Wear, including its per-frame timing.
(() => {
 const $ = id => document.getElementById(id);
 const picture = new Image();
 const title = $('actionTitle'), hint = $('actionWhen'), grid = $('actionGrid');
 const slider = $('actionTime'), button = $('playAction'), step = $('nextFrame');
 const speed = $('speedAction'), bubble = $('actionBubble'), main = $('actionCanvas');
 const list = companionFrames.map((a,i) => {
   let total=0;
   const ends=a.ms.map(ms=>total+=ms);
   return {...a,title:companionTitles[i],total,ends};
 });
 const hats = [
   ['蓝色毛线帽','滑冰','Blue beanie','Ice skating'],['草帽','钓鱼、野餐篮','Straw hat','Fishing, picnic'],
   ['牛仔帽','弹吉他','Cowboy hat','Guitar'],['小花','种花、逗小蜜蜂','Daisy','Planting, bees'],
   ['圣诞帽','堆雪人、摇雪景球','Santa hat','Snowman, snow globe'],
   ['派对帽','仙女棒、拉礼花筒','Party hat','Sparkler, party popper'],
   ['棒球帽','拍球、打碟','Baseball cap','Basketball, DJ'],['蝴蝶结','跳舞','Bow','Dancing'],
   ['光环','吹泡泡','Halo','Blow bubbles'],['厨师帽','翻松饼','Chef hat','Pancakes'],
   ['猫耳','呼噜','Cat ears','Purring'],['礼帽','飞牌','Top hat','Card trick'],
   ['学士帽','读书打盹','Graduation cap','Doze over a book'],['皇冠','国王挥手','Crown','Royal wave']
 ];
 let current=9, elapsed=0, prev=0, shown=-1, slow=1, inView=false;
 let running=!matchMedia('(prefers-reduced-motion: reduce)').matches;
 const en=()=>document.documentElement.lang==='en';
 const tr=(zh,english)=>en()?english:zh;
 function paint(c,id) {
    const ctx=c.getContext('2d');
    ctx.clearRect(0,0,c.width,c.height);ctx.imageSmoothingEnabled=false;
    ctx.drawImage(picture,id%24*56,Math.floor(id/24)*37,56,37,0,0,c.width,c.height);
 }
 const items=list.map((a,i)=>{
   const btn=document.createElement('button'),c=document.createElement('canvas'),word=document.createElement('span');
   btn.type='button'; c.width=112; c.height=74; c.setAttribute('aria-hidden','true');
   btn.append(c,word); btn.onclick=()=>choose(i,true);
   return {btn,c,word};
 });
 const tabs=[...document.querySelectorAll('[data-batch]')];
 const selected=[9,33];
 function showBatch(index,writeUrl){
   grid.replaceChildren(...items.slice(index*20,index*20+20).map(item=>item.btn));
   tabs.forEach((tab,k)=>tab.setAttribute('aria-pressed',String(index===k)));
   choose(selected[index],false);
   if(writeUrl){
     const url=new URL(location.href);
     if(index===1)url.searchParams.set('batch','2');else url.searchParams.delete('batch');
     url.hash='actions';
     history.replaceState(null,'',url);
   }
 }
 tabs.forEach((tab,index)=>tab.onclick=()=>showBatch(index,true));
 function labelControls() {
   button.textContent = running?tr('暂停','Pause'):tr('播放','Play');
   slider.setAttribute('aria-valuetext',tr('第 ','Frame ')+(Number(slider.value)+1)+' / '+list[current].ms.length);
 }
 function draw(force) {
   const a=list[current], k=a.ends.findIndex(v=>v>elapsed);
   const frame=k<0?a.ms.length-1:k;
   if(!force && frame===shown)return;
   shown=frame;slider.value=String(frame);labelControls();
   if(picture.naturalWidth)paint(main,a.start+frame);
   let message='';
   if(a.key==='blanket'){
      message=frame<=a.loop[1]?tr('压缩中，眯一会儿…','Compacting. Nap time…'):
      tr('18 万 → 4.2 万 · 减少 76.7%','180k → 42k · 76.7% less');
   }
   if(message!==bubble.textContent)bubble.textContent=message;
   bubble.hidden=!message;
 }
 function localize(){
   const a=list[current];
   title.textContent=a.title[en()?2:1];hint.textContent=a.title[en()?4:3];
   items.forEach(({word},i)=>word.textContent=list[i].title[en()?2:1]);
   $('hatList').replaceChildren(...hats.map(row=>{
      const li=document.createElement('li'),strong=document.createElement('strong');
      strong.textContent=row[en()?2:0];li.append(strong,' · '+row[en()?3:1]);return li;
   }));
   draw(true);
 }
 function choose(i,play){
   current=i; selected[Math.floor(i/20)]=i; const a=list[i];prev=0;
   if(play)running=true;
   elapsed=running?0:a.total*.55;
   slider.max=String(a.ms.length-1);
   items.forEach(({btn},n)=>btn.setAttribute('aria-pressed',String(n===i)));
   localize();
 }
 function seek(k){
   running=false;prev=0;elapsed=k?list[current].ends[k-1]:0;draw(true);
 }
 button.onclick=()=>{running=!running;prev=0;labelControls()};
 step.onclick=()=>seek((Number(slider.value)+1)%list[current].ms.length);
 slider.oninput=()=>seek(Number(slider.value));
 speed.onclick=()=>{slow=slow===1 ? .5 : slow===.5 ? .25 : 1; speed.textContent=slow+'×'};
 new MutationObserver(localize).observe(document.documentElement,{attributes:true,attributeFilter:['lang']});
 const render=now=>{
   if(!inView)return;
   if(running&&!document.hidden&&picture.naturalWidth){
      const a=list[current];
      elapsed=(elapsed+(prev?Math.min(now-prev,100)*slow:0))%(a.total+(a.key==='blanket'?1500:550));
      draw(false);
   }
   prev=now; requestAnimationFrame(render);
 };
 new IntersectionObserver(entries=>{
    const visible=entries[0].isIntersecting;
    if(visible&&!inView){prev=0;inView=true;requestAnimationFrame(render)}
    else if(!visible)inView=false;
 }).observe($('actions'));
 picture.onload=()=>{
    items.forEach(({c},i)=>{
      const a=list[i], k=a.ends.findIndex(v=>v>a.total*(i===17 ? .46 : .53));
      paint(c,a.start+Math.max(0,k));
    });
    draw(true);
 };
 showBatch(new URLSearchParams(location.search).get('batch')==='2'?1:0,false);
 picture.src='media/companions.png?v=107';
})();
