module.exports=async t=>{t.set(0.72);const n=['方案','施工','验收','周报','杂活'].map((x,i)=>t.session('m'+i+i+i,x,i<2?'busy':'idle',1+i));await t.go(async()=>{t.sig('t:front:');t.sig('t:near:none');await t.wait(8600);await t.dump('five sessions');
 const say=(from,to,text)=>n[from].add('assistant',[{type:'tool_use',id:'s'+Math.random(),name:'SendMessage',input:{to,summary:text,message:text}}]);
 t.sig('t:go');say(0,'local_m111-0000-1111','数值改好了，可以开工');await t.wait(2600);await t.dump('0 -> 1 walks over');await t.wait(2200);await t.dump('whispering');await t.wait(6500);await t.dump('back home');
 t.sig('t:phone');say(1,'验收','施工完成，来验收');await t.wait(2300);await t.dump('1 -> 2 by phone');await t.wait(1700);await t.dump('letter arrives');await t.wait(4000);
 say(0,'local_nobody-0000','没有小螃蟹的会话');await t.wait(2600);await t.dump('0 -> a session without a pet');await t.wait(2500);
 n[4].add('user',[{type:'text',text:'<cross-session-message from="local_x" from-name="别处的会话">你好</cross-session-message>'}]);await t.wait(2200);await t.dump('letter from outside to 4');
 n[2].add('user',[{type:'text',text:'<cross-session-message from="local_m111-0000-1111" from-name="施工">来验收</cross-session-message>'}]);await t.wait(1500);t.note('(the same letter must not arrive twice)');say(0,'aa61ca88cd8f782be','给小帮手的，不送信');await t.wait(1200);await t.dump('end')})};
