// Two isolated parents deliberately share a child id. Optional full wall-clock run.
const assert = require('assert').strict;
const fs = require('fs');
const path = require('path');

module.exports = async t => {
  t.set(.48,'hat0=beanie\r\nhat1=bow\r\n');
  for(const id of ['book','music']) t.session(id,'Demo '+id,'busy',.2);
  const read=()=>fs.readFileSync(path.join(t.dir,'dump.txt'),'utf8');
  function send(action,id,child){
    const result=t.sig('agent-'+action,{session_id:id, agent_id:child,
      cwd:'C:\\demo\\'+id, prompt:'private note', last_assistant_message:'private response'});
    assert.equal(result.status,0);
  }
  await t.go(async()=>{
    await t.wait(5000);
    send('stop','book','unseen');
    send('start','book','');
    send('start','book','kit');
    send('start','book','kit');
    send('start','music','kit');
    send('start','book','cloud');
    await t.wait(1200);
    await t.dump('two independent parents, three children');
    assert.equal((read().match(/mini \+/g)||[]).length,3);
    assert.match(read(),/mini \+ #0 · kit/);
    assert.match(read(),/mini \+ #1 · kit/);
    assert.doesNotMatch(read(),/unseen|private note|private response/);
    send('stop','book','kit');
    send('stop','book','kit');
    send('stop','book','cloud');
    await t.wait(900);
    await t.dump('two resting');
    assert.equal((read().match(/mini resting/g)||[]).length,2);
    send('start','book','kit');
    await t.wait(700);
    if(process.env.CLAWD_WAIT_AGENTS==='1'){
      await t.wait(294000);
      await t.dump('before the five-minute timeout');
      assert.doesNotMatch(read(),/mini returns|mini -/);
      await t.wait(7000);
      await t.dump('only the child without a restart has left');
      assert.match(read(),/mini returns to #\d · cloud/);
      assert.match(read(),/mini - #\d · cloud/);
      assert.doesNotMatch(read(),/mini - #\d · kit/);
    }
    send('stop','book','kit');
    await t.wait(900);
    assert.equal((read().match(/mini \+/g)||[]).length,3);
    assert.equal((read().match(/mini resting/g)||[]).length,3);
  });
  assert(!fs.existsSync(path.join(t.dir,'crash.txt')));
};
