module.exports=async t=>{t.set(0.75);const names=['a1','b2','c3','d4','e5'];names.forEach((n,i)=>t.session(n+n,'会话'+n,'idle',5+i));await t.go(async()=>{await t.wait(8200);await t.dump('five sessions, hats');
 const click=async()=>{t.sig('t:poke');await t.wait(60);t.sig('t:unpoke')};
 t.sig('t:poke');await t.wait(300);t.sig('t:shot:1');await t.wait(300);t.sig('t:unpoke');await t.wait(260);t.sig('t:shot:2');await t.wait(300);await t.dump('one click');await t.wait(2600);
 t.sig('t:multi:2');await t.wait(500);await t.dump('double click: jumps');await t.wait(2600);
 t.sig('t:multi:4');await t.wait(400);t.sig('t:shot:3');await t.dump('four quick clicks');await t.wait(2600);
 t.sig('t:multi:6');await t.wait(700);await t.dump('six quick clicks');await t.wait(3500);
 t.sig('t:act:snooze');await t.wait(1800);t.sig('t:multi:1');await t.wait(500);await t.dump('woken up');await t.wait(2500);
 t.sig('t:act:flower');await t.wait(7600);await t.dump('flower done')})};
