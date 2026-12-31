// Second set of desktop actions. Clawd 400 by 风花叶 (CC BY 4.0) provided
// action ideas. The sprite, outfits, prop drawings and motion paths are local.
module.exports = (add, wave, round) => {
  const clamp = (t, n=1) => Math.max(0, Math.min(n,t));
  const bounce = t => 4*t*(1-t);
  // Arms crossing the shell get a one-cell shaded edge, still within a 4x4 hand.
  function frontHand({box},x,y){
    box('D',x,y,4,4);box('B',x+1,y,3,3);
  }
  function monitor({box},y=18){
    box('X',38,y,17,15);box('J',39,y+1,15,13);box('U',39,y+1,15,2);
    box('W',40,y+1,2);box('N',44,y+15,5,2);box('G',40,y+17,13);
  }
  function note({box},x,y,c){
    box(c,x,y+4,3,2);box(c,x+2,y,1,5);box(c,x+3,y+1,2,1);
  }
  // Tool cues. A moving dot, folded lines and a small chart stand in for private data.
  add('mergePaths',27,100,(d,i,n,e,u)=>{
    const {crab,box,line,hand,star}=d;
    crab({x:1,right:null,shut:i===16});monitor(d);
    line('V',41,23,45,23);line('V',45,23,49,27);
    line('L',41,30,45,30);line('L',45,30,49,27);line('Y',49,27,52,27);
    const progress=clamp(u/17),x=round(40+11*progress);
    if(x<=48){
      const k=clamp((x-43)/5);
      box('W',x,round(22+4*k),2,2);box('Y',x,round(29-3*k),2,2);
    }else box('Y',x,26,2,3);
    hand(35,25+round(wave(u,5)));
    if(i>16&&i<21)star(48,12);
  });
  add('indent',26,96,(d,i,n,e,u)=>{
    const {crab,box,hand}=d;
    crab({x:1,y:i>10?1:0,right:null,shut:i===15});monitor(d);
    for(let row=0;row<5;row++){
      const pos=round(clamp((u-2-2*row)/4)*[0,2,4,2,0][row]);
      box(['V','L','W','Y','V'][row],40+pos,22+row*2,[11,8,7,9,6][row]);
    }
    const line=Math.min(4,Math.floor(u/3));
    box('W',52,22+line*2,1,2);hand(35,24+round(2*wave(u,4)));
  });
  add('notFound',20,105,({crab,box,stamp,hand},i,n,e,u)=>{
    const x=39+round(wave(u,6)*clamp(1-e/10)),y=18+round(3-clamp(e,3)+wave(u,10));
    if(i>=5&&i<14)stamp(44,8+round(2*wave(u,8)),['.YYY.','Y...Y','...Y.','..Y..','.....','..T..']);
    crab({x:1,right:null,shut:i===6,bob:i===6?1:0});
    box('M',x+7,y+11,2,26-y);box('M',x,y,16,12);box('R',x+1,y+1,14,10);
    stamp(x+2,y+3,['W.W.WWW.W.W','W.W.W.W.W.W','WWW.W.W.WWW','..W.W.W...W','..W.WWW...W']);
    hand(35,y+7);
  });
  add('reportChart',29,90,({crab,box,line,hand,star},i,n,e,u)=>{
    crab({x:1,y:i<7?1:0,right:null,shut:i===14});
    box('M',38,17,17,18);box('C',39,18,15,15);
    for(let k=0;k<3;k++){
      const h=round([5,9,12][k]*clamp((u-k*4)/6));
      box(['L','U','T'][k],41+4*k,32-h,3,h);
    }
    const y=30-round(11*clamp((u-3)/13));
    line('Z',36,28,43,y); hand(34,26);
    if(i>16&&i<22)star(51,13);
  });
  // Short reactions, kept out of the way of decision and completion badges.
  add('wink',17,84,({crab,box,star},i,n,e,u)=>{
    const wink=i>=2&&i<=8;
    crab({right:wink?1:4});
    if(wink){box('B',31,23,2);star(40+round(u*.75),20-round(u*.92));}
    if(i>=7&&i<=10)star(48,18,'V');
  });
  add('startle',19,82,({crab,stamp,hand},i,n,e,u)=>{
    const up=round(3*bounce(clamp(u/8)));
    crab({bob:-up,shut:i===9,left:null,right:null});
    hand(14,25-2*up);hand(36,25-2*up);
    if(i<=10)stamp(43,12-up-round(2*wave(u,11)),['YY','YY','YY','YY','..','TT','TT']);
  });
  add('yawn',31,107,({crab,stamp,box},i,n,e,u)=>{
    const cover=round(5*clamp(e/6));
    crab({shut:e>=4,bob:round(2*clamp(e/4)+.45*wave(u,10)),right:null});
    frontHand({box},35-cover,29-round(1.5*wave(u,12)));
    if(e>4)stamp(40+round(wave(u,9)),18-round((u-4)*.65),['GGGG','..G.','.G..','GGGG']);
  });
  add('giggle',19,95,({crab,box},i,n,e,u)=>{
    const bob=round(wave(u,4)*1.2);
    crab({shut:e>=1,bob,left:null,right:null});
    const d=round(6*clamp(e/2));
    frontHand({box},15+d,27+bob);frontHand({box},35-d,27+bob);
    if(e>2)for(const x of [10,41]){box('Y',x,20+bob,3);box('T',x+1,23+bob,2)}
  });
  // Breaks. Keep the snack to the side of the face and move the hand with it.
  add('pizza',27,95,({crab,box,stamp,hand},i,n,e,u)=>{
    const bite=i<8?0:i<15?3:6;
    const up=round(4*clamp(e/5)),x=39-up-bite,y=27-round(up*.75);
    crab({x:1,y:1,shut:i===7||i===8||i===14||i===15,right:null});
    stamp(x,y,['..........TTM','.......YYYTTM','....YYRRYYTTM','.YYYYYRRYYTTM','YYYYYYYYYYTTM','..YYYRRYYYTTM','.....RRYYYTTM','........YYTTM','..........TTM'].map(row=>'.'.repeat(bite)+row.slice(bite)));
    if(i>7&&i<14)box('Y',x+5,y+6,1,1+round(2*wave(u-7,14)));
    hand(36+round(wave(u,8)),y+5);
  });
  add('noodles',31,97,({crab,box,hand,stamp,line},i,n,e,u)=>{
    crab({x:1,y:1,shut:i%12===8||i%12===9,right:null});
    const lift=clamp(1-Math.cos(u*Math.PI/6),2)/2,top=27-round(12*lift);
    for(let j=0;j<4;j++)for(let y=top;y<30;y++)
      box('Y',40+2*j+round(wave(y+u+j,7)),y);
    line('Z',36,top+2,50,top-1);line('M',36,top+4,50,top+1);
    stamp(38,29,['RRRRRRRRRRRRRRR','.WWWWWWWWWWWWW.','.WIWUIWUWIWUIW.','..WWWWWWWWWWW..','...WWWWWWWWW...','....RRRRRRR....','.....RRRRR.....']);
    hand(35,top+1);
  });
  add('popcorn',29,94,({crab,box,hand,stamp},i,n,e,u)=>{
    const t=(u%8)/8;
    crab({x:1,y:t<.7?-1:0,shut:t>.85,right:null});
    stamp(38,24,['.YYWWYYYWWY.','YYWWWYYWWWWY','RRRRRRRRRRRR','WWRRWWRRWWRR','.WRRWWRRWWR.','.WRRWWRRWWR.','.WRRWWRRWWR.','.WRRWWRRWWR.','..RRWWRRWW..','..RRWWRRWW..','..RRRRRRRR..']);
    const x=round(44-6*t),y=21-round(14*bounce(t));
    box('T',x,y,3,3);box('W',x,y,2,2);box('Y',x+2,y+1);
    hand(35,26-round(4*clamp((t-.5)*3)));
  });
  add('piano',32,92,(d,i,n,e,u)=>{
    const {crab,box,hand}=d;
    crab({x:1,y:1,shut:i%9>6,bob:round(wave(u,7)),right:null});
    box('X',39,26,16,6);box('Z',40,32,2,5);box('Z',52,32,2,5);
    const key=round(2+2*wave(u,9));
    for(let k=0;k<7;k++){
      box(!d.rest && k===key?'V':'W',40+2*k,27,2,4);
      if(k<6&&k!==2&&k!==3)box('X',41+2*k,27,1,2);
    }
    if(d.rest)return;
    hand(37+key,24+(i%3===0?1:0));
    for(let j=0;j<2;j++){const t=(u+6*j)%13;note(d,39+j*8+round(wave(t,8)),18-round(t),j?'U':'M')}
  });
  add('yoyo',32,84,({crab,box,line,hand},i,n,e,u)=>{
    const drop=(1-Math.cos(u*Math.PI/6))/2,x=41+round(4*wave(u,12)),y=22+round(12*drop);
    crab({x:1,y:drop>.45?1:0,right:null});
    line('N',38,21,x+2,y);hand(36,20+round(wave(u,6)));
    box('R',x,y-2,5,5);box('Y',x+1,y-1,3,3);box('R',x+2,y);
  });
  // The two windowsill scenes share the window's baseline.
  add('feedBird',35,95,({crab,box,stamp,hand},i,n,e,u)=>{
    const arrival=clamp(e/7),peck=e>7&&i%7<3;
    crab({x:1,y:e<5?-1:1,shut:i===19,right:null});
    const palm=25+round(6*arrival);
    hand(35,palm);
    if(i<22)box('Y',37,palm-1,2);
    if(i<12)box('T',39,palm);
    const x=42+round(3*(1-arrival))-(peck?1:0),y=27-round(18*(1-arrival))+(peck?1:0);
    stamp(x,y,['.MMMM......','MCCMM......','MCXMM....MM','MCCMMMMMMM.','.CCCCMMM...','..CCCCC....','...TT......']);
    box('T',x-2,y+3,2,1);box('Z',x+3,y+7,1,peck?2:3);box('Z',x+5,y+7,1,peck?2:3);
    if(e<7){const h=round(2+2*wave(u,3));box('M',x+4,y-h,3,h+2);box('Z',x+6,y-h,2,2)}
    if(peck)box('T',x-3,y+4);
  });
  add('stargaze',36,106,({crab,box,star,line,hand},i,n,e,u)=>{
    const y=17+round(2*wave(u,18));
    crab({x:1,y:-1,right:null,shut:i===12});
    line('Z',44,25,39,36);line('Z',44,25,50,36);box('M',43,round((22+y)/2),3,27-round((22+y)/2));
    line('J',37,24,51,y);line('U',37,23,51,y-1);line('J',37,22,51,y-2);
    box('U',49,y-4,5,6);box('I',53,y-4,2,5);hand(35,24);
    for(let j=0;j<3;j++){
      if((i+j*4)%10<7)star([41,48,52][j],[7,3,9][j],j===1?'W':'Y');
    }
  });
  add('cocoa',33,105,({crab,box,hand,stamp},i,n,e,u)=>{
    const lift=clamp(e/6),x=39-round(4*lift),y=26-round(3*lift);
    crab({x:1,y:1,shut:lift>=1&&i%6!==0,right:null});
    stamp(x,y,['WWWWWWWWWW...','WMMMMMMMMW...','RRRRRRRRRRWW.','RRRRRRRRRR.WW','RRWRRRRWRR..W','RRRWWWWRRR.WW','RRRRWWRRRRWW.','RRRRRRRRRR...','.RRRRRRRR....','.SSSSSSSS....']);
    hand(x-3,y+4);
    for(let j=0;j<2;j++)for(let k=0;k<5;k++){
      const t=(u*1.5+5*j+k)%12;
      box('G',x+4+3*j+round(wave(t+u,9)),y-1-Math.floor(t));
    }
  });
  // Rare tricks associated with the crown, baseball cap, daisy and straw hat.
  add('royal',28,104,({crab,box,hand,star,stamp},i,n,e,u)=>{
    crab({left:null,right:null,bob:round(wave(u,11)),shut:i===12});
    box('M',37,16,2,19);
    stamp(34,11,['....Y....','..YYYYY..','.YYRRRYY.','YYRRWRRYY','.YYRRRYY.','..YYYYY..','....Y....']);
    hand(35,24);
    const h=round(3*wave(u,6));
    hand(14,20+h);if(i%9<4)star(42,10);
    if(i>6&&i<16)star(10,13+round(wave(u,7)),'V');
  },'crown');
  add('dj',32,85,(d,i,n,e,u)=>{
    const {crab,stamp,box,hand}=d;
    crab({x:1,shut:i%8>=5,bob:round(wave(u,7)),right:null});
    box('J',39,24,16,10);box('X',39,33,16,2);
    box('N',40,35,2,2);box('N',52,35,2,2);
    stamp(39,24,['..XXXX...','.XGGXXX..','XXGXXXXX.','XXXPPXXX.','XXXPPXXX.','XXXXXXXX.','.XXXXXX..','..XXXX...']);
    box('W',43+round(3*wave(u,9)),28+round(3*wave(u+2,9)));
    for(let j=0;j<3;j++){
      const h=d.rest?1:round(3+2*wave(u+j*2,8));
      box(j===1?'Y':'L',48+j*2,32-h,1,h);
    }
    if(d.rest)return;
    hand(37+round(1+wave(u,6)),24);
    note(d,41,15-round(4*wave(u,15)),'M');note(d,48,10+round(3*wave(u,9)),'U');
  },'cap');
  add('bee',32,100,({crab,box,stamp,hand},i,n,e,u)=>{
    const x=43+round(4*wave(u,20)),y=12+round(6*wave(u+4,17));
    crab({x:1,y:y<11?-1:0,right:null,shut:i===17});
    box('L',41,24,1,9);box('L',42,29,3,2);
    stamp(38,19,['..PPP..','..PPP..','PPYYYPP','PPYYYPP','..PPP..','..PPP..']);
    hand(37,27);
    stamp(x,y,['.YYXYY.','YYXXYYX','YYXXYYX','.YYXYY.']);
    box('I',x+1,y-(i%2?2:1),2,i%2?2:1);box('W',x+4,y-1,2,1);
    box('X',x,y+1,1,1);
  },'daisy');
  add('picnic',31,105,({crab,box,line,stamp,hand},i,n,e,u)=>{
    const y=27+round(Math.max(0,2-e));
    crab({x:1,y:1,right:null,shut:i===16});
    line('M',38,y,41,y-6);box('M',41,y-6,9);line('M',49,y-6,53,y);
    const lift=round(10*clamp(e/7));
    stamp(42,y-lift,['...L...','..LL...','.RR.RR.','RRRRRRR','RRRWRRR','RRRRRRR','.RRRRR.']);
    box('T',38,y,15,8);box('Z',37,y,17,2);
    for(let k=0;k<5;k++)for(let j=0;j<3;j++)box((k+j)%2?'W':'R',38+3*k,y+1+j*2,3,2);
    hand(35,25+round(wave(u,6)));
  },'straw');
};
