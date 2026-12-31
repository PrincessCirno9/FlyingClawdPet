// Festive hats stay on their own layer. Coordinates are relative to the pet's feet.
exports.colors = { H:'ffe580', E:'327661', A:'ef6051', F:'9c2f2e', Q:'333663' };

const hat = (half,overlap=1) => ({
  own:1, b:overlap,
  rows:half.map(row => row + [...row].reverse().join(''))
});
exports.hats = {
  // Red court cap, gold wings and a coin with a square hole.
  caishen:hat([
    '.......YY','.......HH','.....FRRR','....FRAYY',
    'YY..RRYHH','yHYYRYHFF','KYKKRYHFF','.KKRRRYHH','..YYYYYYY'
  ]),
  // Forked antlers, soft ears and a holly band.
  reindeer:hat([
    '..y.....','..M..y..','y.M..M..','MMMMMM..',
    '....M...','yy..MM..','MpMM.M..','.MMEEEAA','..EEGGRR'
  ],0),
  // Midnight party fascinator with a pair of little golden bursts.
  newyear:hat([
    '...Y....','..YHY...','...Y..H.','....J..Y',
    '.A..JP.Y','..A..J.Y','...QQQQQ','..QYHYYY','.QQQQQQQ'
  ],0)
};

exports.moves = (add, wave, round) => {
  const clamp = x => Math.min(1,Math.max(0,x));
  const ease = x => { const a=clamp(x);return a*a*(3-2*a); };
  // Only the part above the shelf/box rim is visible, including on the first
  // and last partial frames. The original box() bounds checks stay enabled.
  const reveal = (stamp,x,y,rows,bottom=37) => {
    if(y<bottom)stamp(x,y,rows.slice(0,bottom-y));
  };
  const gold = [
    '.......YYYYYY.......',
    'YY...YYHHHHHHYY...YY',
    'YHY.YHHWWWWHHHHY.YHY',
    '.YHYYHHHHHHHHHHYYHY.',
    '.TYYTTYYYYYYYYTTYYT.',
    '..TYYYYHHHHHHYYYYT..',
    '...TYYYYYYYYYYYYT...',
    '....TTTTTTTTTTTT....'
  ];
  add('ingot',47,95,({crab,hand,stamp,box,star},i,n,e,u)=>{
    // Scoop the gold up with both hands, offer it, and lower it again.
    const reach=ease(e/3), lift=ease((e-1)/7), present=ease((e-8)/3);
    const bob=round(2*(1-lift)-present*.5*(1+wave(u,13)));
    const x=17+round(wave(u,21)*present);
    const y=37-round(11*lift)+Math.min(0,bob);
    crab({bob,left:null,right:null,shut:i===3||i===29||i===n-4,y:lift<.55?1:-1});
    reveal(stamp,x,y,gold);
    const hands=round(25+reach*(Math.min(y+4,32)-25));
    hand(x-2,hands);hand(x+18,hands);
    // A moving glint crosses the convex yellow rim.
    if(present===1) {
      const glint=round(u*1.2)%16;
      if(glint<10)box('W',x+4+glint,y+5,2);
      if(glint<3)star(x+4+glint,y+4,'W');
    }
    // Gold coins rise and spin on opposite sides of the cap.
    for (const [start,sign] of [[8,-1],[13,1],[22,-1],[25,1]]) {
      const p=(u-start)/10;
      if(p<0 || p>=1)continue;
      const cx=27+sign*round(8+12*Math.sin(Math.PI*p)),cy=round(27-18*(4*p*(1-p)));
      const r=round(2*Math.abs(Math.cos(3*Math.PI*p)));
      box('T',cx-r,cy-1,2*r+1,4);
      box('Y',cx-r,cy-1,2*r+1,3);
      if(r) {
        box('H',cx-r+1,cy-2,2*r-1);
        box('Y',cx-r+1,cy+2,2*r-1);
        box('T',cx,cy);
      }
      if(p>.34&&p<.54)star(cx+sign*4,cy-3,'H');
    }
  },'caishen');

  const tree=[
    '......Y......','.....YHY.....','......Y......',
    '.....EEE.....','....ELLEE....','...EYYLEEE...',
    '....ELEEE....','...ELLEARE...','..ELEELLEEE..',
    '...EALELEE...','..ELLELEYYE..','.ELELEELLEEE.',
    'EEEEEEEEEEEEE'
  ];
  const lid=[
    '...YY......YY...',
    '..YHHY....YHHY..',
    '...YYYYHHYYYY...',
    '......YHHY......',
    'AAAAAAYYYYAAAAAA',
    'RRRRRRYYYYRRRRRR',
    'FFFFFFTTTTFFFFFF'
  ];
  const parcel=[
    'ARRRRYYYYRRRRF','ARRRRYYYYRRRRF','ARRRRYYYYRRRRF',
    'ARRRRYYYYRRRRF','ARRRRYYYYRRRRF','ARRRRYYYYRRRRF',
    'ARRRRYYYYRRRRF','ARRRRYYYYRRRRF','FFFFFTTTTFFFFF'
  ];
  add('gift',51,91,({crab,hand,stamp,star,box},i,n,e,u)=>{
    const slide=round(16*(1-ease(e/6)));
    const open=ease((e-9)/6), peek=ease((e-13)/5);
    const top=21+slide-round(14*open);
    crab({x:1,y:open>.55?-1:1,bob:round((1-ease(e/8))*1.5),right:null,
      shut:i===9 || i===23 || i===n-10});
    if(peek>0){
      const y=28-round(tree.length*peek);
      reveal(stamp,39,y,tree,28);
      if(peek===1){
        const t=Math.floor(u*1.1);
        for(let j=0;j<4;j++) {
          const [x0,y0]=[[43,20],[46,22],[43,24],[47,25]][j];
          box((j+t)%3===0?'W':j%2?'A':'H',x0,y0);
        }
        if(t%4<2)star(53,16,'H');
        else star(38,20,'H');
      }
    }
    reveal(stamp,39,28+slide,parcel);
    reveal(stamp,38,top,lid);
    hand(35,round(26+ease(e/3)*(Math.min(32,top+3)-26)));
  },'reindeer');

  add('fireworks',58,86,({crab,hand,box,stamp,star,line},i,n,e,u)=>{
    // Lift two small Roman candles. The last shell arcs above the hat.
    const lift=ease(e/5);
    const shot=(start,from,to,apex,colors,radius)=>{
      const a=u-start;
      if(a<0 || a>=17)return;
      if(a<6) {
        const path=t=>[round(from+(to-from)*ease((t-2)/4)),round(22-(22-apex)*(1-(1-t/6)**2))];
        const [x,y]=path(a),[px,py]=path(Math.max(0,a-1.1));
        line('T',px,py,x,y);box('H',x-1,y,2,2);box('W',x,y);
        return;
      }
      const p=(a-6)/11, r=radius*(1-(1-p)**3);
      if(p<.2)star(to,apex,'W');
      for(let j=0;j<12;j++) {
        if(p>.7+(j%4)*.085)continue;
        const angle=j*Math.PI/6+.13, k=j%2?.78:1;
        const point=d=>[round(to+Math.cos(angle)*d*k),round(apex+Math.sin(angle)*d*k+3*p*p)];
        const [x,y]=point(r);
        if(r>2&&p<.65) {
          const [px,py]=point(r-2);
          line(colors[0],px,py,x,y);
        }
        box(p<.26?'H':colors[1+j%2],x,y);
        if(p>.4&&p<.63&&j%3===1)star(x,y,'W');
      }
    };
    const kick=Math.max(...[5,16,27,36].map(t=>Math.max(0,1-Math.abs(u-t)/1.7)));
    crab({left:null,right:null,bob:round(1-lift+kick),x:u<15?1:u<26?-1:u<36?1:0,
          y:lift>.7?-1:0,shut:i===11||i===22||i===33||i===42});
    for(const side of [-1,1]) {
      const x=27+side*13,y=round(22+15*(1-lift)+kick);
      reveal(stamp,x-2,y,['YYYY','ARRF','ARRF','YYYY','ARRF','ARRF','ARRF','TTTT']);
      const reach=ease(e/2);
      hand(25+side*(10+round(2*reach)),round(25+reach*(Math.min(32,y+4)-25)));
    }
    shot(5,40,45,10,['T','Y','R'],8);
    shot(16,14,10,10,['U','P','V'],8);
    shot(27,40,45,10,['P','A','Y'],8);
    shot(36,14,27,5,['T','Y','A'],5);
  },'newyear');

  // Hand-letter the three gold characters on red silk. Each cell is one
  // actual sprite pixel, independent of installed fonts or the UI language.
  const greeting = [
    '..#......##', '#####.###..', '.#.#..#....', '#####.#....', '......#####',
    '..#...#..#.', '#####.#..#.', '.###..#..#.', '#.#.##...#.', '..#..#...#.',
    '...........',
    '..#........', '.#########.', '#....#.....', '.....#.....', '.########..',
    '.#...#.....', '###########', '.....#.....', '.....#.....',
    '...........',
    '..#..######', '..#......#.', '#####...#..', '.#..#..#...', '.#..#..#...',
    '.#..#######', '.#.#...#...', '..#....#...', '.#.#...#...', '#...#.##...'
  ].map(row=>row.replaceAll('#','H'));
  add('springScroll',55,90,({crab,hand,box,stamp,star},i,n,e,u)=>{
    const reach=ease(e/4), height=round(31*ease((e-6)/9));
    const bottom=37-round(5*reach)-round((wave(u,21)+1)*.5*ease((e-15)/3));
    const top=bottom-height;
    crab({x:1,y:height>14?-1:1,bob:round(2*(1-reach)),shut:i===4||i===23||i===40,right:null});
    if(height>0){
      box('F',38,top+2,15,height);
      box('R',39,top+2,13,height);
      for(const x of [38,52])box('T',x,top+2,1,height);
      stamp(40,top+2,greeting.slice(0,height));
    }
    // Twin lacquered rollers cap the text as the top one rises.
    for(const y of [bottom+2,top])reveal(stamp,37,y,['TYYYYYYYYYYYYYYYT','MZTTTTTTTTTTTTTZM']);
    if(height===31){
      if(Math.floor(u/3)%2)star(36,8,'H');else star(53,17,'Y');
      box('H',45,bottom+4,1,1);
    }
    hand(35,round(25+reach*(6-height*.37)));
  },'caishen');

  // The last visible packet is also the source for the independent flight
  // sprite. Keep the complete seal and flap clear of the hand at release.
  const packet=[
    'FAAAAAAAAF','ARAAAAAARF','ARRAAAARRF','ARRRAARRRF',
    'ARRYYYYRRF','ARYYHHYYRF','ARYHTTHYRF','ARYHTTHYRF',
    'ARYYHHYYRF','ARRYYYYRRF','ARRRRRRRRF','ARRRRRRRRF',
    'ARRRRRRRRF','FFFFFFFFFF'
  ];
  add('redPacket',42,88,({crab,hand,stamp},i,n,e,u)=>{
    const scoop=ease(u/4), lift=ease((u-3)/6), wind=ease((u-11)/3), toss=ease((u-14)/2);
    const down=ease((u-17)/6);
    const px=36-round(lift+wind-5*toss), py=37-round(15*lift-2*wind+10*toss);
    const hop=round(2*Math.max(0,1-Math.abs(u-16)/2));
    crab({x:u<30?1:0,y:u<6?1:u<23?-1:0,right:null,hop,
      bob:round(2*(scoop-lift)+wind-toss),shut:i===3||i===13||i===29});
    if(u<=16)reveal(stamp,px,py,packet);
    hand(u<16?35-round(2*lift-2*toss):35,round(25+6*scoop-3*lift+2*wind-10*toss+5*down));
  },'caishen');
};
