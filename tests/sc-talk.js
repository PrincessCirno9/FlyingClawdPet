module.exports=async t=>{t.set(0.45);const a=t.session('aaa','修登录报错','busy'),b=t.session('bbb','写周报','idle',12);await t.go(async()=>{await t.wait(6800);await t.dump('two sessions');
 a.add('assistant',[{type:'tool_use',id:'p1',name:'mcp__ccd_turn__update_plan',input:{items:[{content:'找到报错的地方',status:'completed'},{content:'改登录校验',status:'in_progress'},{content:'跑测试',status:'pending'}]}}]);await t.wait(900);await t.dump('plan step');
 await t.wait(2500);a.add('assistant',[{type:'text',text:'找到了：**登录校验**把空格也算进密码了。我现在改 `auth.ts`。'}]);await t.wait(900);await t.dump('says something');
 a.add('assistant',[{type:'tool_use',id:'e1',name:'Edit',input:{file_path:'C:/w/auth.ts'}}]);await t.wait(7600);await t.dump('editing');
 a.add('user',[{type:'tool_result',tool_use_id:'e1',content:'ok'}]);a.add('assistant',[{type:'tool_use',id:'p2',name:'mcp__ccd_turn__update_plan',input:{advance:true}},{type:'tool_use',id:'b1',name:'Bash',input:{command:'npm test',description:'跑登录相关的测试'}}]);await t.wait(900);await t.dump('next step');
 a.add('user',[{type:'tool_result',tool_use_id:'b1',content:'ok'}]);a.add('assistant',[{type:'text',text:'修好了，12 个测试全部通过。\n\n- 细节一'}]);await t.wait(300);t.sig('done',{session_id:'aaa'});a.save('idle');await t.wait(1500);await t.dump('done');
 t.sig('t:poke');await t.wait(80);t.sig('t:unpoke');await t.wait(500);await t.dump('one click while it says done: jumps');
 b.close();await t.wait(3500);await t.dump('second session closed')})};
