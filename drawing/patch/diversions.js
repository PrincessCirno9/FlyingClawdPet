// Third set. Original 56×37 choreography with the shared square-eyed sprite.
// See the README credits for the Clawd 400 action ideas (风花叶, CC BY 4.0).
module.exports = (add, wave, round) => {
  const unit=t=>Math.max(0,Math.min(1,t));
  const ease=t=>(1-Math.cos(Math.PI*unit(t)))/2;
  const arc=t=>4*t*(1-t);
  const mix=(a,b,t)=>round(a+(b-a)*t);
  function paper({box},x,y,accent){
    box('N',x,y,10,13);box('W',x+1,y+1,8,11);
    box(accent,x+2,y+3,6,2);box('G',x+2,y+7,5);box('S',x+2,y+9,4);
  }
  // Tool indicators never claim success or display source text.
  add('cloudPush',28,92,({crab,box,stamp,hand},i,n,e,u)=>{
    const t=u/(n-1),p=unit((u-3)/16);
    crab({x:1,y:p<.4?1:-1,right:null,shut:i===19});
    const y=6+round(wave(u,17));
    stamp(39,y,['.....UUUU......','....UIWWIU.....','..UUWWWWWWUU...','.UIWWWWWWWWIUU.','UWWWWWWWWWWWWWU','UWWWWWWWWWWWWWU','.UVVVVVVVVVVVU.','..UUUUUUUUUUU..']);
    if(t<.9)stamp(43,24-round(13*ease(p)),['...J...','..JJJ..','.JJJJJ.','JJJJJJJ','..JJJ..','..JJJ..']);
    box('T',38,29,16,5);box('Y',38,29,16,3);box('M',41,31,2);box('M',50,31,2);
    hand(35,26+round(2*wave(u,10)));
  });
  add('copyPages',26,92,(d,i,n,e,u)=>{
    const {crab,hand,star}=d,t=ease((u-2)/12);
    crab({x:1,y:1,right:null,shut:i===13});
    paper(d,37,22,'U');
    paper(d,37+round(8*t),22-round(7*arc(t)+4*t),'L');
    hand(35+round(3*t),26-round(6*arc(t)));
    if(u>13&&u<18)star(49,13);
  });
  add('ping',29,88,({crab,box,line,hand},i,n,e,u)=>{
    const t=(u%12)/12;
    crab({x:1,right:null,shut:i===12});
    box('J',38,22,16,11);box('U',39,23,14,8);box('N',41,33,10,2);
    box('L',49,31,2);line('W',40,27,43,27);line('W',43,27,45,24);
    line('W',45,24,47,30);line('W',47,30,49,27);line('W',49,27,51,27);
    for(let j=0;j<3;j++){
      const size=(t+j/3)%1,w=round(size*6);
      if(w===0)continue;
      const y=20-round(size*10);
      box(j===1?'L':'U',46-w,y,2*w+1);box('J',45-w,y+1);box('J',47+w,y+1);
    }
    hand(35,25+round(wave(u,6)));
  });
  add('fileAway',28,96,(d,i,n,e,u)=>{
    const {crab,box,hand}=d,p=ease((u-1)/15);
    crab({x:1,y:p<.55?-1:1,right:null,shut:i===17,bob:i===16?1:0});
    box('M',37,23,17,12);box('T',38,21,7,2);
    paper(d,40+round(3*wave(p,2)),10+round(12*p),'P');
    const y=25+round(2*arc(p));
    box('T',37,y,18,10-(y-25));box('Y',38,y,16,9-(y-25));box('W',40,y+2,5,2);
    hand(35,24+round(2*wave(u,14)));
  });
  // Quiet focus, long jobs, a second head rub, and a wish after dark.
  add('meditate',36,96,({crab,box,hand,stamp},i,n,e,u)=>{
    const y=round(2*wave(u,24));
    crab({shut:e>2,bob:round(wave(u,24)),left:null,right:null});
    hand(14,27+y);hand(36,27+y);
    for(let side=0;side<2;side++){
      const t=(u+side*13)%26;
      const x=(side?44:8)+round(3*wave(t,20)),b=7+round(t*.96);
      stamp(x,b,side?['LLL.','.LLL','..L.']:['.LLL','LLL.','.L..']);
      box('Y',x+1,b+2);
    }
  });
  add('recharge',30,102,({crab,box,hand,line,stamp},i,n,e,u)=>{
    const t=unit(u/20);
    crab({x:1,y:1,right:null,shut:i>7&&i<17});
    box('J',39,22,15,10);box('J',54,25,2,4);box('W',40,23,13,8);
    for(let j=0;j<4;j++)if(t>(j+.2)/4)box(t<.3?'R':t<.6?'T':'L',41+j*3,24,2,6);
    line('N',36,30,39,27);hand(34,28);
    stamp(43,10+round(wave(u,8)),['...YY.','..YY..','.YYY..','YYYYYY','..YYY.','..YY..','.YY...','.Y....']);
  });
  add('blush',26,92,({crab,box,hand,stamp},i,n,e,u)=>{
    const squeeze=ease(e/4);
    crab({bob:round(2*squeeze),shut:squeeze>.6,left:null,right:null});
    for(const x of [20,31])if(squeeze>.25)box('P',x,26+round(2*squeeze),3,1);
    const h=26+round(wave(u,7));
    hand(15,h);hand(35,h);
    if(squeeze>.6)for(const x of [8,42]){
      const t=(u+(x===8?5:0))%10;
      stamp(x+round(wave(t,8)),20-round(t),['.PP.','PPPP','.PP.']);
    }
  });
  add('wish',36,100,({crab,star,line,hand},i,n,e,u)=>{
    const p=unit((u-2)/16);
    crab({x:i<10?-1:1,y:0,shut:i>=18&&e>2,left:null,right:null});
    hand(15,25-round(3*ease(e/5)));hand(35,25-round(3*ease(e/5)));
    if(p>0&&p<1){
      const x=mix(4,52,p),y=mix(2,6,p);
      line('V',Math.max(0,x-7),y-1,x-1,y);star(x,y);
    }
    if(i%10<7)star(8,13,'V');
    if(i>16&&i<28)star(46,14-round(wave(u,7)),'Y');
  });
  // Perched scenes. The strings, seeds and fireflies stay clear of all hats.
  add('kite',37,90,({crab,stamp,line,hand,box},i,n,e,u)=>{
    const k=round(3*wave(u,24)),x=45+k,y=9+round(3*wave(u+4,17));
    crab({x:1,y:-1,shut:i===21,right:null});
    line('G',37,26,42,19+k);line('G',42,19+k,x,y);
    stamp(x-4,y-5,['....R....','...RRY...','..RRRYY..','.RRRRYYY.','UUUUWYYYY','.UUUUVVV.','..UUUVV..','...UUV...','...UU....','....U....']);
    for(let j=0;j<4;j++)box(j%2?'R':'T',x+1+j+round(wave(u+2*j,10)),y+5+j*2,2);
    hand(35,24+round(wave(u,9)));
  });
  add('fireflies',39,91,({crab,box,hand,star},i,n,e,u)=>{
    const open=round(ease(e/6)*3);
    crab({x:i%18<9?1:-1,right:null,shut:i===24});
    hand(35,26-open);
    for(let j=0;j<5;j++){
      const phase=u+5*j, x=(j%2?8:46)+round(5*wave(phase,29)),
            y=14+j+round(9*wave(phase+3,19));
      if(wave(phase,13)>.28)star(x,y,'Y');else box('T',x,y);
      box('W',x,y);
    }
  });
  add('dandelion',36,93,({crab,box,hand,line},i,n,e,u)=>{
    crab({x:1,right:null,shut:i>4&&i<16});
    line('L',37,30,41,20);box('L',39,25,3);
    for(let j=0;j<9;j++){
      const p=unit((u-4-j)/17);
      const x=41+round(3*wave(j,9)+p*(8+j%3)),y=18+round(3*wave(j+2,9)-p*(8+j%5)+p*wave(u+j,9));
      box('G',x,y);box('W',x-1,y-1,3);box('S',x,y-2);
    }
    hand(35,26);
  });
  // Rope rises behind the crab, then travels beneath its feet on each jump.
  add('skipRope',38,89,({crab,box,hand,line},i,n,e,u)=>{
    const phase=u/11, s=wave(phase,1), hop=round(5*Math.max(0,s)),sideY=26-hop;
    const reach=round(2*wave(u+2,11));
    function rope(front){
      for(let step=0;step<=216;step++){
        const t=step/216, x=round(9+36*t);
        const y=round(sideY+(front?14*s*arc(t):-22*Math.abs(s)*(1-Math.pow(2*t-1,4))));
        if(!front&&x>=14&&x<=39&&y>=7)continue;
        box('U',x,y);
      }
    }
    if(s<0)rope(false);
    crab({hop,shut:i%11===7,left:null,right:null});
    if(s>=0)rope(true);
    for(const x of [14,36]){
      line('J',x+1,sideY,x===14?9:45,sideY);hand(x,sideY-2);
    }
    if(hop>0)box('G',22+reach,36,10);
  });
  add('burger',36,93,({box,crab,hand},i,n,e,u)=>{
    crab({x:1,y:i<15?-1:1,shut:i===20,right:null});
    box('U',36,35,19,2);
    const layer=(when,y)=>round(y-12*(1-ease((u-when)/5)));
    box('T',39,32,14,3);
    if(u>=2)box('M',38,layer(2,29),16,3);
    if(u>=7){
      const y=layer(7,27);
      box('Y',39,y,14,2);box('Y',42,y+2,3,2);
    }
    if(u>=11)box('R',39,layer(11,25),14,2);
    if(u>=15){const y=layer(15,23);box('L',38,y,16,2);box('L',49,y+2,3)}
    if(u>=19){
      const y=layer(19,19);
      box('T',39,y+1,14,3);box('Y',41,y,10,3);
      for(const x of [43,46,49])box('W',x,y+1);
    }
    hand(35,25+round(3*wave(u,5)));
  });
  add('violin',38,84,({crab,box,stamp,hand,line},i,n,e,u)=>{
    const slide=round(3*wave(u,10));
    crab({x:1,shut:e>3&&i%16<12,right:null,bob:round(wave(u,10))});
    line('Z',41,27,52,18);line('M',41,28,52,19);box('Z',51,16,3,4);
    stamp(37,23,['..MMM..MMM.','.MTTTMMTTTM','MTTMTTTTMTM','MTTTTMMTTTM','.MTTTTTTMM.','.MTTTTTTM..','..MMMMMM...']);
    line('C',40,28,52,19);
    line('Z',39+slide,18+slide,49+slide,29+slide);
    line('W',40+slide,18+slide,50+slide,29+slide);
    hand(35,25+round(wave(u,10)));
    const y=13-round(u%9);
    box('U',45,y,3,2);box('U',47,y-4,1,4);box('U',48,y-4,2);
  });
  add('umbrella',35,93,({crab,box,stamp,line,hand},i,n,e,u)=>{
    crab({x:1,y:i%14<7?-1:0,shut:i===12,right:null});
    const h=round(wave(u,20)),y=14+h;
    for(let j=0;j<5;j++){
      const t=(u*1.45+j*3)%10;box('U',40+j*3,1+Math.floor(t),1,2);
    }
    line('M',37,29,46,y+4);
    stamp(38,y-3,['.......Y........','.....RRRRR......','...RRRWWWRRR....','..RRRWWWWWRRR...','.RRRWWWWWWWRRR..','RRRWWWWWWWWWRRR.','RRRRRRRRRRRRRRRR','R...R......R...R']);
    hand(35,26+h);
    box('L',46,29,1,5);box('L',43,29,3,2);box('L',47,30,3,2);
    box('M',43,33,7,4);box('T',42,33,9);
    box('V',53,20+Math.floor((u*1.5)%14),1,2);
  });
  add('channels',38,90,({crab,box,stamp,line,hand,rest},i,n,e,u)=>{
    const channel=Math.floor(i/11);
    crab({x:1,shut:i%11===0,right:null});
    line('N',41,13,46,19);line('N',50,14,46,19);
    box('Z',39,19,16,15);box('T',40,20,14,12);
    box('J',40,21,12,10);box('W',53,22);box('R',53,25);
    box('Z',40,34,2,3);box('Z',51,34,2,3);
    if(rest)return;
    if(i%11<2)for(let k=0;k<5;k++)box(k%2?'W':'V',40+round(2+2*wave(u+k,3)),21+2*k,8);
    else if(channel===0){
      box('V',40,21,12,10);box('Y',42+round(5*(i/11)),23,3,3);box('L',40,28,12,3);
    }else if(channel===1){
      for(let j=0;j<4;j++)box('P',41+2*j,25+round(2*wave(u+j,6)),2,2);
    }else stamp(42,23,['..YYY...','.Y...Y..','Y.Y.Y.Y.','Y.....Y.','.Y.Y.Y..','..YYY...']);
    box('N',35,25,3,6);hand(33,27+round(wave(u,5)));
  });
  // The hat remains a separate layer. These are rare outfit-specific breaks.
  add('steamer',35,93,({crab,box,hand,stamp},i,n,e,u)=>{
    const y=24-round(10*ease(e/7));
    crab({x:1,y:i<10?0:1,shut:i===14,right:null});
    box('T',37,29,18,7);box('Y',38,30,16,2);box('M',37,33,18);
    for(let j=0;j<2;j++)stamp(39+j*7,25,['..SS..','.SWWWS','SWWWWW','SWSWWW','.SSSS.']);
    box('M',37,y,18,3);box('Y',39,y-2,14,3);box('M',44,y-4,4,2);
    hand(34,y+1);
    if(e>=6)for(let j=0;j<3;j++){
      const t=(u+2*j)%6;box('S',41+4*j+round(wave(t,6)),23-round(t),1,2);
    }
  },'chef');
  add('balloon',31,102,({crab,stamp,hand,line},i,n,e,u)=>{
    const x=40+round(2*wave(u,22)),y=7+round(3*wave(u,13));
    crab({x:1,y:-1,shut:i%15===9,right:null});
    line('G',37,25,x+6,y+10);
    stamp(x,y,['..RRR...RRR..','.RPPPR.RPPPR.','RPWWPPRPPPPPR','RPWPPPPPPPPPR','RPPPPPPPPPPPR','.RPPPPPPPPPR.','..RPPPPPPPR..','...RPPPPPR...','....RPPPR....','.....RPR.....','......R......','.....RRR.....']);
    hand(35,24+round(2*wave(u,13)));
  },'bow');
  add('lantern',39,98,({crab,stamp,star,hand},i,n,e,u)=>{
    const p=ease((u-5)/24),x=40+round(2*wave(u,19)),y=23-round(21*p);
    crab({x:1,y:p>.4?-1:0,shut:i>22&&i<29,right:null});
    stamp(x,y,['..RRRRRRR..','.RRTTTTTRR.','RRTYYYYYTRR','RTYYYYYYYTR','RTYYWWWYYTR','RTYYWWWYYTR','RTYYYYYYYTR','.RTYYYYYTR.','.RRYYYYYRR.','..RTTYTTR..','...TTTTT...','...MYYYM...','....MMM....']);
    if(i>12&&i<27)star(53,24-round(10*p));
    hand(35,27-round(6*arc(ease(u/22))));
  },'halo');
  add('tumbleweed',35,90,({crab,box,line},i,n,e,u)=>{
    const t=ease(u/(n-1)),x=round(50-45*t),y=31-round(3*Math.abs(wave(u,11)));
    for(let j=0;j<10;j++){
      const a=-u*.35+j*Math.PI/5, b=a+Math.PI/5;
      const r=j%2?4:5,s=9-r;
      const ox=round(r*Math.cos(a)),oy=round(r*Math.sin(a));
      line('T',x+ox,y+oy,x+round(s*Math.cos(b)),y+round(s*Math.sin(b)));
      if(j%2)line('M',x+ox,y+oy,x+round(3*Math.cos(a+2)),y+round(3*Math.sin(a+2)));
      else box('Y',x+ox,y+oy);
    }
    crab({x:x<24?-1:1,y:1,shut:i===16,bob:round(wave(u,19))});
    for(let k=0;k<3;k++)box('S',48-round((u+4*k)%10),14+3*k,3);
  },'cowboy');
};
