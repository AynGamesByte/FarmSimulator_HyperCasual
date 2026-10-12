const fs = require('fs');
const vm = require('vm');
const assert = require('node:assert/strict');
const context = vm.createContext({window: {}, console: {log(){}, warn(){}}});
vm.runInContext(fs.readFileSync('Assets/Plugins/GamePush/JS/_gpUnity.jspre', 'utf8'), context);
const checks = [];
for (const [input, expected] of [[30,30],["30",30],[15,15],["15",15],[0,30],[-1,30],["invalid",30],[undefined,30]]) {
    context.testValue = input;
    const result = vm.runInContext('(function(){ const bridge = Object.create(GamePushUnityInner.prototype); bridge.gp = {variables: {has(key){return testValue !== undefined;},get(key){return testValue;}}}; return [bridge.VariablesHas("autosave_interval_seconds"), bridge.VariablesGet("autosave_interval_seconds")]; })()', context);
    // GetInt returns an i32 across the native bridge. This simulates that coercion only.
    const seconds = result[1] | 0;
    const interval = result[0] === "true" && seconds > 0 ? seconds : 30;
    assert.equal(interval, expected);
    checks.push('PASS: installed Variables bridge: input=' + String(input) + ', interval=' + interval);
}
fs.writeFileSync('tmp/autosave-variable-bridge-validation.txt', checks.join('\n'));
console.log(checks.join('\n'));
