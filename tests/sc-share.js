// Exercise the actual executable with two private, idle stand-in sessions.
const assert = require('assert').strict;
const fs = require('fs');
const path = require('path');

module.exports = async t => {
  t.set(.55,'hat0=beanie\r\nhat1=bow\r\n');
  t.session('lesson1','Player A','idle',2);
  t.session('lesson2','Player B','idle',3);
  const read = () => fs.readFileSync(path.join(t.dir,'dump.txt'),'utf8');
  await t.go(async()=>{
    await t.wait(9700);
    t.sig('t:near:none');
    await t.dump('two crabs before the first performance');
    const start=read().match(/#1 x=(-?\d+) .*?home=True/);
    assert(start,'the second pet did not land');
    t.sig('t:act:piano:0');
    await t.wait(4700);
    t.sig('t:props');
    await t.dump('one unattended piano');
    assert.match(read(),/things standing around: 1,/);
    t.sig('t:act:piano:1');
    await t.wait(250);
    await t.dump('walking over');
    await t.wait(1850);
    await t.dump('using it');
    const end=read().match(/#1 reuses piano at (-?\d+)/);
    assert(end && Math.abs(Number(end[1])-Number(start[1]))>10,'no walk to existing piano');
    assert.match(read(),/#1 x=.*?anim=piano/);
    await t.wait(3700);
    t.sig('t:props');await t.dump('same piano put back');
    assert.equal((read().match(/things standing around: 1,/g)||[]).length,2);
    assert.doesNotMatch(read(),/things standing around: [02-9],/);
    if(process.env.CLAWD_WAIT_PROP==='1'){
      await t.wait(71500);t.sig('t:props');await t.dump('still present after 71 seconds');
      assert.equal((read().match(/things standing around: 1,/g)||[]).length,3);
      await t.wait(10000);t.sig('t:props');await t.dump('idle lifetime elapsed');
      assert.match(read(),/things standing around: 0,/);
    }
  });
  assert(!fs.existsSync(path.join(t.dir,'crash.txt')));
};
