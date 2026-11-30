import {NodeIO} from '@gltf-transform/core';import fs from 'fs';
const [,,inp,prefix]=process.argv;const io=new NodeIO();const doc=await io.read(inp);
for (const t of doc.getRoot().listTextures()){
  const n=t.getName().toLowerCase(); const ext=t.getMimeType()==='image/png'?'png':'jpg';
  let kind=n.includes('basecolor')?'Base':n.includes('normal')?'Normal':null;
  if(kind) fs.writeFileSync(`${prefix}_${kind}.${ext}`,t.getImage());
}
