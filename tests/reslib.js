const fs=require('fs'),path=require('path');module.exports=(id,home)=>async t=>{t.set(home);const cfg=path.join(t.dir,'cfg'),work=path.join(t.dir,'我的 项目;a');fs.mkdirSync(work,{recursive:true});fs.copyFileSync(path.join(__dirname,'tools','FakeClaude.exe'),path.join(t.dir,'FakeClaude.exe'));fs.writeFileSync(path.join(t.dir,'cfgdir.txt'),cfg);const now=Date.now();
 const line=x=>JSON.stringify(x);const log=(i,min,entry)=>fs.writeFileSync(path.join(cfg,'projects','p',i+'.jsonl'),[{type:'ai-title',aiTitle:'重构登录页',sessionId:i},{type:'user',isSidechain:false,entrypoint:entry,cwd:work,timestamp:new Date(now-min*6e4-9e3).toISOString(),message:{role:'user',content:'hi'}},{type:'assistant',isSidechain:false,entrypoint:entry,cwd:work,timestamp:new Date(now-min*6e4).toISOString(),message:{model:'claude-opus-5-6',usage:{input_tokens:5,cache_creation_input_tokens:900,cache_read_input_tokens:152000,cache_creation:{ephemeral_1h_input_tokens:900}},content:[{type:'text',text:'改好了。'}]}}].map(line).join('\n')+'\n');
 log(id,4,'cli');log('99999999-old-cli-session',75,'cli');log('88888888-headless-run',3,'sdk-cli');log('77777777-desktop-one',3,'claude-desktop');
 await t.go(async()=>{
   // The main pet clears stale signals on startup. Hover after discovery and landing.
   await t.wait(8600); t.sig('t:front:'); t.sig('t:near:'+id); await t.wait(900);
   await t.dump('window already closed when the pet starts'); t.sig('t:keep:'+id);
   t.note('double click'); t.sig('t:dbl:'+id); await t.wait(4200);
   t.sig('t:near:none'); t.sig('t:near:'+id); await t.wait(500); await t.dump('running again');
   await t.wait(6500); await t.dump('that window was closed again'); t.sig('t:menu'); await t.wait(400);
 });
 const started=fs.readFileSync(path.join(t.dir,'started.txt'),'utf8').trim();
 const states=fs.readFileSync(path.join(t.dir,'dump.txt'),'utf8').split(/\r?\n/).filter(x=>x.includes('sessions='));
 const waiting=x=>/窗口关了|Terminal closed/.test(x);
 if (started!=='--resume '+id+' | folder '+work || states.length!==3 ||
     !states.every(x=>x.includes('sessions=1')&&x.includes('leaving=False')) ||
     !waiting(states[0])||waiting(states[1])||!waiting(states[2])||fs.existsSync(path.join(t.dir,'crash.txt')))
   throw new Error('Unexpected CLI resume sequence');
 console.log('PASS closed → resumed → closed: '+started);
};
