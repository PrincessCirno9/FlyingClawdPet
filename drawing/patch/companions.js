// Action ideas credited to Clawd 400 by 风花叶 (CC BY 4.0). See README.md.
// Original pixel choreography for the owner's desktop sprite. The standing silhouette
// is 24×16 including two 4×4 hands. The same foot line and hat anchors as art.js.
module.exports = (A, { blank, rect, body:rawBody, B, D, K }) => {
  const colors = { B, D, K, X:'30302e', N:'5e5d59', G:'8b8b8b', W:'faf9f5',
    C:'ebdbbc', S:'d2d1c7', Y:'f2b84b', T:'c98a2e', R:'c6413f', P:'e79ab0',
    J:'2f4a7c', U:'6a9bcc', I:'c2d9f0', V:'9ec5f4', L:'7a9a5b', M:'9c4a2e', Z:'5a3a22' };
  const festivals=require('./festivals.js');
  Object.assign(colors,festivals.colors);
  const names=[], loops={};
  const stage=require('./stage.js');
  const wave=(i,n)=>Math.sin(i*2*Math.PI/n), round=Math.round;
  function add(name, count, ms, draw, hat, loop){
    const frames = A[name]=[];
    names.push(name);
    if (hat) frames.onlyHat=hat;
    // Sample real motion paths at 24–54 Hz. Coalesce identical poses.
    const subdivisions = name==='juggle'?4:3;
    let previous='';
    for(let i=0;i<count;i++){
      const steps=i>=2&&i<count-3?subdivisions:1;
      const duration=i<2||i>=count-2?65:ms;
      if(loop && i===loop.first)loops[name]=[frames.length,-1];
      for(let j=0;j<steps;j++){
        const q=blank(), time=i-2+j/steps;
        function box(c,x,y,w=1,h=1){
          if(w<=0 || h<=0)return;
          if(!colors[c]||![x,y,w,h].every(Number.isInteger)||x<0||y<0||x+w>56||y+h>37)
            throw Error([name,i,c,x,y,w,h].join(' '));
          rect(q,colors[c],x,y,w,h);
        }
        function stamp(x,y,rows){
          rows.forEach((r,j)=>[...r].forEach((c,k)=>{if(c!=='.')box(c,x+k,y+j)}));
        }
        function star(x,y,c='Y'){box(c,x-1,y,3);box(c,x,y-1,1,3)}
        function line(c,x,y,a,b){
          const steps=Math.max(1,Math.abs(x-a),Math.abs(y-b));
          for(let k=0;k<=steps;k++)box(c,round(x+(a-x)*k/steps),round(y+(b-y)*k/steps));
        }
        function hand(x,y){ box('B',x,y,4,4) }
        function crab({x=0,y=0,shut=false,bob=0,left=4,right=4,hop=0}={}){
          const t=21+bob-hop;
          q.head=[54,t];
          box('B',19,t,16,12-bob);
          for(const foot of [19,23,29,33])box('B',foot,33-hop,2,4);
          if(left!=null)hand(15,t+left);
          if(right!=null)hand(35,t+right);
          for(const eye of [21,31])box('K',eye+x,t+(shut?3:2+y),2,shut?1:2);
        }
        const edge=Math.min(i,count-1-i);
        const drawFrame={box,stamp,star,line,crab,hand};
        if(i===2 && !j && stage.shared[name]){
          // Capture a complete resting object without the crab's hands, notes or effects.
          draw({...drawFrame,crab:()=>{},hand:()=>{},rest:true},0,count-4,0,0);
          frames.rest=q.map(row=>row.slice());
          for(const row of q)row.fill(null);
        }
        if(!edge)crab();
        else if(edge===1)crab({bob:1,shut:true});
        else draw(drawFrame,i-2,count-4,Math.min(time,count-5-time),time);
        const stampKey=q.map(r=>r.map(p=>p||'.').join('')).join('/')+'|'+q.head;
        const delta=round(duration*(j+1)/steps)-round(duration*j/steps);
        const boundary=j===0 && loop && (i===loop.first || i===loop.last+1);
        if(stampKey===previous && !boundary) frames[frames.length-1].ms+=delta;
        else frames.push({g:q,ms:delta});
        previous=stampKey;
      }
      if(loop && i===loop.last){
        loops[name][1]=frames.length-1;
        if(loop.reverseExit){
          // A quick completion can turn around at any pose in the entrance.
          frames.push(...frames.slice(0,loops[name][0]).reverse());
          break;
        }
      }
    }
    if(!loop)stage.prepare(name,frames,{blank,rect,body:rawBody,B,D,K});
  }
  // Work. Information on props is decorative, never copied from a transcript.
  add('logs',26,108,({box,crab,hand},i,n,e,u)=>{
    const d= round(Math.max(0,2-e)), y=19+d;
    crab({x:1,y:Math.floor(i/4)%2,shut:i===9,right:null});
    box('X',38,y,17,14);box('U',39,y+1,15,2);box('W',40,y+1,2);
    const scroll=round(u*1.5);
    for(let k=0;k<5;k++){
      const row=(Math.floor(scroll/2)+k)%5;
      box(['L','V','W','Y','L'][row],39,y+4+2*k-scroll%2,[8,12,5,9,11][row]);
    }
    box('N',42,y+14,7);box('G',40,y+15,11);hand(35,26+round(wave(u,7)));
  });
  add('buildWait',28,100,({box,crab,hand,stamp,line},i,n,e,u)=>{
    crab({x:1,shut:i===8||i===21,right:null,bob:Math.floor(i/5)%2});
    const y=20+round(Math.max(0,2-e));
    box('J',38,y,16,12);box('I',39,y+1,14,10);
    stamp(40,y+3,['..NNNN..','.N....N.','N..N...N','N..NNN.N','.N....N.','..NNNN..']);
    box('I',42,y+4,4,4);
    line('J',44,y+6,44+round(2*wave(u,12)),y+6-round(2*wave(u+3,12)));
    for(let j=0;j<3;j++)box(j===Math.floor(i/2)%3?'T':'U',49+j,y+6);
    box('G',36,y+12,19,2);hand(35,24+round(wave(u,9)));
  });
  add('scrollDocs',30,104,({box,crab,hand},i,n,e,u)=>{
    const len= round(Math.min(20,6+e*4)), y=34-len;
    crab({x:1,y:i%8<4?0:1,right:null,shut:i===15});
    box('T',39,y,13,len);box('W',40,y,11,len);box('C',38,y,15,2);
    for(let k=0;k<5;k++){
      const dy=3+(k*3+15-round(u*1.7)%15)%15;
      if(dy<len-2)box(k===0?'U':'G',41,y+dy,8-(k%3)*2);
    }
    box('C',38,32,15,3);box('T',39,35,13);
    hand(35,26+round(2*wave(u,7)));
  });
  add('duck',28,117,({box,crab,hand,stamp,star},i,n,e,u)=>{
    const talk=i>6&&i<18, up=u>=15&&u<=20?round(4*(u-15)*(20-u)/6.25):0;
    crab({x:talk?1:0,y:talk?0:1,shut:i===5||i===20,right:null,bob:talk&&i%4<2?1:0});
    box('Z',38,34,16,2);box('M',39,36,14);
    stamp(39,23-up,['..YYYYY.....','.YYYYYYY....','.YXYYYYY....','TTTYYYY.....','.YYYYYY....Y','...YYYYYYYYY','..YYYYYYYYYY','..YYTTTTTYYY','..YYYYYYYYY.','...YYYYYYY..','....TTTTT...']);
    hand(35,28-round(5*Math.max(0,Math.min(1,(u-5)/2,(19-u)/2)))+round(wave(u,4)));
    if(talk)for(let j=0;j<=Math.floor((i-7)/3);j++)box('U',42+3*j,18,2,2);
    if(i>=18&&i<22)star(50,15);
  });
  add('checklist',19,115,({box,crab,line,hand,star},i,n,e,u)=>{
    const y=17+round(Math.max(0,2-e));
    crab({x:1,right:null,bob:i===9?1:0});
    box('M',38,y,15,17);box('W',39,y+1,13,15);box('G',42,y-1,7,3);
    for(let j=0;j<3;j++){box('S',41,y+4+j*4,3,3);box('N',45,y+5+j*4,5)}
    const t=Math.min(6,i), a=40+Math.min(2,t), b=y+5+Math.min(2,t);
    if(i>=1)line('L',40,y+5,a,b);
    if(i>2)line('L',42,y+7,40+t,y+9-t);
    hand(35+round(Math.min(u,4,Math.max(0,10-u))),round(b+2+Math.min(3,Math.max(0,u-5))));
    if(i>7&&i<12)star(49,y-2);
  });
  add('idea',18,95,({crab,box,stamp,star},i,n,e,u)=>{
    crab({x:1,y:-1,right:i>3?0:4,bob:i===3?-1:0,shut:i===2});
    const y=9+round(Math.max(0,3-e)+wave(u,9));
    stamp(40,y,['..TTTT..','.TYYYYT.','TYYWWYYT','TYWYYYYT','TYYYYYYT','.TYYYYT.','..TYYT..','..NNNN..','...GG...']);
    if(i>1&&i<10){star(38,y-2);star(50,y+1);box('Y',44,y-4,1,2)}
  });
  // Waiting and responses.
  add('hourglass',24,118,({crab,box,stamp,hand},i,n,e,u)=>{
    crab({x:1,y:i<10?0:1,shut:i===12,right:null});
    const top=20+round(Math.max(0,2-e)),c=Math.min(4,Math.floor(i/4));
    stamp(39,top,['MMMMMMMMMMMM','.JIIIIIIIIJ.','.JIIIIIIIIJ.','..JIIIIIIJ..','...JIIIIJ...','....JIIJ....','.....JJ.....','....JIIJ....','...JIIIIJ...','..JIIIIIIJ..','.JIIIIIIIIJ.','.JIIIIIIIIJ.','MMMMMMMMMMMM']);
    for(let j=c;j<4;j++)box('Y',41+j,top+2+j,8-j*2);
    for(let j=0;j<c;j++)box('T',41+j,top+11-j,8-j*2);
    box('Y',44,top+6+Math.floor((u*1.5)%4),2);hand(35,25+round(wave(u,9)));
  });
  add('question',20,110,({crab,stamp,star},i,n,e,u)=>{
    crab({x:1,y:-1,right:i<5?3:1,shut:i===9,bob:i%8===3?1:0});
    const y=11+round(wave(u,8)*2);
    stamp(40,y,['.UUUUUU.','UU....UU','UU....UU','.....UU.','...UUU..','...UU...','........','...JJ...','...JJ...']);
    if(i>4&&i<9)star(51,11);
  });
  add('thumb',16,95,({crab,stamp,star},i,n,e,u)=>{
    crab({x:1,right:1,bob:i<4?-1:0,shut:i===7});
    const y=14+round(Math.max(0,3-e));
    stamp(39,y,['....YY.....','....YY.....','...YYY.....','...YYY.....','UUYYYYYYYYY','UUYYYYYYYYT','UUYYYYYYYYY','UUYYYYYYYYT','UUYYYYYYYY.','UUYYYYYYYT.','..TTTTTTT..']);
    if(i>=3&&i<9){star(49,12-round((u-3)*0.9));star(39,13-round(wave(u,6)))}
  });
  // The helper supplies two standing frames at each end. The loop is inclusive
  // in the player, but the drawing phase is half-open, including all subframes.
  const tuck=4, breath=30;
  add('blanket',4+2*tuck+breath,100,({box,crab,stamp,hand},i,n,e,u)=>{
    const asleep=i>=tuck;
    const cover=asleep?1:u/tuck;
    const lift=.5-.5*Math.cos(Math.PI*cover);
    const y=34-round(6*lift);
    crab({shut:true,bob:1+round(lift),left:null,right:null});
    box('J',14,y+1,26,36-y);box('U',15,y,24,36-y);
    box('I',15,y,24,2);box('V',16,y+2,22);
    if(y<=30)for(let x=17;x<38;x+=6)box('I',x,y+4,2,2);
    const reach=round(6*Math.min(1,2*u));
    const palms=Math.min(y-2,26+reach);
    hand(14,palms);hand(36,palms);
    if(!asleep)return;

    // A shallow wave rolls out from the centre. The hem, face and hat stay put.
    const phase=(u-tuck)/breath;
    const radius=round(8*(.5-.5*Math.cos(2*Math.PI*phase)));
    if(radius){
      box('I',27-radius,y-1,2*radius,2);
      box('V',27-radius,y+1,2*radius);
      box('U',27-radius,y+2,2*radius);
    }
    // Two complete drifts per breath. Start and finish at a speck, away from the hat.
    const age=(phase*2)%1, x=40+round(6*age), zy=20-round(17*age);
    const life=Math.min(age,1-age);
    if(life<.03)return;
    if(life<.1)box('S',x+1,zy+1);
    else if(life<.23)stamp(x,zy,['GGG','.G.','GGG']);
    else stamp(x,zy,['GGGG','..G.','.G..','GGGG']);
  },null,{first:2+tuck,last:2+tuck+breath-1,reverseExit:true});
  // Short breaks.
  add('boba',22,118,({box,crab,hand,line},i,n,e,u)=>{
    const sip=round(Math.min(4,e)), x=39-sip,y=26-Math.min(3,sip);
    crab({x:1,y:1,shut:sip===4&&i%8<6,right:null});
    box('M',x,y+1,9,9);box('C',x+1,y+1,7,8);
    for(let j=0;j<3;j++)box('Z',x+1+j*2,y+7-(i+j)%2,2,2);
    box('W',x-1,y,11,2);line('R',x+6,y+2,x+5,y-3);line('R',x+5,y-3,x+4,y-3);
    line('R',x+4,y-3,36,24);
    hand(x-3,y+4);
  });
  add('jelly',22,96,({box,crab,hand},i,n,e,u)=>{
    const keys=[0,0,0,1,3,2,-2,1,0,-1,0,2,1,-2,1,-1,0,0,0];
    const stretch=round(keys[i]+(keys[i+1]-keys[i])*(u-i)), y=26+stretch;
    const x=40-Math.max(0,stretch);
    crab({x:1,y:1,shut:i===4,right:null,bob:i===4?1:0});
    box('V',36,34,19,2);box('J',38,36,15);
    box('R',x, y+2, 2*(46-x)+1,32-y);box('P',x+1,y+1,2*(46-x)-1,32-y);
    box('P',x+3,y,2*(46-x)-5);box('W',x+2,y+2,2);box('W',x+4,y+1);
    const reach=Math.max(0,Math.min(1,2-Math.min(Math.abs(u-4),Math.abs(u-11))));
    hand(35+round(3*reach),24+round(reach*(y-27)));
  });
  add('fishbowl',28,112,({box,crab,stamp},i,n,e,u)=>{
    const x=round(45+3*wave(u,24)), y=29+round(wave(u,12));
    crab({x:x<44?0:1,y:1,shut:i===15});
    stamp(39,22,['..UUUUUUUUUUUU..','...U........U...','..U..........U..','.U............U.','UIIIIIIIIIIIIIIU','UIVVVVVVVVVVVVIU','UIVVVVVVVVVVVVIU','UIVVVVVVVVVVVVIU','UIVVVVVVVVVVVVIU','.UVVVVVVVVVVVVU.','.UVVVVVVVVVVVVU.','..UVVVVVVVVVVU..','...UYYYYYYYYU...','....UUUUUUUU....','...JJJJJJJJJJ...']);
    const dir=i>=6&&i<18?-1:1;
    box('R',x,y,4,3);box('Y',x+1,y-1,2);box('Y',x+(dir===1?-2:4),y,2,3);
    box('X',x+(dir===1?3:0),y);box('W',x+1,26-Math.floor((u*1.4)%3));
  });
  add('juggle',37,74,({crab,box,hand},i,n,e,u)=>{
    crab({x:u%12<6?-1:1,y:u%12<6?0:-1,left:null,right:null});
    hand(10,25-round(2*Math.max(0,wave(u,8))));
    hand(40,25-round(2*Math.max(0,-wave(u,8))));
    for(let j=0;j<3;j++){
      const t=u-j*4;
      if(t<0||t>24)continue;
      const phase=(t%12)/12, right=t<12||t===24;
      const pos=phase-.15*wave(phase,1);
      const x=round(10+30*(right?pos:1-pos));
      const y=21-round(20*4*phase*(1-phase));
      box(['L','U','R'][j],x,y,4,4);box('W',x+1,y+1);
    }
  });
  // Six outfit-specific actions. Hats are drawn by the existing independent hat layer.
  add('pancake',23,94,({crab,box,hand,star},i,n,e,u)=>{
    const t=Math.max(0,Math.min(1,(u-4)/10)),h=round(15*4*t*(1-t));
    const y=27-round(Math.max(0,2-Math.min(Math.abs(u-4),Math.abs(u-14))));
    crab({x:1,y:h>6?-1:0,right:null,shut:i===15,bob:i===14?1:0});
    box('M',36,y+1,9,2);box('X',41,y,14,2);box('N',43,y+2,10);
    box('N',41,y-1,2);box('N',53,y-1,2);
    const w=h>=12?4:10, x=48-w/2;
    box('T',x,y-h-3,w,3);box('Y',x+1,y-h-4,w-2,2);
    if(h>=12)star(41,12);hand(35,y);
  },'chef');
  add('purr',24,108,({crab,stamp,hand,box},i,n,e,u)=>{
    const d=round(1+wave(u,10));
    crab({shut:e>0,bob:d,left:null,right:null});
    hand(15,24+d);hand(35,24+d);
    const y=18-Math.floor((u*1.5)%10);
    stamp(40+round(wave(u,10)),y,['.PP.PP.','PPPPPPP','PPPPPPP','.PPPPP.','..PPP..','...P...']);
    if(d===2){box('C',10,23,3);box('C',11,26,2)}
  },'cat');
  add('cards',23,95,({crab,box,hand,star},i,n,e,u)=>{
    const spread=Math.min(1,e/5);
    crab({x:1,y:-1,right:null,shut:i===9});
    for(let j=0;j<3;j++){
      const x=38+round(j*5*spread),y=21-round(spread*(5+5*wave(u+3*j,18)));
      box('X',x,y,7,9);box('W',x+1,y+1,5,7);
      box(j===1?'J':'R',x+2,y+3,3,3);box('T',x+1,y+1);
    }
    hand(35,21+round(2*wave(u,9)));
    if(i>5&&i<10)star(45,8);
  },'tophat');
  add('popper',22,100,({crab,box,stamp,hand,star},i,n,e,u)=>{
    crab({x:1,y:-1,shut:i===5||i===6,bob:i===4?1:0,right:null});
    stamp(37,18,['...UU....','..UUYY...','.UUYYRR..','UUYYRRUU.','.YYRRUUY.','.YRRUUY..','.RRUUY...','.RUUY....','.UUY.....','.UY......']);
    hand(35,24);
    if(i>=5&&i<=14){
      const u0=u-5;
      for(let j=0;j<11;j++){
        const x=41+round((j-5)*.25*u0),y=18+round((.28*u0-(3+j%4*.48))*u0);
        box(['Y','R','L','U','P'][j%5],x,y,1+j%2,2-j%2);
      }
      if(u0>=1&&u0<5)star(47,12);
    }
  },'party');
  add('snowglobe',26,108,({crab,box,stamp,hand},i,n,e,u)=>{
    const shake=i<10?round(wave(u,5)):0, x=38+shake,y=18+(i<10?Math.abs(shake):0);
    crab({x:1,right:null,shut:i===3});
    stamp(x,y,['....UUUUUU....','..UUIIIIIIUU..','.UIIIIIIIIIIU.','.UIVVVVVVVVIU.','UIVVVVVVVVVVIU','UIVVVVVVVVVVIU','UIVVVVVVVVVVIU','UIVVVVVVVVVVIU','.UIVVVVVVVVIU.','.UIVVVVVVVVIU.','..UWWWWWWWWU..','...UUUUUUUU...','..MMMMMMMMMM..','.ZZZZZZZZZZZZ.']);
    for(let j=0;j<3;j++)box('L',x+6-j,y+5+2*j,2+j*2,2);
    for(let j=0;j<8;j++)box('W',x+3+(j*3)%8,y+2+Math.floor(u*1.8+j*5)%8);
    hand(x-3,y+8);
  },'santa');
  add('dozeBook',28,116,({box,crab,hand,stamp},i,n,e,u)=>{
    const d=i<9?0:round(Math.min(3,(u-9)/2,e));
    crab({shut:i>=8,x:i<8?round(wave(u,6)):0,y:1,bob:d,right:null});
    const y=23+Math.min(6,2*d);
    stamp(36,y,['RRRR....RRRRR','RWWWWSWSWWWWR','RWGGWWSWGGGWR','RWWWGWSWWWWWR','RWGGWWSWGGGWR','RWWWWWSWWWWWR','RRRRRRSRRRRRR','.....RRR.....']);
    if(i<8)box('C',46-round(u),y+1,1,5);
    hand(34,y+3);
    if(d>0)stamp(41,11-Math.floor((u*1.4)%6),['GGGG','..G.','.G..','GGGG']);
  },'grad');
  require('./pastimes.js')(add,wave,round);
  require('./diversions.js')(add,wave,round);
  festivals.moves(add,wave,round);
  return {names,loops};
};
