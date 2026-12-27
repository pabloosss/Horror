const schedule=assets.rides;
const levels=['parter','pierwsze','drugie','trzecie','czwarte'];
const floorName=n=>n===0?'Parter':'Piętro '+n;
const guestName=r=>r.guest==='man'?'Gość':r.guest==='maid'?'Irena':r.eventId==='porter'?'Zmiennik':'Recepcja';
const DOOR_TIME=1.48;
let captionKey='';
function caption(who='',text='',hint=''){
 const key=who+'|'+text+'|'+hint;if(captionKey===key)return;
 captionKey=key;
 $('#speaker').textContent=who;$('#line').textContent=text;$('#hint').textContent=hint;
 $('#dialog').classList.toggle('show',Boolean(text||hint));
}
function checkpoint(){
 const n=storage.get('shift',null);
 return n&&Number.isInteger(n.index)&&schedule[n.index]&&Number.isInteger(n.floor)&&n.floor>=0&&n.floor<=4?n:null;
}
// One finite state machine drives both ordinary journeys and story beats.
// A pickup, a wrong stop and a completed ride have distinct consequences.
class Night{
 constructor(saved){
  this.index=saved?.index||0;this.floor=saved?.floor??0;
  this.target=this.floor;this.startFloor=this.floor;this.t=0;this.elapsed=0;this.open=0;
  this.onboard=false;this.guestOutside=false;this.gaze=0;this.looked=false;
  this.flash=0;this.dip=0;this.ring=false;this.forcedMirror=null;
  this.floorLight=null;this.notice=null;this.direction=0;
  this.pickRandom();this.stateTo('opening');this.hall=this.pickupHall();
  sound.play('bell',.72,-.3);sound.play('doors',.94,-.4);sound.loop('room',.9);
  this.guestOutside=this.floor===this.ride.from;
  if(saved&&saved.recall){
   this.guestOutside=false;this.recall=true;this.hall=this.destinationView();
   if(this.event==='bag')this.forcedMirror='porter';
  }
 }
 get ride(){return schedule[this.index]}
 get event(){return this.ride.eventId}
 get progress(){return this.state==='moving'?clamp(this.t/this.duration):0}
 get desired(){return this.onboard||this.guestOutside?this.ride.to:this.ride.from}
 get prompt(){
  if(this.ring)return 'Odbierz telefon z recepcji.';
  if(this.state==='call')return this.ride.call;
  if(this.state==='arrived'||this.state==='closingAgain'||this.state==='dawn')return 'Zaczekaj na następne wezwanie.';
  if(this.state==='moving'||this.state==='closing')return 'Winda jedzie na '+levels[this.target]+'.';
  if(this.guestOutside||this.onboard)return this.ride.line;
  return 'Wezwanie — '+floorName(this.ride.from).toLowerCase()+'.';
 }
 destinationView(){
  return ({bag:'case',lights:'light',crowd:'crowd',double:'guest'+this.floor})[this.event]??this.floor;
 }
 pickupHall(){
  if(this.floor!==this.ride.from)return this.floor;
  if(this.ride.guest==='none')return this.event==='porter'?'far':this.floor;
  if(this.index===0||this.event==='bag')return 'lobby';
  return 'guest'+this.floor;
 }
 stateTo(state){
  this.state=state;this.t=0;this.triggers=new Set();
 }
 once(id,test,fn){
  if(test&&!this.triggers.has(id)){this.triggers.add(id);fn()}
 }
 pickRandom(){
  this.variation=Math.random();this.extra=['knock','electric','breath','step'][Math.floor(Math.random()*4)];
  this.randomBeat=this.index>0&&this.event!=='normal'&&Math.random()<.42;
 }
 note(who,text,seconds=4,hint=''){this.notice={who,text,hint,end:this.elapsed+seconds}}
 focus(){
  if(this.state==='ready'&&this.guestOutside)this.note(guestName(this.ride),this.ride.line,5);
 }
 gazeAt(where,dt){
  if(this.state!=='moving'||!this.onboard||!this.correct||this.looked||this.event==='normal')return;
  this.gaze=where==='mirror'?this.gaze+dt:Math.max(0,this.gaze-dt*3);
  if(this.gaze>1.3&&this.progress>.22&&this.progress<.81){
   this.looked=true;
   if(['breath','stare','maidSmile','bag','vanishing'].includes(this.event))sound.play('breath',.64,.8,.93);
   if(this.event==='breath'){this.forcedMirror='maidSmile';this.flash=.16}
   if(this.event==='stare')this.note('Gość','Dlaczego pan się tak na mnie patrzy?',3.1)
  }
 }
 ready(){
  this.stateTo('ready');this.notice=null;this.floorLight=null;
  if(this.guestOutside){if(this.index>0)this.focus();}
  else if(this.onboard)this.note(guestName(this.ride),'To nie tutaj. Proszę na '+levels[this.ride.to]+'.',5);
  else this.note('Recepcja','Wezwanie na '+(this.ride.from===0?'parter.':levels[this.ride.from]+' piętro.'),4);
 }
 dial(){
  if(this.ring){
   this.ring=false;sound.stop('ring');sound.play('pickup',1,.15);
   sound.loop('line',.8,.12);this.stateTo('call');this.notice=null;
   this.callTimer=Math.max(4,this.ride.call.length/14+.9);

  }else if(this.state==='call'&&this.t>.5){this.afterCall()}
  else if(this.state==='ready'){
   sound.play('pickup',.76,.18);
   this.note('Recepcja','Proszę jechać na '+levels[this.desired]+'.',4);
  }else if(this.state==='moving'&&this.t>1&&this.t<this.duration-2&&!this.privateCall){
   this.privateCall=true;sound.play('pickup',.7,.1);sound.play('line',.85,.1);
   this.note('Słuchawka',this.index>2?'Wiem, że mnie widzisz.':'Słychać tylko szum.',2.5);
  }
 }
 choose(n){
  if(this.state==='call'&&this.t>.65)this.afterCall();
  if(this.state!=='ready')return;
  sound.play('click',1,0,1.08-n*.03);
  if(n===this.floor){this.note('Dyżur',floorName(n)+'. Jesteśmy na miejscu.',1.8);return}
  this.carry=this.onboard||this.guestOutside;
  this.correct=n===(this.carry?this.ride.to:this.ride.from);
  this.target=n;this.startFloor=this.floor;this.direction=Math.sign(n-this.floor);
  this.floorLight=n;this.notice=null;this.privateCall=false;this.looked=false;this.gaze=0;
  this.stateTo('closing');sound.play('doors',1,-.28);
 }
 travel(){
  this.open=0;this.onboard=this.carry;this.guestOutside=false;
  this.duration=2.1+Math.abs(this.target-this.startFloor)*1.5+(this.carry&&this.correct?2.3:0);
  this.stateTo('moving');this.forcedMirror=null;
  this.dip=.32;sound.loop('motor',.94,-.16);
  if(this.carry&&this.ride.guest!=='none')sound.play('step',.43,-.65,1.18);
 }
 eventTick(){
  const p=this.progress;
  const at=(threshold,fn)=>this.once(threshold,p>=threshold,fn);
  const flash=(severity=.26)=>{this.flash=severity;sound.play('electric',.81,-.15)};
  if(!this.carry&&this.correct&&this.index>=4&&this.variation<.53){
   // During an empty approach there may be someone behind the operator.
   at(.26,()=>{this.forcedMirror=this.variation<.22?'stare':'maid';sound.play('step',.5,-.83)});
   at(.7,()=>{this.forcedMirror='empty';flash(.18)});
   return;
  }
  if(!this.carry||!this.correct)return;
  const ev=this.event;
  if(this.randomBeat)at(.19,()=>sound.play(this.extra,.38,this.variation>.5?.77:-.77,.89+.18*this.variation));
  if(ev==='knock')at(.29,()=>sound.play('knock',1,.74));
  if(ev==='bag'||ev==='smile'||ev==='maidSmile'||ev==='stare'){
   at(.35+this.variation*.14,()=>{
    this.forcedMirror=ev==='maidSmile'?'maidSmile':ev==='stare'?'stare':'smile';
    flash(.17);sound.play('breath',.76,.72,.92)
   });
  }
  if(ev==='breath')at(.3,()=>sound.play('breath',1,-.96));
  if(ev==='double')at(.64,()=>sound.play('knock',.82,-.6,.79));
  if(ev==='wrong'){
   at(.35,()=>{this.lie=6;flash(.27);sound.play('bell',.76,-.15,.62)});
   at(.65,()=>{this.lie=7;sound.play('click',.77)});
   at(.88,()=>{this.lie=null;this.dip=.5});
  }
  if(ev==='vanishing'||ev==='blackout'){
   at(.47,()=>{flash(.62);this.dip=.74;this.forcedMirror='empty';sound.play('knock',.69,-.8)});
  }
  if(ev==='porter'){
   at(.28,()=>{this.forcedMirror='far';sound.play('breath',.9,-.85)});
   at(.54,()=>{flash(.3);this.forcedMirror='porter';sound.play('shock',.84,.5)});
   at(.91,()=>{this.dip=.42;this.forcedMirror='empty'});
  }
 }
 arrive(){
  this.floor=this.target;this.floorLight=null;this.lie=null;
  this.forcedMirror=null;this.notice=null;this.success=this.carry&&this.correct;this.hall=this.floor;
  sound.stop('motor',.38);sound.play('bell',.83,-.2);this.dip=.3;
  if(this.success){
   this.onboard=false;
   this.hall=this.destinationView();
   if(this.event==='bag'){this.forcedMirror='porter';sound.play('shock',.86,.52)}
   if(this.event==='crowd')sound.play('breath',.94,-.49,.8);
   if(this.ride.guest!=='none'&&!['vanishing','bag'].includes(this.event))sound.play('step',.7,-.55);
  }else if(!this.carry&&this.correct){this.guestOutside=true;this.hall=this.pickupHall()}
  this.stateTo('opening');sound.play('doors',.94,-.32)
 }
 nextStop(){
  this.index++;this.pickRandom();
  this.guestOutside=this.floor===this.ride.from;
  if(this.guestOutside){
   this.stateTo('closingAgain');sound.play('doors',.91,-.4);
  }else{this.ready()}
 }
 afterCall(){
  sound.stop('line');sound.play('pickup',.6,.2,.77);
  this.nextStop();
  if(!this.guestOutside)this.note('Recepcja',schedule[this.index-1].call,6.6);
 }
 update(dt){
  this.t+=dt;this.elapsed+=dt;
  this.flash=Math.max(0,this.flash-dt);this.dip=Math.max(0,this.dip-dt);
  if(this.notice&&this.notice.end<=this.elapsed)this.notice=null;
  switch(this.state){
   case 'opening':
    this.open=smooth(this.t/DOOR_TIME);
    if(this.t>=DOOR_TIME){
     if(this.success){this.success=false;this.stateTo('arrived')}
     else if(this.recall){this.recall=false;this.stateTo('arrived')}
     else this.ready();
    }
    break;
   case 'closing':
    this.open=1-smooth(this.t/DOOR_TIME);
    if(this.t>=DOOR_TIME)this.travel();break;
   case 'moving':{
    const distance=Math.abs(this.target-this.startFloor);
    this.floor=this.startFloor+this.direction*Math.floor((distance+.33)*this.progress);
    this.eventTick();
    if(this.t>=this.duration)this.arrive();break}
   case 'arrived':{
    const wait=['bag','double','lights','crowd'].includes(this.event)?3.3:1.75;
    if(this.t<wait)break;
    if(this.index===schedule.length-1){
     this.stateTo('dawn');storage.set('shift',null);sound.play('bell',.51,.3,1.21);break;
    }
    if(this.ride.call){
     this.stateTo('ringing');this.ring=true;sound.loop('ring',.83,.18);
    }else this.nextStop();
    break}
   case 'call':if(this.t>=this.callTimer)this.afterCall();break;
   case 'closingAgain':
    this.open=1-smooth(this.t/DOOR_TIME);
    if(this.t>=DOOR_TIME+.5){
     this.hall=this.pickupHall();this.stateTo('opening');sound.play('doors',.9,-.3);
    }break;
   case 'dawn': if(this.t>2.65){sound.reset();showScreen('end');return} break;
  }
  this.once('save',this.state==='ready'||this.state==='ringing',()=>{
   // Checkpoints at a stop only, never half way through a transition.
   if(this.ring)storage.set('shift',{index:this.index,floor:this.floor,recall:true});
   else if(!this.onboard)storage.set('shift',{index:this.index,floor:this.floor});
  });
  this.subtitles();
 }
 subtitles(){
  if(this.notice){const n=this.notice;caption(n.who,n.text,n.hint);return}
  if(this.ring){caption('Recepcja','Odbierz telefon', 'Kliknij słuchawkę lub naciśnij spację');return}
  if(this.state==='call'){caption('Recepcja',this.ride.call);return}
  if(this.state==='ready'){
   const h=this.index===0&&this.t<10?'Kliknij przycisk piętra lub naciśnij '+this.desired:'';
   if(this.t<10&&this.guestOutside){caption(guestName(this.ride),this.ride.line,h);return}
   caption('','',(this.guestOutside||this.onboard?'Cel':'Wezwanie')+'  ·  '+floorName(this.desired));return;
  }
  if(this.state==='arrived'&&this.event==='double')caption('Gość','Dobry wieczór. Na drugie, proszę.');
  else if(this.state==='dawn')caption('','Dziękuję. Teraz moja kolej.');
  else caption();
 }
}
