// Only the two isolated synthetic sessions participate.
const assert = require('assert').strict;
const fs = require('fs'),path = require('path');
module.exports = async t => {
  t.set(.6,'hat0=caishen\r\nhat1=beanie\r\n');
  t.session('holiday-a','A','idle',2);
  t.session('holiday-b','B','idle',3);
  const log=()=>fs.readFileSync(path.join(t.dir,'dump.txt'),'utf8');
  await t.go(async()=>{
    await t.wait(9800);
    t.sig('t:near:none');
    t.sig('t:act:springScroll:0');
    await t.wait(1730);
    await t.dump('unrolled scroll');
    assert.match(log(),/#0 .*hat=caishen .*anim=springScroll/);
    await t.wait(3410);
    t.sig('t:act:redPacket:0');
    await t.wait(1950);
    await t.dump('giving an envelope');
    await t.wait(2250);
    await t.dump('after opening');
    assert.match(log(),/gift #0 -> #1/);
    assert.match(log(),/red packet in flight/);
    assert.equal((log().match(/red packet opened by #1/g)||[]).length,1);
    assert.doesNotMatch(log(),/launches a letter|gets a letter|whispers to/);
  });
  assert(!fs.existsSync(path.join(t.dir,'crash.txt')));
};
