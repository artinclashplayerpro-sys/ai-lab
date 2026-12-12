import { readFileSync } from 'fs';
import { createHash as ch } from 'crypto';
const src = readFileSync(new URL('../play.html', import.meta.url),'utf8');
const grab = (name) => {
  const start = src.indexOf('function ' + name + '(');
  if (start < 0) throw new Error('not found: ' + name);
  let depth = 0, j = src.indexOf('{', start);
  for (; j < src.length; j++) {
    const c = src[j];
    if (c === '{') depth++;
    else if (c === '}') { depth--; if (!depth) break; }
  }
  return src.slice(start, j + 1);
};
const vidxLine = src.match(/const vidx = [^\n;]+;/)[0];
const GRIDLine = src.match(/const GRID = \{ n:32[^\n]+\n/)[0];
const slotHashLine = src.match(/const slotHash = \(s, k\) => \{[\s\S]*?\n\};/)[0];
const FLORALine = src.match(/const FLORA = \{[^;]+;/)[0];
const surfaceLine = src.match(/const surfaceY=new Int8Array[^\n]*\n/)[0];

const body = [slotHashLine, grab('tickWeather')].join('\n')
  .replace('function tickWeather', 'globalThis.tickWeather = function');
const mk = () => eval(`
  ${GRIDLine}
  ${vidxLine}
  ${FLORALine}
  ${surfaceLine}
  const NV = GRID.n*GRID.h*GRID.n;
  const solid = new Uint8Array(NV), water = new Float32Array(NV), charge = new Float32Array(NV);
  const plant = new Uint8Array(NV), burn = new Uint8Array(NV);
  for (let x=0;x<GRID.n;x++) for (let z=0;z<GRID.n;z++) solid[x + 0*GRID.n + z*GRID.n*GRID.h] = 1;
  for (let x=0;x<GRID.n;x++) for (let z=0;z<GRID.n;z++) surfaceY[z*GRID.n+x] = 0;
  let elTicks = 0, wMode = 0, flashT = 0;
  const WORLD_SEED=1337;
  const bolts = [];
  const publishElectrified = (x,y,z,volt) => bolts.push({x,y,z,volt});
  const rumble = () => {};
  const sfx = { thunder(){}, zap(){}, splash(){}, thud(){} };
  ${body}
  globalThis.__state = { GRID, NV, solid, water, charge, bolts,
    get wMode(){ return wMode; }, get flashT(){ return flashT; },
    get elTicks(){ return elTicks; }, bump(){ elTicks++; }, tickWeather };
`);
mk();
const S = globalThis.__state;
const mass = () => { let m=0; for (let i=0;i<S.NV;i++) m+=S.water[i]; return m; };
const assert = (c, m) => { if (!c) throw new Error('FAIL: ' + m); };

let stormTicks = 0, rainTicks = 0, injected = 0;
for (let t = 0; t < 6000; t++) {
  S.bump();
  const before = mass();
  S.tickWeather();
  const d = mass() - before;
  injected += d;
  if (S.wMode === 2) stormTicks++;
  else if (S.wMode === 1) rainTicks++;
  for (let i = 0; i < S.NV; i++) assert(S.water[i] <= 0.9900001, 'voxel capacity respected');
  for (const b of S.bolts) { const wv=S.water[b.x + b.y*S.GRID.n + b.z*S.GRID.n*S.GRID.h]; assert(wv > 0.05, 'bolt only strikes water'); }
}
assert(stormTicks > 0 && rainTicks > 0, `both rain (${rainTicks}) and storm (${stormTicks}) slots occur in 30 slots`);
assert(S.bolts.length > 0, 'storms produced sky bolts: ' + S.bolts.length);
console.log(`injected=${injected.toFixed(2)} bolts=${S.bolts.length} rainSlots=${rainTicks} stormSlots=${stormTicks}`);

mk();
const S2 = globalThis.__state;
for (let t = 0; t < 6000; t++) { S2.bump(); S2.tickWeather(); }
const h1 = ch('sha1').update(Buffer.from(S.water.buffer)).digest('hex');
const h2 = ch('sha1').update(Buffer.from(S2.water.buffer)).digest('hex');
assert(h1 === h2, 'bit-identical replay');
assert(S2.bolts.length === S.bolts.length, 'same bolt count on replay');
console.log('WEATHER_TEST_OK');
