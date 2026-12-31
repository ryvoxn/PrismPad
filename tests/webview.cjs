const fs = require('node:fs')
const vm = require('node:vm')
const assert = require('node:assert/strict')
const script = fs.readFileSync('Android/app/src/main/assets/Inputs.html','utf8').split('<script>')[1].split('</script>')[0]
const canvas = new Proxy({}, {get: () => () => {}})
const document = {
  hidden:false, hasFocus:()=>true,
  querySelector:()=>({getContext:()=>canvas}), querySelectorAll:()=>[],
  addEventListener:(name,handler)=>{document[name]=handler}
}
const context = vm.createContext({document, Path2D:class {}, requestAnimationFrame(){},
  navigator:{getGamepads:()=>{throw Error('stale browser fallback')}}})
const run = src=>vm.runInContext(src,context)
run(script)
run("receivePad(1,{buttons:[1],axes:[1]});frame(10)")
assert.ok(run('pad && connected'))
run("receivePad(2,{buttons:[1],axes:[0]});frame(20)")
assert.ok(run('pad && owner===2 && stick[0]===0'))
run("press('A',true);mouse(1,2,1,0);onblur();frame(30)")
assert.ok(run('!keys.size&&!mb&&!dx&&!dy&&!wheel&&!pad&&!connected&&!prev.length&&!stick.length&&nativePad===null'))
document.hidden=true
document.visibilitychange()
run("receivePad(1,{buttons:[1],axes:[1]});frame(40)")
assert.ok(run('!pad && owner===null'))
console.log('WebView state and blur passed')
