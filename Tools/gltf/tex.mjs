import {NodeIO} from '@gltf-transform/core';import fs from 'fs';
const [,,mode,inp,out,img]=process.argv;const io=new NodeIO();const doc=await io.read(inp);
const t=doc.getRoot().listTextures().find(t=>t.getName().includes('basecolor'));
if(mode==='get'){fs.writeFileSync(img,t.getImage());}else{t.setImage(fs.readFileSync(img));t.setMimeType(img.endsWith('.png')?'image/png':'image/jpeg');await io.write(out,doc);}
