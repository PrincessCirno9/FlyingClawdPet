// stands in for a claude process inside a terminal; it only sleeps. args: pid file, window title
require('fs').writeFileSync(process.argv[2],String(process.pid));process.title=process.argv[3];setTimeout(()=>{},42000);
