// Run with Node.js: node StorageNetwork.Tests/VerifyEditorLocalization.cjs
const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert/strict');
const html = fs.readFileSync(path.join(__dirname, '../StorageNetwork/WebEditor/logic-diy-editor.html'), 'utf8');
const js = html.match(/<script>([\s\S]*?)<\/script>/)[1];
new vm.Script(js);
const context = vm.createContext({});
const dictionaries = js.slice(js.indexOf('const uiText ='), js.indexOf('function createNodeDOM('));
vm.runInContext('let currentLanguage = "pt";\n' + dictionaries, context);
function loadFunction(name) {
    const match = js.match(new RegExp('^function ' + name + '\\([^]*?^}', 'm'));
    assert.ok(match, 'Missing function: ' + name);
    vm.runInContext(match[0], context);
}
function evaluate(code) { return vm.runInContext(code, context); }
for (const name of ['t', 'getNodeText']) loadFunction(name);
const metadata = js.match(/^const nodeMeta = [^]*?^};/m);
assert.ok(metadata, 'Missing node metadata');
vm.runInContext(metadata[0], context);
evaluate(`var _inputLabelsZh = {}, _outputLabelsZh = {};
    Object.keys(nodeMeta).forEach(type => {
        if (nodeMeta[type].inputLabels) _inputLabelsZh[type] = [...nodeMeta[type].inputLabels];
        if (nodeMeta[type].outputLabels) _outputLabelsZh[type] = [...nodeMeta[type].outputLabels];
    });`);
for (const name of ['applyNodeTranslations', 'getDocGroups']) loadFunction(name);
const bindings = 'JSON.stringify(Object.fromEntries(Object.entries(nodeMeta).map(([key, value]) => [key, {module:value.module, inputs:value.inputs, outputs:value.outputs, field:value.card?.field, onAdd:value.card?.onAdd, onRemove:value.card?.onRemove}])))';
const originalBindings = evaluate(bindings);
evaluate('applyNodeTranslations()');
assert.equal(evaluate('t("save")'), 'Salvar no Jogo');
assert.equal(evaluate('t("connected")'), 'Conectado ao jogo');
assert.equal(evaluate('nodeMeta.material.title'), 'Fonte de Material');
assert.equal(evaluate('nodeMeta.output.title'), 'Saída');
assert.equal(evaluate('nodeMeta.output.card.ports[0].label'), 'Porta0');
assert.equal(evaluate('nodeMeta.sequence.inputLabels[0]'), 'Avançar');
assert.equal(evaluate('getDocGroups()[0].title'), 'Atalhos e Área do Circuito');
evaluate('currentLanguage = "en"; applyNodeTranslations()');
assert.equal(evaluate('t("save")'), 'Save to Game');
assert.equal(evaluate('nodeMeta.material.title'), 'Material Source');
assert.equal(evaluate('nodeMeta.output.card.ports[0].label'), 'Port0');
evaluate('currentLanguage = "zh"; applyNodeTranslations()');
assert.equal(evaluate('t("save")'), '保存到游戏');
assert.equal(evaluate(bindings), originalBindings);
const initialLanguage = js.match(/^let currentLanguage = (.*);$/m)[1];
for (const [browser, saved, expected] of [
    ['pt-BR', null, 'pt'], ['pt-PT', null, 'pt'], ['zh-CN', null, 'zh'],
    ['en-US', null, 'en'], ['de-DE', null, 'en'], ['pt-BR', 'en', 'en'], ['en-US', 'zh', 'zh']
]) {
    assert.equal(vm.runInNewContext(initialLanguage, {
        navigator: { language: browser }, localStorage: { getItem: () => saved }, LANG_STORAGE_KEY: 'test'
    }), expected);
}
console.log('Editor localization passed: Portuguese rendering, EN/ZH switching, saved preferences, browser locale and graph bindings.');
