'use strict';
const $ = sel => document.querySelector(sel);
const stage = $('#scene'), speech = $('#speech'), pet = $('#pet'), hint = $('#hint');
const atlas = new Image();
atlas.src = 'media/sprites.png';
const nodes = [...document.querySelectorAll('[data-en]')];
nodes.forEach(el => el.dataset.zh = el.textContent);
const choices = [...document.querySelectorAll('[data-scene]')];
const badges = [...document.querySelectorAll('[data-anim]')];
const movie = $('#movie');
let english = new URLSearchParams(location.search).get('lang') === 'en';
let key = 0, start = 0, time = 0, last = 0, previous = -1, portrait = false, treat = -1;
let paused = matchMedia('(prefers-reduced-motion: reduce)').matches;
const text = (zh, en) => english ? en : zh;
const strings = () => [
 ['<b>'+text('上下文用量','Context used')+'　68%</b><i></i><span>'+text('缓存约剩 23 分钟','Cache · about 23 min left')+'</span>', '❯  npm run build',text('点点螃蟹，或者选「闹蟹灾」试试。这里用的是示例数据。','Tap the crab or try “All eight”. This demo uses sample data.')],
 [text('没摸鱼，真的！','Just a tiny break!'), '❯  npm test  ···',text('Claude 还在跑测试，它已经摸出手机了。','Claude is still testing. Someone is already scrolling.')],
 [text('悄悄告诉你，测试过啦。','Psst… the tests passed.'),'❯  SendMessage',text('两只螃蟹挨得近，就走过去说悄悄话。','A message between sessions becomes a little whisper.')],
 [text('沙子里暖和～','Cozy down here…'),'◷  idle  ·  55 min',text('约 55 分钟没动静，它就开始挖沙。这里把时间调快了。','After about 55 idle minutes, it burrows. Time sped up here.')],
 [text('窗口关了，双击接着聊。','Double-click to resume.'),'❯  claude --resume …',text('在桌宠上双击可尝试恢复。网页演示不会打开你的终端。','Double-click the desktop pet to try resuming. This demo never opens your terminal.')],
 [text('怎么一下来了八只？','Eight of us?!'),'❯  8 sessions',text('最多同时显示 8 只。仔细看看，有几只在认真干活？','Up to eight at once. How many are actually working?')]
];
function select(n) {
 key = n; start = time; treat = -1;
 $('#pet').hidden=n===5;
 choices.forEach((btn,i) => btn.setAttribute('aria-pressed',i===n?'true':'false'));
 const line = strings()[n];
 speech.innerHTML = line[0]; $('#terminal').textContent = line[1]; hint.textContent = line[2];
 if (atlas.naturalWidth) render();
}
function labels() {
 document.documentElement.lang = english ? 'en' : 'zh-CN';
 document.title = text('Claude 桌面宠物 · FlyingClawdPet','FlyingClawdPet · A Claude Pet for Windows');
 nodes.forEach(el => el.textContent=english ? el.dataset.en : el.dataset.zh);
 $('#lang').textContent=text('English','中文'); $('#lang').lang=text('en','zh');
 $('#switch').textContent=portrait?text('切回横版 · 1:30 ↗','Landscape · 1:30 ↗'):text('换竖版看 · 1:24 ↗','Vertical · 1:24 ↗');
 $('#pause').textContent=paused?'▶':'Ⅱ';
 $('#pause').setAttribute('aria-label',paused?text('播放动画','Play animation'):text('暂停动画','Pause animation'));
 pet.setAttribute('aria-label',text('点一点小螃蟹','Pet the crab'));
 stage.setAttribute('aria-label',text('桌宠互动演示','Animated pet demo'));
 select(key);
}
function sprite(canvas,k,t,x,y,zoom,flip=false) {
 const ctx=canvas.getContext('2d');
 const frames=poses[k];const ms=t%frames[frames.length-1][1];
 const id=(frames.find(f=>f[1]>ms)||frames[0])[0];
 ctx.save();ctx.imageSmoothingEnabled=false;ctx.translate(Math.round(x),Math.round(y));if(flip)ctx.scale(-1,1);
 ctx.drawImage(atlas,(id%32)*56,Math.floor(id/32)*37,56,37,-27*zoom,-37*zoom,56*zoom,37*zoom);
 ctx.restore();
}
function render(){
 const t=time-start; const ctx=stage.getContext('2d');ctx.clearRect(0,0,660,390);
 if(key!==5) {
  if(key!==2) sprite(stage,'read_grad',time,116,300,2);
  sprite(stage,'flower_straw',time+2510,513,300,2);

 }
 if(treat>=0 && (time-treat<2700 || paused))sprite(stage,'love_bow',paused?1200:time-treat,330,300,2);
 else {
  if(treat>=0){treat=-1;speech.innerHTML=strings()[key][0];}
  switch(key){
   case 0:sprite(stage,'laptop_beanie',1400+(t%1100),330,300,2);break;
   case 1:sprite(stage,t%8500<4800?'coffee_beanie':'phone_cap',t%8500<4800?t%8500:t%8500-4800,330,300,2);break;
   case 2:{
    const phase=(t+1800)%6800, left=phase<2000?115+phase/11:phase>5500?297-(phase-5500)/7:297;
    sprite(stage,phase<2000||phase>5500?'walk_beanie':'whisper_beanie',t,left,300,2,phase>5500);
    sprite(stage,'listen_cap',t,366,300,2,true);break;
   }
   case 3:sprite(stage,'sand_straw',paused?3100:t+300,330,300,2);break;
   case 4:sprite(stage,t%4300<2300?'wave_cap':'happy_straw',t%4300<2300?t:t%4300-2300,330,300,2);break;
   case 5:{ if(!paused) break;
    ctx.fillStyle='#28292d';
    ctx.fillRect(65,159,514,67);ctx.fillStyle='#fff9e9';ctx.fillRect(68,162,508,61);
    for(let i=0;i<3;i++){ctx.fillStyle=['#d97757','#f1bf49','#7db292'][i];ctx.fillRect(85+i*20,176,12,12)}
    ctx.fillStyle='#28292d';ctx.font='bold 16px monospace';ctx.fillText('Claude Desktop',405,187);
    const group=['laptop_beanie','read_grad','coffee','call_cap','snowman_beanie','phone_cap','flower_straw','guitar_cowboy'];
    group.forEach((k,i)=>{
     const y=i<4?159:300, x=122+i%4*131, age=t-i*330;
     const fall=paused?1:Math.min(1,Math.max(0,(age+400)/960));
     if(fall>0)sprite(stage,k,Math.max(0,age)+i*680,x+Math.sin(fall*6.28)*18,y-(1-fall)*(y+8),2);
    });break;
   }
  }
 }
 badges.forEach(c=>{c.getContext('2d').clearRect(0,0,c.width,c.height);sprite(c,c.dataset.anim,time+350,116,148,4);});
}
function tick(now){
 if(!paused && !document.hidden && atlas.naturalWidth && now-previous>=50){
  time+=Math.min(80,now-last);last=now;previous=now;render();
 }
 requestAnimationFrame(tick);
}
atlas.onload=render;
choices.forEach((btn,i)=>btn.onclick=()=>select(i));
$('#pause').onclick=()=>{paused=!paused;labels()};
pet.onclick=()=>{treat=time;speech.textContent=text('嘿嘿，再摸摸～','More pets, please!');render()};
$('#lang').onclick=()=>{
 english=!english;
 const url=new URL(location.href);url.searchParams.set('lang',text('zh','en'));history.replaceState(null,'',url);
 labels();
};
const clips=[...document.querySelectorAll('.chapters button')];
const cue=btn=>Number(btn.dataset.time.split(' ')[portrait?1:0]);
function setFilm(vertical){
 portrait=vertical;
 movie.closest('.screen').classList.toggle('vertical',portrait);
 const base=portrait?'media/helpers-vertical':'media/helpers-wide';
 movie.poster=base+'.jpg';
 if(movie.getAttribute('src')!==base+'.mp4')movie.src=base+'.mp4';
 const group=$('.chapters');
 for(const btn of clips.sort((a,b)=>cue(a)-cue(b))){
    const secs=Math.floor(cue(btn));
    btn.dataset.clock=Math.floor(secs/60)+':'+String(secs%60).padStart(2,'0');
    group.append(btn);
 }
}
function playFrom(seconds){
 movie.currentTime=seconds;
 movie.play().catch(()=>{});
 movie.scrollIntoView({block:'center'});
}
for(const btn of clips)btn.onclick=()=>playFrom(cue(btn));
$('#switch').onclick=()=>{
 movie.pause();
 setFilm(!portrait);
 const url=new URL(location.href);
 if(portrait)url.searchParams.set('film','vertical');else url.searchParams.delete('film');
 url.hash='film';history.replaceState(null,'',url);
 labels();playFrom(0);
};
setFilm(new URLSearchParams(location.search).get('film')==='vertical');
labels();requestAnimationFrame(tick);
