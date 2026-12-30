module.exports=async t=>{t.set(0.12,'hat0=none\r\n');await t.go(async()=>{await t.wait(6200);
 t.sig('t:act:race');for(let i=0;i<9;i++){await t.wait(900);await t.dump('race '+i)}await t.wait(1500);await t.dump('race over');
 t.sig('t:act:sweep');await t.wait(2200);await t.dump('sweep a');await t.wait(1500);await t.dump('sweep b');await t.wait(4500);
 t.sig('t:lurk');for(let i=0;i<6;i++){await t.wait(2300);await t.dump('peek '+i)}})};
