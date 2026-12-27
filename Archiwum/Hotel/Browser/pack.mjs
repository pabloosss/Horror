/** Build the offline browser edition using only Node's standard library. */
import fs from 'node:fs';
import {dirname, join,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
const home=dirname(fileURLToPath(import.meta.url));
const root=join(home,'../Assets/Resources');
function embed(dir,ext,mime){
 const entries=fs.readdirSync(dir).filter(x=>x.endsWith(ext));
 return Object.fromEntries(entries.map(file=>[file.slice(0,-ext.length), 'data:'+mime+';base64,'+fs.readFileSync(join(dir,file)).toString('base64')]));
}
const get=name=>fs.readFileSync(join(home,name),'utf8');
const packageData={...JSON.parse(fs.readFileSync(join(root,'Data/night.json'),'utf8')),
  images:embed(join(root,'Stills'),'.jpg','image/jpeg'),audio:embed(join(root,'Audio'),'.ogg','audio/ogg')};
const fonts=embed(join(home,'fonts'),'.ttf','font/ttf');
const output=resolve(process.argv[2]||join(home,'dist','Zmiennik.html'));
fs.mkdirSync(dirname(output),{recursive:true});
const html=get('index.html').replace('/*FONTS*/',()=>Object.entries(fonts).map(([k,v])=>'@font-face{font-family:'+k.split('_')[0]+';src:url('+v+') format("truetype");}').join('\n'))
.replace('<!--LICENSES-->',()=>'<template id="licences">'+get('fonts/Cormorant-LICENSE.txt')+'\n'+get('fonts/Jost-LICENSE.txt')+'</template>')
.replace('/*DATA*/',()=>JSON.stringify(packageData))
.replace('/*GAME*/',()=>['audio.js','night.js','renderer.js','controls.js'].map(get).join('\n'));
fs.writeFileSync(output,html);
console.log(output, html.length,'bytes');
