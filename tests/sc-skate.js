module.exports=async t=>{t.set(0.12);await t.go(async()=>{t.sig('t:front:');await t.wait(6200);t.sig('t:act:skate');for(let i=0;i<9;i++){await t.wait(900);await t.dump('skate '+i)}})};
