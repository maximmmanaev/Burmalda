const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');

const source = fs.readFileSync(path.join(__dirname, '../Assets/Plugins/WebGL/YandexGames.jslib'), 'utf8');
const flush = () => new Promise(resolve => setImmediate(resolve));

function createBridge() {
  const messages = [];
  const timers = [];
  const library = {};
  let script;
  const context = {
    LibraryManager: { library },
    mergeInto: (target, methods) => Object.assign(target, methods),
    UTF8ToString: value => value,
    Module: { SendMessage: (...args) => messages.push(args) },
    document: { createElement: () => ({}), head: { appendChild: value => { script = value; } } },
    console,
    setTimeout: fn => { timers.push(fn); return fn; },
    clearTimeout: fn => { const i = timers.indexOf(fn); if (i >= 0) timers.splice(i, 1); },
    Promise,
  };
  context.window = context;
  vm.runInNewContext(source, context, { filename: 'YandexGames.jslib' });
  return { context, library, messages, timers, get script() { return script; } };
}

function sdk(player) {
  return { init: () => Promise.resolve({ getPlayer: () => Promise.resolve(player), on() {}, environment: { i18n: { lang: 'ru' } } }) };
}

test('cloud read waits for a delayed sdk.js and uses the same SDK initialization', async () => {
  const b = createBridge();
  b.library.YG_Init('Platform');
  b.library.YG_LoadSave('Save');
  await flush();
  assert.equal(b.messages.some(m => m[1] === 'OnCloudLoadFailed'), false);
  let inits = 0;
  const api = sdk({ getData: () => Promise.resolve({ save: 'saved-progress' }) });
  b.context.YaGames = { init: () => { inits++; return api.init(); } };
  b.script.onload();
  await flush();
  assert.equal(inits, 1);
  assert.deepEqual(b.messages.filter(m => m[1] === 'OnCloudLoaded'), [['Save', 'OnCloudLoaded', 'saved-progress']]);
});

test('a missing cloud save permits subsequent writes', async () => {
  const b = createBridge();
  let written;
  b.context.YaGames = sdk({
    getData: () => Promise.resolve({}),
    setData: data => { written = data.save; return Promise.resolve(); },
  });
  b.library.YG_Init('Platform');
  b.library.YG_LoadSave('Save');
  await flush();
  assert.deepEqual(b.messages.filter(m => m[1] === 'OnCloudLoaded'), [['Save', 'OnCloudLoaded', '']]);
  b.library.YG_WriteSave('Save', 'new-progress');
  await flush();
  assert.equal(written, 'new-progress');
  assert.deepEqual(b.messages.filter(m => m[1] === 'OnCloudWritten'), [['Save', 'OnCloudWritten', '1']]);
});

test('a hanging cloud read falls back once and never writes to the unknown cloud', async () => {
  const b = createBridge();
  let finishRead;
  let writes = 0;
  const player = {
    getData: () => new Promise(resolve => { finishRead = resolve; }),
    setData: () => { writes++; return Promise.resolve(); },
  };
  b.context.YaGames = sdk(player);
  b.library.YG_Init('Platform');
  b.library.YG_LoadSave('Save');
  await flush();
  assert.equal(b.timers.length, 1);
  b.timers[0]();
  await flush();
  assert.equal(b.messages.filter(m => m[1] === 'OnCloudLoadFailed').length, 1);
  finishRead({ save: 'late-cloud-progress' });
  await flush();
  assert.equal(b.messages.filter(m => m[1] === 'OnCloudLoaded').length, 0);
  b.library.YG_WriteSave('Save', 'new-local-progress');
  await flush();
  assert.equal(writes, 0);
  assert.deepEqual(b.messages.filter(m => m[1] === 'OnCloudWritten'), [['Save', 'OnCloudWritten', '0']]);
});

test('a rejected cloud read does not overwrite unknown server progress', async () => {
  const b = createBridge();
  let writes = 0;
  b.context.YaGames = sdk({
    getData: () => Promise.reject(new Error('offline')),
    setData: () => { writes++; return Promise.resolve(); },
  });
  b.library.YG_Init('Platform');
  b.library.YG_LoadSave('Save');
  await flush();
  assert.equal(b.messages.filter(m => m[1] === 'OnCloudLoadFailed').length, 1);
  assert.equal(b.timers.length, 0);
  b.library.YG_WriteSave('Save', 'local-progress');
  await flush();
  assert.equal(writes, 0);
  assert.deepEqual(b.messages.filter(m => m[1] === 'OnCloudWritten'), [['Save', 'OnCloudWritten', '0']]);
});

test('sdk.js failure reports initialization and cloud failure once', async () => {
  const b = createBridge();
  b.library.YG_Init('Platform');
  b.library.YG_LoadSave('Save');
  b.script.onerror();
  await flush();
  assert.equal(b.messages.filter(m => m[1] === 'OnSdkFailed').length, 1);
  assert.equal(b.messages.filter(m => m[1] === 'OnCloudLoadFailed').length, 1);
  assert.equal(b.timers.length, 0);
});
