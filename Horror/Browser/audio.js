const $=selector=>document.querySelector(selector);
const clamp=(x,low=0,high=1)=>Math.max(low,Math.min(x,high));
const smooth=x=>clamp(x)**2*(3-2*clamp(x));
const storage={
 get(key,fallback){try{const v=localStorage.getItem('zmiennik.v1.'+key);if(v!=null)return JSON.parse(v)}catch{} return fallback},
 set(key,value){try{localStorage.setItem('zmiennik.v1.'+key,JSON.stringify(value))}catch{}}
};
const prefs={volume:0.8,muted:false,calm:matchMedia('(prefers-reduced-motion: reduce)').matches,...storage.get('prefs',{})};
class SoundDesk{
 constructor(){
  this.active=new Set();this.loops={};this.buffers={};
  try{
   this.ctx=new AudioContext();
   this.bus=this.ctx.createGain();this.bus.connect(this.ctx.destination);
   this.adjust();
   for(const [key,url] of Object.entries(assets.audio)){
    const bytes=Uint8Array.from(atob(url.split(',')[1]),x=>x.charCodeAt(0));
    this.buffers[key]=this.ctx.decodeAudioData(bytes.buffer).catch(()=>null);
   }
  }catch{this.ctx=null}
 }
 adjust(){if(this.ctx)this.bus.gain.setTargetAtTime(prefs.muted?0:prefs.volume,this.ctx.currentTime,.025)}
 wake(){if(this.ctx)this.ctx.resume().catch(()=>{})}
 freeze(){if(this.ctx)this.ctx.suspend().catch(()=>{})}
 play(key,level=1,pan=0,rate=1,loop=false){
  if(!this.ctx||!this.buffers[key])return;
  if(loop)this.stop(key);
  let token={};this.active.add(token);if(loop)this.loops[key]=token;
  this.buffers[key].then(buffer=>{
   if(!buffer||!this.active.has(token))return;
   const c=this.ctx, src=token.src=c.createBufferSource(), gain=token.gain=c.createGain(),p=c.createStereoPanner();
   src.buffer=buffer;src.loop=loop;src.playbackRate.value=rate;
   if(loop)src.loopEnd=({motor:6,room:12,ring:3,line:4})[key]||buffer.duration;
   gain.gain.value=loop?0:level;
   if(loop)gain.gain.setTargetAtTime(level,c.currentTime,.055);
   p.pan.value=pan;src.connect(gain);gain.connect(p);p.connect(this.bus);
   src.onended=()=>{this.active.delete(token);src.disconnect();gain.disconnect();p.disconnect()};
   src.start();
  });
 }
 loop(key,level=1,pan=0){this.play(key,level,pan,1,true)}
 stop(key,fade=.08){
  const token=this.loops[key];if(!token)return;
  delete this.loops[key];this.release(token,fade);
 }
 release(token,fade){
  this.active.delete(token);if(!token.src)return;
  const now=this.ctx.currentTime;
  token.gain.gain.setTargetAtTime(0,now,fade/4);
  token.src.stop(now+fade);
 }
 reset(){for(const t of this.active)this.release(t,.06);this.loops={}}
}
const sound=new SoundDesk();
