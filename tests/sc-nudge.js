module.exports=async t=>{t.set(0.5);const a=t.session('aaa','修登录报错','busy'),b=t.session('bbb','写周报','busy',2);await t.go(async()=>{t.sig('t:front:');await t.wait(7500);await t.dump('both busy, Claude not in front');
 a.add('assistant',[{type:'text',text:'改好了，登录正常了。'}]);await t.wait(400);a.save('idle');await t.wait(5200);await t.dump('A went idle, no done signal at all');
 await t.wait(9500);await t.dump('12 s later: still asking you to look');await t.wait(5000);await t.dump('and later');
 t.sig('t:front:写周报 — Claude');await t.wait(700);await t.dump('you look at ANOTHER session: must keep asking');
 t.sig('t:front:修登录报错 — Claude');await t.wait(700);await t.dump('you open that session');await t.wait(2600);await t.dump('and it is quiet');
 b.add('assistant',[{type:'text',text:'周报写好了。'}]);t.sig('t:front:写周报 — Claude');await t.wait(500);t.sig('done',{session_id:'bbb'});b.save('idle');await t.wait(1200);await t.dump('B done while you are watching it');await t.wait(11500);await t.dump('B: no reminder afterwards');
 t.sig('t:front:');a.save('busy');await t.wait(2600);t.sig('done',{session_id:'aaa'});a.save('idle');await t.wait(12500);await t.dump('A done again, unseen');t.sig('t:click:aaa');await t.wait(700);await t.dump('single click: jumps');await t.wait(3000);await t.dump('window never switched: says so')})};
