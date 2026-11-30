// Tripo GLB → oyun prop'u: köşe birleştirme + hedef üçgen sayısına sadeleştirme, metal/pürüzlülük dokusu atılır,
// dokular küçültülür; GLB Resources/Props/{Ad}.glb, dokular Resources/Models/Tex/{Ad}_Base|_Normal olarak yazılır.
//
// Kullanım: node prop.mjs <girdi.glb> <Ad> <hedefÜçgen> [dokuBoyu=1024]
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { weld, simplify, dedup, prune, flatten, join, textureCompress } from '@gltf-transform/functions';
import { MeshoptSimplifier } from 'meshoptimizer';
import sharp from 'sharp';
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const [, , inp, name, targetStr, texStr] = process.argv;
if (!inp || !name || !targetStr) { console.error('Kullanım: node prop.mjs <girdi.glb> <Ad> <hedefÜçgen> [dokuBoyu]'); process.exit(1); }
const target = parseInt(targetStr, 10), texSize = parseInt(texStr || '1024', 10);
const here = path.dirname(fileURLToPath(import.meta.url));
const res = path.resolve(here, '../../Assets/KediSovalye/Resources');

const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(inp);
const tris = () => doc.getRoot().listMeshes().flatMap(m => m.listPrimitives())
  .reduce((s, p) => s + (p.getIndices() ? p.getIndices().getCount() : p.getAttribute('POSITION').getCount()) / 3, 0);
const before = tris();

// Metal/pürüzlülük dokusu oyunda kullanılmıyor (el boyaması görünüm, Models.ApplyTextures sadece Base+Normal bağlar)
for (const m of doc.getRoot().listMaterials()) {
  const rm = m.getMetallicRoughnessTexture();
  if (rm) { m.setMetallicRoughnessTexture(null); }
  m.setMetallicFactor(0); m.setRoughnessFactor(1);
}

await doc.transform(flatten(), join(), weld());
await MeshoptSimplifier.ready;
const now = tris();
if (now > target) {
  // Önce hedef orana, gerekirse hata payını artırarak
  let ratio = target / now;
  for (const err of [0.0015, 0.004, 0.01, 0.03]) {
    await doc.transform(simplify({ simplifier: MeshoptSimplifier, ratio, error: err, lockBorder: false }));
    if (tris() <= target * 1.15) break;
    ratio = target / tris();
  }
}
await doc.transform(
  textureCompress({ encoder: sharp, resize: [texSize, texSize], targetFormat: 'jpeg', quality: 88 }),
  dedup(), prune()
);
const after = tris();

fs.mkdirSync(path.join(res, 'Props'), { recursive: true });
fs.mkdirSync(path.join(res, 'Models', 'Tex'), { recursive: true });
const outGlb = path.join(res, 'Props', name + '.glb');
await io.write(outGlb, doc);

// Dokuları çıkar (Unity'de GLB içi dokular URP'ye her zaman bağlanmadığı için Models.ApplyTextures bunları kullanır)
for (const m of doc.getRoot().listMaterials()) {
  const pairs = [['Base', m.getBaseColorTexture()], ['Normal', m.getNormalTexture()]];
  for (const [kind, t] of pairs) {
    if (!t) continue;
    const ext = t.getMimeType() === 'image/png' ? 'png' : 'jpg';
    for (const old of ['png', 'jpg']) { const p = path.join(res, 'Models', 'Tex', `${name}_${kind}.${old}`); if (old !== ext && fs.existsSync(p)) fs.unlinkSync(p); }
    fs.writeFileSync(path.join(res, 'Models', 'Tex', `${name}_${kind}.${ext}`), Buffer.from(t.getImage()));
  }
}
const mb = (fs.statSync(outGlb).size / 1048576).toFixed(2);
console.log(`${name}: ${Math.round(before)} → ${Math.round(after)} üçgen, ${mb} MB`);
