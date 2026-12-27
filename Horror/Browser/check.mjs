// Regression tests for every call, save, scene, wrong destination and end of shift.
// Run with node check.mjs. Does not require a web server or a graphics driver.
import vm from 'node:vm';
import fs from 'node:fs';
import assert from 'node:assert/strict';
const read=p=>fs.readFileSync(new URL(p,import.meta.url),'utf8');
const assets=JSON.parse(read('../Assets/Resources/Data/night.json'));
const box=vm.createContext({
 assets,matchMedia:()=>({matches:false}), document:{querySelector:()=>({classList:{toggle(){}}})},
 showScreen:s=>{box.screen=s},localStorage:{getItem:k=>box[k],setItem:(k,v)=>box[k]=v}
});
vm.runInContext(read('audio.js')+'\n'+read('night.js')+'\n globalThis.Night=Night;globalThis.lastSave=checkpoint;',box);
for(const dt of [1/24,1/60,1/144]){
 let night=new box.Night(),timed=0,stops=0,calls=0,misses=0;
 const visited=new Set(),places=new Set(),mirrors=new Set();
 const wrong=new Set();
 box.screen='play';
 while(box.screen==='play'&&timed<1000){
  timed+=dt;
  night.gazeAt('mirror',dt);night.update(dt);visited.add(night.index);
  assert(night.open>=0&&night.open<=1);
  assert(night.floor>=0&&night.floor<=4);
  if(night.forcedMirror)mirrors.add(night.forcedMirror);
  if(night.state==='moving'){assert.equal(night.open,0);continue}
  if(night.state==='ringing'){
   ++calls;
   if(calls===2&&!box.restored){box.restored=true;night=new box.Night(box.lastSave());--calls;continue}
   night.dial();assert.equal(night.state,'call');continue;
  }
  if(night.state!=='ready')continue;
  assert.equal(night.open,1);
  if(!stops)assert.equal(night.prompt,assets.rides[0].line);
  places.add(night.floor);
  assert.notEqual(night.desired,night.floor);
  const event=night.index+':'+night.desired;
  const detour=dt===1/60&&!wrong.has(event);
  const n=detour?[0,1,2,3,4].find(k=>k!==night.desired&&k!==night.floor):night.desired;
  wrong.add(event);
  if(detour)++misses;
  night.choose(n);assert.equal(night.state,'closing');
  night.choose((n+1)%5);assert.equal(night.target,n);++stops;
 }
 assert.equal(box.screen,'end');assert.equal(visited.size,assets.rides.length);
 assert.equal(places.size,5);assert.equal(calls,assets.rides.filter(r=>r.call).length);
 assert.equal(box.lastSave(),null);
 for(const face of ['smile','stare','porter','maidSmile'])assert(mirrors.has(face));
 console.log({fps:Math.round(1/dt),rides:visited.size,stops,calls,misses,simulatedSeconds:Math.round(timed)});
}
