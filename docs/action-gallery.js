'use strict';
// Each tile comes from Canvas.DrawFrame + Canvas.Wear, including its per-frame timing.
(() => {
 const $ = id => document.getElementById(id);
 const picture = new Image(), exchange = new Image();
 const title = $('actionTitle'), hint = $('actionWhen'), grid = $('actionGrid');
 const slider = $('actionTime'), button = $('playAction'), step = $('nextFrame'), finish = $('finishCompact');
 const speed = $('speedAction'), bubble = $('actionBubble'), main = $('actionCanvas');
 const list = companionFrames.map((a,i) => {
   // The envelope needs both actors and its own moving overlay.
   if(a.key==='redPacket')a={...a,ms:Array(130).fill(40)};
   let total=0;
   const ends=a.ms.map(ms=>total+=ms);
   return {...a,title:companionTitles[i],total,ends};
 });
 const hats = [
   ['蓝色毛线帽','滑冰','Blue beanie','Ice skating'],['草帽','钓鱼、野餐篮','Straw hat','Fishing, picnic'],
   ['牛仔帽','弹吉他、风滚草','Cowboy hat','Guitar, tumbleweed'],['小花','种花、逗小蜜蜂','Daisy','Planting, bees'],
   ['圣诞帽','堆雪人、摇雪景球','Santa hat','Snowman, snow globe'],
   ['派对帽','仙女棒、拉礼花筒','Party hat','Sparkler, party popper'],
   ['棒球帽','拍球、打碟','Baseball cap','Basketball, DJ'],['蝴蝶结','跳舞、爱心气球','Bow','Dancing, balloon'],
   ['光环','吹泡泡、放孔明灯','Halo','Bubbles, sky lantern'],['厨师帽','翻松饼、揭蒸笼','Chef hat','Pancakes, steamer'],
   ['猫耳','呼噜','Cat ears','Purring'],['礼帽','飞牌','Top hat','Card trick'],
   ['学士帽','读书打盹','Graduation cap','Doze over a book'],['皇冠','国王挥手','Crown','Royal wave'],
   ['财神爷','捧金元宝、新年好竖幅、发红包','God of Wealth','Gold ingot, scroll, red envelope'],['圣诞驯鹿','拆圣诞礼物','Christmas reindeer','Open a present'],
   ['跨年礼花帽','放跨年烟花','New Year fireworks hat','Fireworks']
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
   btn.append(c,word); btn.onclick=()=>selectMove(i);
   return {btn,c,word};
 });
 const tabs=[...document.querySelectorAll('[data-batch]')];
 const selected=[9,33,48,60];
 function showBatch(index,writeUrl){
   grid.classList.toggle('festive',index===3);
   grid.replaceChildren(...items.slice(index*20,index*20+20).map(item=>item.btn));
   tabs.forEach((tab,k)=>tab.setAttribute('aria-pressed',String(index===k)));
   choose(selected[index],false);
   if(writeUrl){
     const url=new URL(location.href);
     url.searchParams.delete('move');
     if(index)url.searchParams.set('batch',String(index+1));else url.searchParams.delete('batch');
     url.hash='actions';
     history.replaceState(null,'',url);
   }
 }
 tabs.forEach((tab,index)=>tab.onclick=()=>showBatch(index,true));
 function labelControls() {
   const a=list[current], asleep=a.key==='blanket'&&shown<=a.loop[1];
   button.textContent = running?tr('暂停','Pause'):tr('播放','Play');
   finish.hidden=a.key!=='blanket';
   if(!finish.hidden)finish.textContent=asleep?tr('模拟压缩完成','Finish compacting'):tr('重新演示','Replay');
   slider.setAttribute('aria-valuetext',tr('第 ','Frame ')+(Number(slider.value)+1)+' / '+list[current].ms.length);
 }
 function draw(force) {
   const a=list[current], k=a.ends.findIndex(v=>v>elapsed);
   const frame=k<0?a.ms.length-1:k;
   if(!force && frame===shown)return;
   shown=frame;slider.value=String(frame);labelControls();
   if(a.key==='redPacket'){
      const ctx=main.getContext('2d');
      ctx.imageSmoothingEnabled=false;
      ctx.clearRect(0,0,main.width,main.height);
      if(exchange.naturalWidth)ctx.drawImage(exchange,frame%10*160,Math.floor(frame/10)*64,160,64,0,117,448,180);
   } else if(picture.naturalWidth)paint(main,a.start+frame);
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
   $('festivalLink').href=(en()?'?lang=en&':'?')+'batch=4#actions';
   draw(true);
 }
 function selectMove(i) {
   const collection=Math.floor(i/20);
   if(!items[i].btn.isConnected)showBatch(collection,false);
   choose(i,true);
   const url=new URL(location.href);
   if(collection===3)url.searchParams.set('move',list[i].key);
   else url.searchParams.delete('move');
   if(collection)url.searchParams.set('batch',String(collection+1));
   else url.searchParams.delete('batch');
   url.hash='actions';history.replaceState(null,'',url);
 }
 for(const shortcut of document.querySelectorAll('[data-motion]')){
    shortcut.onclick=()=>{
       selectMove(list.findIndex(a=>a.key===shortcut.dataset.motion));
       main.scrollIntoView({block:'center'});
    };
 }
 function choose(i,play){
   if(list[i].key==='redPacket' && !exchange.src)exchange.src='media/red-packet.png';
   main.parentElement.classList.toggle('night',i>=60);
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
 button.onclick=()=>{
   if(!running&&elapsed>=list[current].total){choose(current,true);return}
   running=!running;prev=0;labelControls();
 };
 finish.onclick=()=>{
   const a=list[current], [first,last]=a.loop;
   if(shown>last){choose(current,true);return}
   // As in the desktop player, a short wait can reverse a partial tuck.
   const exit=shown<first?a.ms.length-1-shown:last+1;
   elapsed=a.ends[exit-1]; prev=0; running=true; draw(true);
 };
 step.onclick=()=>seek((Number(slider.value)+1)%list[current].ms.length);
 slider.oninput=()=>seek(Number(slider.value));
 speed.onclick=()=>{slow=slow===1 ? .5 : slow===.5 ? .25 : 1; speed.textContent=slow+'×'};
 new MutationObserver(localize).observe(document.documentElement,{attributes:true,attributeFilter:['lang']});
 const render=now=>{
   if(!inView)return;
   if(running&&!document.hidden&&picture.naturalWidth && (list[current].key!=='redPacket'||exchange.naturalWidth)){
      const a=list[current];
      const next=elapsed+(prev?Math.min(now-prev,100)*slow:0);
      if(a.key==='blanket'){
         const start=a.ends[a.loop[0]-1], end=a.ends[a.loop[1]];
         if(elapsed<end && next>=end)elapsed=start+(next-end)%(end-start);
         else if(next>=a.total){elapsed=a.total;running=false;labelControls()}
         else elapsed=next;
      }else elapsed=next%(a.total+550);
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
      const a=list[i], sample=({popper:.46,skipRope:.77,burger:.83,tumbleweed:.22,ingot:.65,gift:.43,fireworks:.31,springScroll:.42,redPacket:.23})[a.key] || .53;
      const k=a.key==='redPacket'?Math.floor(companionFrames[i].ms.length*.49):a.ends.findIndex(v=>v>a.total*sample);
      paint(c,a.start+Math.max(0,k));
    });
    draw(true);
 };
 exchange.onload=()=>draw(true);
 const params=new URLSearchParams(location.search);
 const batch=params.get('batch');
 const requested=list.findIndex(a=>a.key===params.get('move'));
 if(batch==='4'&&requested>=60)selected[3]=requested;
 showBatch(Math.max(0,tabs.findIndex(tab=>tab.dataset.batch===batch)),false);
 picture.src='media/companions.png?v=110';
})();
