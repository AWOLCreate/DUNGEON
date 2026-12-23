// node readback.mjs file.fbx Name folder: skins the file's own LOD0 with three.js and compares it with what the maker says.
import fs from 'fs'; import { createRequire } from 'module'; import path from 'path';
const at = process.env.THREE || '/tmp/three/node_modules/three'; globalThis.window = globalThis; globalThis.document = { createElementNS: () => ({ style: {} }) };
const THREE = await import(at + '/build/three.module.js'); const { FBXLoader } = await import(at + '/examples/jsm/loaders/FBXLoader.js');
const [file, name, dir] = process.argv.slice(2); const buf = fs.readFileSync(file); console.warn = m => { if (!seen.has(m)) { seen.add(m); console.log('  reader says:', String(m).slice(0, 160)); } }; const seen = new Set();
const g = new FBXLoader().parse(buf.buffer.slice(buf.byteOffset, buf.byteOffset + buf.byteLength), ''); let mesh; const meshes = [];
g.traverse(o => { if (o.isMesh) { meshes.push(o.name + ' ' + (o.geometry.index ? o.geometry.index.count : o.geometry.attributes.position.count) / 3); if (o.name === name + '_LOD0') mesh = o; } });
const mix = new THREE.AnimationMixer(g); let worst = 0, sum = 0, n = 0; const P = mesh.geometry.attributes.position, v = new THREE.Vector3(); const bad = [];
const { default: _ } = { default: 0 };
for (const [clip, t, k] of JSON.parse(fs.readFileSync(dir + '/jobs.json'))) {
  const a = g.animations.find(x => x.name === clip); if (!a) { bad.push('no ' + clip); continue; }
  mix.stopAllAction(); const act = mix.clipAction(a); act.setLoop(THREE.LoopOnce); act.clampWhenFinished = true; act.reset().play(); mix.setTime(0); act.time = t; mix.update(0); g.updateMatrixWorld(true); mesh.skeleton.update();
  const f = fs.readFileSync(`${dir}/${k}.bin`), W = new Float32Array(f.buffer, f.byteOffset, f.length / 4); const grid = new Map(), key = (x, y, z) => `${Math.round(x * 50)},${Math.round(y * 50)},${Math.round(z * 50)}`;
  for (let i = 0; i < W.length; i += 3) { const q = key(W[i], W[i + 1], W[i + 2]); if (!grid.has(q)) grid.set(q, []); grid.get(q).push(i); }
  let w = 0; for (let i = 0; i < P.count; i += 37) { v.fromBufferAttribute(P, i); mesh.applyBoneTransform(i, v); v.applyMatrix4(mesh.matrixWorld).multiplyScalar(.01); const x = v.x, y = -v.z, z = v.y; let d = 9; const cx = Math.round(x * 50), cy = Math.round(y * 50), cz = Math.round(z * 50); for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) for (let c = -1; c < 2; c++) for (const j of grid.get(`${cx + a},${cy + b},${cz + c}`) || []) d = Math.min(d, Math.hypot(W[j] - x, W[j + 1] - y, W[j + 2] - z)); w = Math.max(w, d); sum += Math.min(d, 1); n++; }
  worst = Math.max(worst, w); if (w > .004) bad.push(`${clip} ${(w * 1000).toFixed(1)}mm`);
}
console.log(`read back: ${meshes.join(', ')}; ${g.animations.length} clips; worst ${(worst * 1000).toFixed(2)} mm, mean ${(sum / n * 1000).toFixed(3)} mm`, bad.length ? 'OFF: ' + bad.join(', ') : 'all in place');
