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
const ELELine  = src.match(/const ELE = \{[^;]+;/)[0];
const FLORALine = src.match(/const FLORA = \{[^;]+;/)[0];
const slotHashLine = src.match(/const slotHash = \(s, k\) => \{[\s\S]*?\n\};/)[0];

const mk = () => eval(`
  ${GRIDLine}
  ${vidxLine}
  ${ELELine}
  ${FLORALine}
  ${slotHashLine}
  const NV = GRID.n*GRID.h*GRID.n;
  const solid=new Uint8Array(NV), water=new Float32Array(NV), charge=new Float32Array(NV);
  const temp=new Float32Array(NV), tempNext=new Float32Array(NV);
  const plant=new Uint8Array(NV), burn=new Uint8Array(NV), burnAge=new Uint8Array(NV);
  const surfaceY=new Int8Array(GRID.n*GRID.n);
  for (let x=0;x<GRID.n;x++) for (let z=0;z<GRID.n;z++){ solid[vidx(x,0,z)]=1; surfaceY[z*GRID.n+x]=0; }
  let elTicks=0, wMode=0, flashT=0;
  const WORLD_SEED=1337;
  const bolts=[];
  const publishElectrified=(x,y,z,volt)=>bolts.push({x,y,z,volt});
  const rumble=()=>{}; const sfx={thunder(){},zap(){},splash(){},thud(){}};
  ${grab('tickFlora').replace('function tickFlora','globalThis.tickFlora=function')}
  globalThis.__S={GRID,NV,solid,water,charge,temp,plant,burn,burnAge,surfaceY,
    get wMode(){return wMode;}, set wMode(v){wMode=v;},
    bump(){elTicks++;}, tickFlora};
`);
const assert = (c, m) => { if (!c) throw new Error('FAIL: ' + m); };
const at=(S,x,y,z)=>S.vidx? S.vidx(x,y,z) : x + y*S.GRID.n + z*S.GRID.n*S.GRID.h;

// 1) growth under rain
mk(); let S=globalThis.__S;
S.wMode=1;
for (let t=0;t<400;t++){ S.bump(); S.tickFlora(); }
let grown=0, maxStage=0;
for (let i=0;i<S.NV;i++) if (S.plant[i]){ grown++; maxStage=Math.max(maxStage,S.plant[i]); }
assert(grown>20, `rain grows flora (${grown})`);
assert(maxStage<=3, 'stage cap 3');
console.log(`grown=${grown} maxStage=${maxStage}`);

// 2) ignition + lateral spread on dry grass, then burnout
mk(); S=globalThis.__S;
const Y=1, idx=(x,z)=>x + Y*S.GRID.n + z*S.GRID.n*S.GRID.h;
for (let x=5;x<15;x++) S.plant[idx(x,8)]=3;          // a dry grass row
S.temp[idx(5,8)]=100;                                // ignite the west end
let peak=0, everWetFire=false;
for (let t=0;t<300;t++){ S.bump(); S.tickFlora();
  let f=0; for (let i=0;i<S.NV;i++) if (S.burn[i]) f++;
  peak=Math.max(peak,f);
}
let alive=0;
for (let x=5;x<15;x++) if (S.plant[idx(x,8)]) alive++;
assert(peak>3, `fire spread laterally (peak=${peak})`);
assert(alive<10, `row partly burnt out (alive=${alive})`);
for (let i=0;i<S.NV;i++) if (S.burn[i]) assert(S.water[i]<=0.05, 'fire never sits in water');
console.log(`firePeak=${peak} alive=${alive}`);

// 3) water douses + evaporates
mk(); S=globalThis.__S;
const i0=idx(10,10);
S.plant[i0]=3; S.burn[i0]=1; S.water[i0]=0.5; S.burnAge[i0]=5;
S.bump(); S.tickFlora();
assert(S.burn[i0]===0, 'water doused the fire');
assert(Math.abs(S.water[i0]-0.3)<1e-6, `evaporated 0.2 (got ${S.water[i0]})`);
console.log('douse+evaporate OK');

// 4) determinism
mk(); const A=globalThis.__S;
A.wMode=1;
for (let t=0;t<800;t++){ A.bump(); A.tickFlora(); }
mk(); const B=globalThis.__S;
B.wMode=1;
for (let t=0;t<800;t++){ B.bump(); B.tickFlora(); }
const h1=ch('sha1').update(Buffer.from(A.plant.buffer)).digest('hex');
const h2=ch('sha1').update(Buffer.from(B.plant.buffer)).digest('hex');
assert(h1===h2, 'bit-identical flora replay');
console.log('FLORA_FIRE_TEST_OK');
