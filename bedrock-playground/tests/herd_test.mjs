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
const assert = (c, m) => { if (!c) throw new Error('FAIL: ' + m); };
const vidxLine = src.match(/const vidx = [^\n;]+;/)[0];
const GRIDLine = src.match(/const GRID = \{ n:32[^\n]+\n/)[0];
const HERDLine = src.match(/const HERD = \{[^;]+;/)[0];
const slotHashLine = src.match(/const slotHash = \(s, k\) => \{[\s\S]*?\n\};/)[0];
const herdSpawnBody = grab('herdSpawn');
const tickBody = grab('tickHerd');
const moveBody = grab('moveHerd');
const mk = () => eval(`
  ${GRIDLine}
  ${vidxLine}
  ${HERDLine}
  ${slotHashLine}
  const NV = GRID.n*GRID.h*GRID.n;
  const solid=new Uint8Array(NV), water=new Float32Array(NV), charge=new Float32Array(NV);
  const temp=new Float32Array(NV);
  const plant=new Uint8Array(NV), burn=new Uint8Array(NV), burnAge=new Uint8Array(NV);
  const surfaceY=new Int8Array(GRID.n*GRID.n);
  for (let x=0;x<GRID.n;x++) for (let z=0;z<GRID.n;z++){ solid[x + z*GRID.n*GRID.h]=1; surfaceY[z*GRID.n+x]=0; }
  GRID.x0=48; GRID.z0=48;
  let elTicks=0, wMode=0;
  const WORLD_SEED=1337;
  const herd=[];
  globalThis.__spawn = ${herdSpawnBody.replace('function herdSpawn','function')};
  for (let id=0;id<HERD.n;id++){ const c=__spawn(id); if (c) herd.push(c); }
  const herdWet=new Uint8Array(GRID.n*GRID.n);
  ${tickBody.replace('function tickHerd','globalThis.tickHerd=function')}
  ${moveBody.replace('function moveHerd','globalThis.moveHerd=function')}
  const herdSpawn=__spawn;
  globalThis.__S={GRID,NV,water,burn,plant,herd,
    get elTicks(){return elTicks;}, bump(){elTicks++;}, tickHerd, moveHerd, spawn:__spawn};
`);
mk();
const S=globalThis.__S;
const idx=(x,y,z)=>x + y*S.GRID.n + z*S.GRID.n*S.GRID.h;

// 0) spawned 12 on dry land
assert(S.herd.length===12, '12 creatures spawned: '+S.herd.length);
console.log('spawned', S.herd.length);

// 1) thirsty creature walks to water and drinks real mass
const c=S.herd[0];
c.x=S.GRID.x0+6.5; c.z=S.GRID.z0+6.5; c.thirst=0.9; c.mode=0;
const wx=10, wz=10;                                    // water column at (10,10), y=1
S.water[idx(wx,1,wz)]=0.5;
const mass0=S.water[idx(wx,1,wz)];
let drank=false, d0=Math.hypot(c.x-(S.GRID.x0+wx+0.5), c.z-(S.GRID.z0+wz+0.5));
for (let t=0;t<200;t++){
  S.bump(); S.tickHerd(); S.moveHerd(0.1);
  if (c.thirst===0){ drank=true; break; }
}
const d1=Math.hypot(c.x-(S.GRID.x0+wx+0.5), c.z-(S.GRID.z0+wz+0.5));
assert(d1<d0, `walked toward water (${d0.toFixed(2)}→${d1.toFixed(2)})`);
assert(drank, 'creature drank (thirst reset)');
assert(S.water[idx(wx,1,wz)] < mass0, `drinking removed real water mass (${mass0.toFixed(3)}→${S.water[idx(wx,1,wz)].toFixed(3)})`);
console.log(`seek+drink OK d=${d0.toFixed(2)}→${d1.toFixed(2)} mass ${mass0.toFixed(3)}→${S.water[idx(wx,1,wz)].toFixed(3)}`);

// 1b) edge-of-pool: adjacent dry column must keep wading in and then drink
const w2=S.herd[3];
w2.x=S.GRID.x0+3.5; w2.z=S.GRID.z0+3.5; w2.thirst=0.9; w2.mode=0;
S.water[idx(5,1,5)]=0.5;                              // water two columns away
const m0=S.water[idx(5,1,5)];
let drank2=false;
for (let t=0;t<300;t++){
  S.bump(); S.tickHerd(); S.moveHerd(0.1);
  if (w2.thirst===0){ drank2=true; break; }
}
assert(drank2, 'edge case: creature reached and drank');
assert(S.water[idx(5,1,5)]<m0, 'edge case: mass reduced');
console.log('edge-drink OK');

// 2) flee from fire
const f=S.herd[1];
f.x=S.GRID.x0+15.5; f.z=S.GRID.z0+15.5; f.mode=0;
S.burn[idx(14,1,14)]=1; S.plant[idx(14,1,14)]=3;       // fire 2 cells away
S.bump(); S.tickHerd();
assert(f.mode===2, 'flee mode entered');
const fd0=Math.hypot(f.x-(S.GRID.x0+14.5), f.z-(S.GRID.z0+14.5));
S.moveHerd(0.1);
const fd1=Math.hypot(f.x-(S.GRID.x0+14.5), f.z-(S.GRID.z0+14.5));
assert(fd1>fd0, `runs away from fire (${fd0.toFixed(2)}→${fd1.toFixed(2)})`);
console.log(`flee OK ${fd0.toFixed(2)}→${fd1.toFixed(2)}`);

// 3) standing in fire → respawn elsewhere (dry)
const g=S.herd[2];
g.x=S.GRID.x0+20.5; g.z=S.GRID.z0+20.5;
S.burn[idx(20,1,20)]=1; S.plant[idx(20,1,20)]=3;
S.bump(); S.tickHerd();
const g2=S.herd[2];                                  // tickHerd swaps the object on respawn
assert(Math.hypot(g2.x-(S.GRID.x0+20.5), g2.z-(S.GRID.z0+20.5))>3, 'respawned away from fire');
const gi=Math.floor(g2.x-S.GRID.x0), gj=Math.floor(g2.z-S.GRID.z0);
assert(S.water[idx(gi,1,gj)]<=0.05, 'respawn point is dry');
console.log('respawn OK');

// 4) determinism
mk(); const A=globalThis.__S;
for (let t=0;t<600;t++){ A.bump(); A.tickHerd(); A.moveHerd(0.1); }
const sa=A.herd.map(c=>c.x.toFixed(6)+','+c.z.toFixed(6)+','+c.mode).join('|');
mk(); const B=globalThis.__S;
for (let t=0;t<600;t++){ B.bump(); B.tickHerd(); B.moveHerd(0.1); }
const sb=B.herd.map(c=>c.x.toFixed(6)+','+c.z.toFixed(6)+','+c.mode).join('|');
assert(sa===sb, 'bit-identical herd replay');
console.log('HERD_TEST_OK');
