let layer='title', helpFrom='title', night=null, isReady=false;
const tool=$('#tooltip');
function showScreen(name){
 layer=name;
 for(const id of ['title','pause','how','end'])$('#'+id).hidden=name!==id;
 for(const id of ['.veil','#tools'])$(id).hidden=name==='play';
 $('#dialog').hidden=name!=='play';$('#pauseButton').hidden=name!=='play';
 tool.hidden=true;pointer.over='';screenCanvas.style.cursor='auto';
 if(document.activeElement instanceof HTMLElement)document.activeElement.blur();
 if(name==='title'){
  const last=checkpoint();
  $('#startText').textContent=last?'Kontynuuj zmianę':'Rozpocznij zmianę';
  $('#fresh').hidden=!last;
 }
 if(name==='pause'){
  $('#time').textContent='Hotel Polonez  ·  '+night.ride.hour;
  $('#objective').textContent=night.prompt;
  sound.freeze();
 }
 if(name==='end')$('#report').textContent=schedule.length+' kursów   ·   8 godzin dyżuru';
 if(name==='play')sound.wake();
}
async function startShift(fresh=false){
 sound.wake();await paintings;
 if(fresh)storage.set('shift',null);
 sound.reset();caption();pointer.focus='';
 Object.assign(camera,{x:W/2,y:H/2,z:1.04,cx:W/2,cy:H/2});
 pointer.x=W/2;pointer.y=H/2;
 night=new Night(fresh?null:checkpoint());showScreen('play');
}
function menu(){
 sound.reset();sound.wake();night=null;caption();showScreen('title');
}
function pause(){
 if(layer==='play')showScreen('pause');
 else if(layer==='pause')showScreen('play');
 else if(layer==='how')showScreen(helpFrom);
}
function options(){
 $('#sound').setAttribute('aria-pressed',String(prefs.muted));
 $('#sound').setAttribute('aria-label',prefs.muted?'Włącz dźwięk':'Wycisz');
 $('#calm').checked=prefs.calm;
 $('#volume').value=Math.round(prefs.volume*100);
 sound.adjust();storage.set('prefs',prefs);
}
function toggleSound(){prefs.muted=!prefs.muted;if(!prefs.volume){prefs.volume=.8;prefs.muted=false}options()}
function toggleScreen(){
 const req=document.fullscreenElement?document.exitFullscreen?.():document.documentElement.requestFullscreen?.();
 if(req)req.catch(()=>{});
}
function mapMouse(event){
 const rect=screenCanvas.getBoundingClientRect();
 pointer.x=clamp((event.clientX-rect.left)/rect.width)*W;pointer.y=clamp((event.clientY-rect.top)/rect.height)*H;
}
function hoveredObject(){
 const x=(pointer.x-W/2)/camera.z+camera.cx,y=(pointer.y-H/2)/camera.z+camera.cy;
 if(x>=778&&x<854)for(let n=0;n<5;n++)if(Math.abs(y-keys[n])<22)return 'floor'+n;
 if(x>=858&&x<=955&&y>252&&y<575)return 'phone';
 if(ctx.isPointInPath(mirror,x,y))return 'mirror';
 if(ctx.isPointInPath(opening,x,y))return 'hall';
 if(x>749&&x<965&&y>209&&y<662)return 'panel';
 return '';
}
function activate(item){
 if(layer!=='play')return;
 if(item.startsWith('floor')){
  night.choose(+item.at(-1));pointer.focus='';
 }else if(item==='phone'){night.dial();pointer.focus=''}
 else pointer.focus=pointer.focus?'':item;
 pointer.over='';tool.hidden=true;
}
function hover(){
 let over=pointer.over=hoveredObject();
 if(over.startsWith('floor')&&!['ready','call'].includes(night.state))over='';
 const hint=over.startsWith('floor')?floorName(+over.at(-1)):over==='phone'?(night.ring?'Odbierz':night.state==='call'?'Odłóż':'Telefon'):'';
 screenCanvas.style.cursor=hint?'pointer':pointer.focus?'zoom-out':over?'zoom-in':'default';
 tool.hidden=!hint||(!matchMedia('(hover: hover)').matches);
 if(!tool.hidden){
  tool.textContent=hint;
  tool.style.left=clamp(pointer.x/W*100+(over==='phone'?6.9:-7.1),9,91)+'%';tool.style.top=clamp(pointer.y/H*100-1.9,2,91)+'%';
 }
}
screenCanvas.addEventListener('pointermove',ev=>{if(layer==='play')mapMouse(ev)});
screenCanvas.addEventListener('pointerleave',()=>{pointer.x=W*.42;pointer.y=H/2;tool.hidden=true});
screenCanvas.addEventListener('click',ev=>{if(layer==='play'){mapMouse(ev);activate(hoveredObject())}});
screenCanvas.addEventListener('contextmenu',ev=>{ev.preventDefault();pointer.focus=''});
screenCanvas.addEventListener('wheel',ev=>{
 if(layer!=='play')return;ev.preventDefault();mapMouse(ev);
 if(ev.deltaY>0)pointer.focus='';
 else{const over=hoveredObject();pointer.focus=over==='hall'||over==='mirror'?over:'panel'}
},{passive:false});
$('#start').onclick=()=>startShift(false);$('#fresh').onclick=$('#again').onclick=()=>startShift(true);
$('#resume').onclick=$('#pauseButton').onclick=pause;
$('#home').onclick=$('#return').onclick=menu;
$('#manual').onclick=$('#guide').onclick=()=>{helpFrom=layer;showScreen('how')};
$('#back').onclick=()=>showScreen(helpFrom);
$('#volume').oninput=e=>{prefs.volume=e.target.value/100;prefs.muted=false;options()};
$('#calm').onchange=e=>{prefs.calm=e.target.checked;options()};
$('#sound').onclick=toggleSound;$('#fullscreen').onclick=toggleScreen;
if(!document.fullscreenEnabled)$('#fullscreen').hidden=true;
document.addEventListener('visibilitychange',()=>{if(document.hidden&&layer==='play')pause()});
window.addEventListener('keydown',e=>{
 if(e.ctrlKey||e.altKey||e.metaKey||e.repeat)return;
 const key=e.key.toLowerCase();
 if(key==='escape'||key==='p'){pause();return}
 if(key==='m'){toggleSound();return}
 if(key==='f'){toggleScreen();return}
 if(e.target instanceof HTMLButtonElement||e.target instanceof HTMLInputElement)return;
 if(key==='enter'){
  if(layer==='title'||layer==='end')startShift(layer==='end');
  else if(layer==='pause')pause();return;
 }
 if(layer!=='play')return;
 if(/^[0-4]$/.test(key))activate('floor'+key);
 else if(e.code==='Space'){e.preventDefault();activate('phone')}
 else if(key==='r')pointer.focus='';
 else if(key==='e')activate('mirror');
 else if(key==='q')activate('hall');
 else if(key==='tab'){e.preventDefault();if(night.state==='ready')night.note('Dyżur',night.prompt,4)}
});
let lastTick=0,lastPaint=-1;
function frame(stamp){
 const dt=Math.min(.1,Math.max(0,(stamp-lastTick)*.001));lastTick=stamp;
 if(layer==='play'){
  hover();night.gazeAt(pointer.focus||pointer.over,dt);night.update(dt);drawGame(night,dt);
 }else if((layer==='pause'||layer==='how')&&night){
  drawGame(night,0);
 }else if(stamp-lastPaint>33||lastPaint<0){drawMenu(stamp*.001,layer==='end');lastPaint=stamp}
 requestAnimationFrame(frame);
}
options();showScreen('title');
paintings.then(()=>{isReady=true;requestAnimationFrame(frame)}).catch(()=>{$('#startText').textContent='Błąd odczytu grafiki'});
