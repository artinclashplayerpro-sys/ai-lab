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
const assert = (c, m) => { if (!c) throw new Error('FAIL: ' + m); };
const mk = (seed) => eval(`
  ${grab('hash2')}
  const GRAD = ${src.match(/const GRAD = \[[\s\S]*?\];/)[0].slice('const GRAD = '.length)};
  const fade  = t => t*t*t*(t*(t*6-15)+10);
  const dfade = t => 30*t*t*(t-1)*(t-1);
  ${grab('noise2')}
  const WORLD_SEED = ${seed}>>>0;
  const TP = { seed:WORLD_SEED, octaves:6, baseFreq:1/48, lacunarity:2, gain:0.5, amplitude:10, warp:6 };
  ${grab('fbm')}
  const POOL = ${src.match(/const POOL = \{[^;]+;/)[0].slice('const POOL = '.length)};
  ${grab('terrainH')}
  globalThis.__H = terrainH;
`);
mk(1337); const H1 = globalThis.__H;
mk(1337); const H2 = globalThis.__H;
mk(777);  const H3 = globalThis.__H;
let diff = 0, samples = 0;
for (let x = 0; x < 128; x += 7) for (let z = 0; z < 128; z += 7) {
  samples++;
  if (H1(x, z) !== H2(x, z)) throw new Error('same seed must reproduce the same world');
  if (H1(x, z) !== H3(x, z)) diff++;
}
assert(diff > samples * 0.8, `different seeds produce different terrain (${diff}/${samples} samples differ)`);
console.log(`terrain differs on ${diff}/${samples} samples; same seed bit-identical`);

// seed stored in saves and mismatch rejected
const saveSrc = src.slice(src.indexOf('function saveWorld'), src.indexOf('function loadWorld'));
assert(saveSrc.includes('seed:WORLD_SEED'), 'saveWorld stores the seed');
assert(src.includes('d.seed!==WORLD_SEED'), 'loadWorld rejects a foreign-world save');
console.log('SEED_TEST_OK');
