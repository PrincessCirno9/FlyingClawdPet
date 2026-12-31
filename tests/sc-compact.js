// End-to-end signal and transcript test, no provider process.
const fs = require('fs'), path = require('path'), assert = require('assert').strict;
module.exports = async t => {
  t.set(.5, 'hat0=beanie\r\nlanguage=zh\r\n');
  const cfg = path.join(t.dir, 'cfg'), id = 'compact-demo';
  fs.writeFileSync(path.join(cfg, 'settings.json'), JSON.stringify({autoCompactWindow:200000}));
  const log = path.join(cfg, 'projects', 'p', id+'.jsonl');
  const append = record => fs.appendFileSync(log, JSON.stringify({...record, timestamp:new Date().toISOString()})+'\n');
  const conn = (name,trigger) => t.sig(name,{session_id:id, transcript_path:log, trigger, cwd:'C:\\test\\demo'});
  const marker = (uuid,preTokens,postTokens,precomputed=false) => append({
    type:'system', subtype:'compact_boundary', isSidechain:false, uuid, sessionId:id,
    compactMetadata:{trigger:'auto',preTokens,postTokens,precomputed}
  });
  t.session(id,'压缩演示','busy',.1);
  append({type:'assistant',message:{content:[],model:'claude-test',usage:{input_tokens:180000}}});
  const check=async(label,match,except)=>{
    await t.dump(label);
    const state=fs.readFileSync(path.join(t.dir,'dump.txt'),'utf8').trim().split('\n').pop();
    assert.match(state,match);
    if(except)assert.doesNotMatch(state,except);
    return state;
  };
  await t.go(async()=>{
    await t.wait(6800);
    t.sig('t:near:none');
    await check('90 percent is not an event',/ctx=180000/,/anim=blanket/);
    conn('precompact','manual');await t.wait(2300);
    await check('waiting on manual compact',/anim=blanket.*正在压缩/);
    const {a,b}=require('../drawing/patch/audit.js').A.blanket;
    let previous=-1,wraps=0;
    for(let j=0;j<20&&wraps<2;j++){
      const state=await check('manual sleep '+j,/anim=blanket.*正在压缩/);
      const index=Number(state.match(/anim=blanket\[(\d+)\]/)[1]);
      assert(index>=a&&index<=b,'sleep left the loop before the request completed');
      if(index<previous)wraps++;
      previous=index;
    }
    assert.equal(wraps,2,'the running pet must complete two full loop transitions');
    marker('manual',180000,42000);
    conn('postcompact','manual');await t.wait(1100);
    await check('real measurements after wake',/ctx=42000.*138,000/,/anim=blanket/);
    conn('precompact','auto'); marker('fast',42000,14000,true); conn('postcompact','auto');await t.wait(500);
    await check('precomputed compaction applied on resume',/ctx=14000.*闲置自动压缩.*28,000/,/anim=blanket/);
    conn('precompact','auto');await t.wait(1900);
    await check('blocking auto compact',/anim=blanket.*正在压缩/);
    conn('postcompact','auto');marker('auto',145000,39000);await t.wait(1000);
    await check('post hook before transcript poll',/ctx=39000.*106,000/,/anim=blanket/);
    for(let n=0;n<8;n++){
      conn('precompact','auto');
      marker('burst-'+n,135000,21000+n,true);
      conn('postcompact','auto');
      await t.wait(400+n*23);
      await check('fast pair '+n,new RegExp('ctx='+(21000+n)+'.*闲置自动压缩'),/anim=blanket/);
    }
  });
  assert(!fs.existsSync(path.join(t.dir,'crash.txt')));
};
