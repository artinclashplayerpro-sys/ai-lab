import { spawnSync } from 'child_process';
const tests = ['flow', 'sky_hud', 'weather', 'flora_fire', 'persist', 'herd', 'seed'];
const mod = new URL('../play.html', import.meta.url);
const { writeFileSync } = await import('fs');
const { execSync } = await import('child_process');

// syntax check the extracted module (same trick the suites use)
const src = (await import('fs')).readFileSync(mod, 'utf8');
const S = src.indexOf('<script type="module">'), L = src.lastIndexOf('</script>');
writeFileSync(new URL('./_module_check.mjs', import.meta.url), src.slice(S + 1 + '<script type="module">'.length - 1, L - 1));
const chk = spawnSync(process.execPath, ['--check', new URL('./_module_check.mjs', import.meta.url).pathname], { encoding: 'utf8' });
if (chk.status !== 0) { console.error(chk.stderr); process.exit(1); }
console.log('SYNTAX_OK');

let fail = 0;
for (const t of tests) {
  const r = spawnSync(process.execPath, [new URL(`./${t}_test.mjs`, import.meta.url).pathname], { encoding: 'utf8' });
  const ok = r.status === 0;
  console.log(`${t.padEnd(12)} ${ok ? 'OK' : 'FAIL'}`);
  if (!ok) { fail++; console.error(r.stderr.split('\n').slice(-4).join('\n')); }
}
process.exit(fail ? 1 : 0);
