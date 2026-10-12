const fs = require('fs');
const vm = require('vm');
const assert = require('node:assert/strict');
const context = vm.createContext({window: {}, console: {log(){}, warn(){}}});
vm.runInContext(fs.readFileSync('Assets/Plugins/GamePush/JS/_gpUnity.jspre', 'utf8'), context);
const checks = [];
for (const [backend,chat] of [[true,true],[false,false],[true,false],[false,true],[undefined,undefined]]) {
    context.testPlatform = {isBackendAllowed: backend, isChatAvailable: chat};
    const values = vm.runInContext('(function(){ const bridge = Object.create(GamePushUnityInner.prototype); bridge.gp = {platform: testPlatform}; return [bridge.CustomGetValue("gp.platform.isBackendAllowed"), bridge.CustomGetValue("gp.platform.isChatAvailable")]; })()', context);
    assert.equal(values[0], String(backend));
    assert.equal(values[1], String(chat));
    checks.push('PASS: installed CustomGetValue: backend=' + values[0] + ', chat=' + values[1]);
}
fs.writeFileSync('tmp/backend-sdk-bridge-validation.txt', checks.join('\n'));
console.log(checks.join('\n'));
