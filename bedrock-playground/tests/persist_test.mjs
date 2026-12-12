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
const sandbox = `
  const NV = 32*12*32;
  const water=new Float32Array(NV), temp=new Float32Array(NV), charge=new Float32Array(NV);
  const plant=new Uint8Array(NV), burn=new Uint8Array(NV), burnAge=new Uint8Array(NV);
  const player={x:64.5,y:3.2,z:80.5};
  const HERD={n:12};
  const herd=[{x:61.3,z:70.2,thirst:0.5,heading:0.7,mode:2},{x:55.1,z:66.6,thirst:0.1,heading:2.2,mode:0}];
  let elTicks=12345;
  const store={};
  const localStorage={ setItem:(k,v)=>{store[k]=v;}, getItem:k=>store[k]??null };
  const msgs=[]; const msg=t=>msgs.push(t);
  const WORLD_KEY=('bedrock-world-v1');
  const WORLD_SEED=1337;
  ${grab('b64')}
  ${grab('unb64').replace('function unb64','globalThis.unb64=function')}
  ${grab('saveWorld').replace('function saveWorld','globalThis.saveWorld=function')}
  ${grab('loadWorld').replace('function loadWorld','globalThis.loadWorld=function')}
  globalThis.__S={get water(){return water;},get temp(){return temp;},get charge(){return charge;},
    get plant(){return plant;},get burn(){return burn;},get burnAge(){return burnAge;},
    get player(){return player;},get elTicks(){return elTicks;},set elTicks(v){elTicks=v;},
    get raw(){return store['bedrock-world-v1']??null;}, get msgs(){return msgs;}, clearStore(){ for (const k in store) delete store[k]; },
    get herd(){return herd;}};
`;
eval(sandbox);
const S = globalThis.__S;
// deterministic test pattern
for (let i=0;i<S.water.length;i++){ S.water[i]=(i%97)*0.01; S.temp[i]=(i%31)*3; S.charge[i]=i%2?0.4:0; }
for (let i=0;i<S.plant.length;i++){ S.plant[i]=i%4; S.burn[i]=i%7?0:1; S.burnAge[i]=(i%11); }
saveWorld();
assert(S.raw && S.raw.length < 900000, 'save payload sane size: ' + (S.raw?.length??0) + ' msgs=' + S.msgs);
const snap = { w:S.raw };
// mutate everything, then load back
for (let i=0;i<S.water.length;i++){ S.water[i]=0; S.temp[i]=0; S.charge[i]=0; S.plant[i]=0; S.burn[i]=0; S.burnAge[i]=0; }
globalThis.elTicks = 0;
loadWorld();
assert(S.msgs.some(m=>m.startsWith('📂')), 'load message shown');
assert(S.elTicks===12345, 'elTicks restored: '+S.elTicks);
assert(Math.abs(S.player.x-64.5)<1e-9 && Math.abs(S.player.z-80.5)<1e-9, 'player restored');
assert(S.herd.length===2, 'herd restored: '+S.herd.length);
assert(S.herd[0].x===61.3 && S.herd[0].z===70.2 && S.herd[0].thirst===0.5 && S.herd[0].heading===0.7 && S.herd[0].mode===2, 'herd[0] fields restored');
assert(S.herd[1].mode===0 && S.herd[1].thirst===0.1, 'herd[1] fields restored');
const f32=v=>new Float32Array([v])[0];
let same=true;
for (let i=0;i<S.water.length;i++){
  if (S.water[i]!==f32((i%97)*0.01) || S.temp[i]!==f32((i%31)*3) || S.charge[i]!==f32(i%2?0.4:0) ||
      S.plant[i]!==i%4 || S.burn[i]!==(i%7?0:1) || S.burnAge[i]!==(i%11)) { same=false; break; }
}
assert(same, 'bit-exact roundtrip of all six grids');
// empty-store message

S.clearStore(); loadWorld();
assert(S.msgs.some(m=>m.includes('هیچ دنیای')), 'empty-store message');
console.log('PERSIST_TEST_OK');
