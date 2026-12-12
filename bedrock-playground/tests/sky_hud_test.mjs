import { readFileSync } from 'fs';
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
const vidxSrc = src.match(/const vidx = \(([^)]*)\) => ([^\n;]+);/);
if (!vidxSrc) throw new Error('vidx not found');
const GRIDm = src.match(/const GRID = \{ n:32, h:12[^\n]*\n/);
if (!GRIDm) throw new Error('GRID not found');
class Color {
  constructor(h){ this.h = h ?? 0; this.tmp = this.h; }
  copy(c){ this.h = c.h; return this; }
  lerp(c, a){ this.h = this.h + (c.h - this.h) * a; return this; }
}
const clampF = (v,a,b)=>Math.min(b,Math.max(a,v));
const skyFns = [grab('updateSky'), grab('updateSys')].join('\n')
  .replace(/clamp\(/g, 'clampF(')
  .replace('function updateSky', 'globalThis.updateSky = function')
  .replace('function updateSys', 'globalThis.updateSys = function');
const sandbox = `
  const clamp = ${clampF.toString()};
  const clampF = clamp;
  const DAY_LEN = 120; const WORLD_SEED = 1337;
  const SKY = { day:new Color(0x4c7dbb), night:new Color(0x070d1a), dawn:new Color(0xc27447) };
  const SUN = { base:new Color(0xfff2d8), warm:new Color(0xff9a5a) };
  const FLASH = new Color(0xdfe8ff);
  const sun = { position:{ set(){} }, intensity:0, color:new Color(0) };
  const hemi = { intensity:0 };
  const background = new Color(0x0e1a2b);
  const scene = { background, fog: { color: new Color(0) } };
  const GRID = { n:32, h:12 };
  ${vidxSrc[0]}
  const NV = GRID.n*GRID.h*GRID.n;
  const water = new Float32Array(NV), charge = new Float32Array(NV), temp = new Float32Array(NV);
  const plant = new Uint8Array(NV), burn = new Uint8Array(NV);
  for (let i=0;i<500;i++){ water[i]=1; }
  for (let i=0;i<80;i++){ charge[i]=1; }
  temp[7] = 137.4;
  const sys = { set innerHTML(v){ globalThis.__hud = v; }, get innerHTML(){ return globalThis.__hud; } };
  let sysAcc = 1; let wMode = 0; const herd = [];
  ${skyFns}
  globalThis.__S = { sun, scene };
`;
eval(sandbox);
const __S = globalThis.__S;
const assert = (c, m) => { if (!c) throw new Error('FAIL: ' + m); };
let lastDayI = -1, lastNightI = -1, sawDay = false, sawNight = false, sawDawn = false;
for (let s = 0; s < 1200; s++) {
  const dayT = updateSky(s * 100);
  assert(dayT >= 0 && dayT < 1, 'dayT in [0,1)');
  assert(__S.sun.intensity >= 0.25 - 1e-9 && __S.sun.intensity <= 2.25 + 1e-9, 'sun intensity in range');
  if (Math.sin(dayT*Math.PI*2) > 0.9) { sawDay = true; lastDayI = __S.sun.intensity; }
  if (Math.sin(dayT*Math.PI*2) < -0.9) { sawNight = true; lastNightI = __S.sun.intensity; }
  if (Math.abs(Math.sin(dayT*Math.PI*2)) < 0.05) sawDawn = true;
}
assert(sawDay && sawNight && sawDawn, 'day, night and horizon phases all visited');
assert(lastDayI > 2.2 && lastNightI < 0.3, `bright day (${lastDayI.toFixed(2)}) / dark night (${lastNightI.toFixed(2)})`);
assert(skyFns && __S.scene.fog.color.h === __S.scene.background.h, 'fog follows sky');
const day0 = updateSky(0.25 * 120 * 1000);
updateSys(0.5, day0);
assert(globalThis.__hud.includes('روز'), 'noon phase is روز');
assert(globalThis.__hud.includes('12:'), 'noon clock is 12:xx');
assert(globalThis.__hud.includes('500.0'), 'water mass 500.0 in HUD');
assert(globalThis.__hud.includes('80'), 'energized 80 in HUD');
assert(globalThis.__hud.includes('137'), 'max temp 137 in HUD');
updateSys(0.5, updateSky(0.984 * 120 * 1000));
assert(globalThis.__hud.includes('سپیده‌دم'), 'pre-dawn phase is سپیده‌دم');
console.log('SKY_HUD_TEST_OK');
