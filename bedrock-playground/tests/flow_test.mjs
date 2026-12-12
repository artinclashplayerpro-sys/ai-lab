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
const code = grab('flowWater');
const GRID = { n: 32, h: 12 };
const NV = GRID.n * GRID.h * GRID.n;
const solid = new Uint8Array(NV);
const water = new Float32Array(NV);
const vidx = (x,y,z) => (y*GRID.n + z)*GRID.n + x;
for (let x=0;x<GRID.n;x++) for (let z=0;z<GRID.n;z++) for (let y=0;y<3;y++) solid[vidx(x,y,z)] = 1;
eval(code.replace('function flowWater', 'globalThis.flowWater = function'));
let mass0 = 0;
for (let dx=0;dx<2;dx++) for (let dz=0;dz<2;dz++)
  for (let y=8;y<12;y++) water[vidx(16+dx,y,16+dz)] = 1.0;
for (let i=0;i<NV;i++) mass0 += water[i];
for (let t=0;t<600;t++) flowWater();
let mass1 = 0, maxV = 0;
for (let i=0;i<NV;i++) { mass1 += water[i]; if (water[i]>maxV) maxV = water[i]; }
const drift = Math.abs(mass1 - mass0);
console.log(`mass0=${mass0.toFixed(4)} mass1=${mass1.toFixed(4)} drift=${drift.toExponential(2)} maxVoxel=${maxV.toFixed(3)}`);
if (drift > 1e-6) throw new Error('MASS NOT CONSERVED');
if (maxV > 1.0) throw new Error('VOXEL OVERFLOW');
console.log('FLOW_TEST_OK');
