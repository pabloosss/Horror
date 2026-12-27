const W=1672,H=941, screenCanvas=$('canvas'), ctx=screenCanvas.getContext('2d',{alpha:false});
const pictures={};
const paintings=Promise.all(Object.entries(assets.images).map(async([name,src])=>{
 const img=new Image();img.src=src;await img.decode();pictures[name]=img;
}));
const opening=new Path2D('M150 119 L687 146 L687 881 L151 933 Z');
const mirror=new Path2D('M1025 196 L1614 47 L1613 724 L1025 572 Z');
const guestMask=new Path2D("M0 477 L18 466 Q30 447 41 435 L53 411 Q56 398 72 397 Q79 381 106 383 L113 360 C75 348 63 289 72 249 C67 190 80 165 111 126 Q138 92 162 71 C193 36 207 52 251 33 Q286 10 332 28 Q365 26 406 67 C472 88 495 135 482 171 L469 182 Q480 206 478 244 Q484 285 471 300 L478 306 L459 317 Q451 324 451 334 L456 365 L464 391 Q471 420 433 418 Q448 456 413 455 Q411 465 395 477 L392 501 Q450 507 486 562 L525 582 Q552 581 574 601 L605 606 Q621 602 645 619 Q688 617 701 633 Q778 650 793 732 L792 856 Q799 881 779 862 Q777 916 703 916 L697 941 L0 941Z");
const digits=['abcdef','bc','abged','abgcd','fgbc','afgcd','afgecd','abc','abcdefg','abcdfg'];
const bars={a:[-8,-15,8,-15],b:[9,-14,9,-1],c:[9,1,9,14],d:[-8,15,8,15],e:[-9,1,-9,14],f:[-9,-14,-9,-1],g:[-8,0,8,0]};
const keys=[495,449,404,361,317];
const camera={x:836,y:470.5,z:1.04,cx:836,cy:470.5,zoom:1.04};
const pointer={x:836,y:470.5,over:'',focus:''};
function wash(color,opacity){
 ctx.save();ctx.globalAlpha=clamp(opacity);ctx.fillStyle=color;ctx.fillRect(-10,-10,W+20,H+20);ctx.restore();
}
function bloom(x,y,r,colour,strength){
 ctx.save();ctx.globalCompositeOperation='screen';ctx.globalAlpha=clamp(strength);
 const g=ctx.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,colour);g.addColorStop(1,'#0000');
 ctx.fillStyle=g;ctx.fillRect(x-r,y-r,2*r,2*r);ctx.restore();
}
function tile(img,num,x,y,w,h){
 const sw=img.width*.5,sh=img.height*.5;
 ctx.drawImage(img,(num%2)*sw+3,Math.floor(num/2)*sh+3,sw-6,sh-6,x,y,w,h);
}
function landing(type,pan){
 const x=136+pan;
 if(type==='lobby'||type==='case'){
  const img=pictures[type];
  ctx.drawImage(img,171,130,515,786,x,102,568,847);
 }else if(typeof type==='string'&&type.startsWith('guest')){
  tile(pictures.guests,+type.at(-1),x,91,566,839);
 }else if(typeof type==='number'&&type<4){
  tile(pictures.halls,type,x,100,566,840);
 }else{
  tile(pictures.four,({light:1,far:2,crowd:3})[type]||0,x,97,566,842);
 }
}
function drawDoors(r,pan){
 if(r.open<=.001)return;
 ctx.save();ctx.clip(opening);
 ctx.fillStyle='#100c07';ctx.fillRect(100,60,650,900);
 landing(r.hall,pan*7);
 const left=438-289*r.open,right=438+250*r.open;
 if(r.open<.999){
  const c=pictures.cabin;
  // A pair of independently moving solid leaves, with the jamb masking the ends.
  for(const [a,b] of [[152,438],[438,686]]){
   const offset=a===152?left-438:right-438;
   ctx.drawImage(c,a,154,b-a,722,a+offset-1,102,b-a+2,840);
   const p=a===152?left:right;
   ctx.fillStyle='#291807';ctx.fillRect(p-3,104,6,830);
   ctx.fillStyle='#916030';ctx.fillRect(p-1,104,2,830);
  }
  ctx.fillStyle='#000';ctx.globalAlpha=.4*(1-r.open);
  ctx.fillRect(left,98,right-left,847);
  ctx.globalAlpha=1;
 }
 const g=ctx.createLinearGradient(149,0,690,0);
 for(const [stop,color] of [[0,'#000a'],[.065,'#0000'],[.95,'#0000'],[1,'#000a']])g.addColorStop(stop,color);
 ctx.fillStyle=g;ctx.fillRect(100,65,620,890);
 ctx.restore();
}
function mirrorContent(r){
 if(r.forcedMirror)return r.forcedMirror;
 if(!r.onboard||r.ride.guest==='none')return 'empty';
 return r.ride.guest;
}
function drawGlass(r,pan){
 const m=mirrorContent(r);
 if(m==='empty')return;
 ctx.save();ctx.clip(mirror);
 const dx=-8*pan;
 if(m==='porter')ctx.drawImage(pictures.case,0,0,W,H);
 else if(m==='far')tile(pictures.four,2,1004+dx,-42,631,872);
 else if(m==='smile')ctx.drawImage(pictures.watch,1010,38,602,708,1006+dx,30,623,713);
 else{
  // A mirror is a separate pane. Changing only this material keeps the guest motionless.
  const id={man:0,stare:1,maid:2,maidSmile:3}[m]||0;
  ctx.save();
  if(id===0){ctx.translate(2652+dx*2,0);ctx.scale(-1,1)}
  tile(pictures.faces,id,992+dx,93,668,664);ctx.restore();
  const glaze=ctx.createLinearGradient(0,87,0,178);
  glaze.addColorStop(0,'#271709');glaze.addColorStop(1,'#27170900');
  ctx.fillStyle=glaze;ctx.fillRect(1000,20,660,164);
 }
 const shade=ctx.createLinearGradient(1030,0,1614,0);
 shade.addColorStop(0,'#080c0ec9');shade.addColorStop(.28,'#0f272218');shade.addColorStop(.73,'#151c1719');shade.addColorStop(1,'#070d108c');
 ctx.fillStyle=shade;ctx.fillRect(1010,0,671,770);
 ctx.globalAlpha=.11;ctx.globalCompositeOperation='screen';ctx.drawImage(pictures.cabin,0,0,W,H);
 ctx.restore();
}
function displayDigit(n){
 ctx.save();
 ctx.translate(459,77);ctx.transform(1,.078,-.16,1,0,0);
 ctx.fillStyle='#1c1813';ctx.fillRect(-25,-22,53,44);
 ctx.lineWidth=3.45;ctx.lineCap='round';
 for(const [k,[x,y,u,v]] of Object.entries(bars)){
  const on=digits[n]?.includes(k);
  ctx.shadowBlur=on?9:0;ctx.shadowColor='#ff7407';
  ctx.strokeStyle=on?'#ffcd70':'#271d11';ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(u,v);ctx.stroke();
 }
 ctx.restore();bloom(459,79,51,'#f77c1b',.15);
}
function clockFace(hour){
 ctx.save();
 ctx.translate(868,221);ctx.rotate(.014);
 ctx.fillStyle='#160c07';ctx.fillRect(-70,-24,140,48);
 ctx.strokeStyle='#a57b43';ctx.lineWidth=2;ctx.strokeRect(-68,-22,136,44);
 ctx.fillStyle='#15110d';ctx.fillRect(-63,-19,126,37);
 ctx.fillStyle='#ac874f';
 for(const x of [-59,59]){ctx.beginPath();ctx.arc(x,0,2,0,Math.PI*2);ctx.fill()}
 ctx.textAlign='center';ctx.textBaseline='middle';ctx.font='25px monospace';
 ctx.fillStyle='#eeaf60';ctx.shadowColor='#f98327';ctx.shadowBlur=6;
 ctx.fillText(hour,1,1);ctx.restore();
}
function buttons(r,tm){
 for(let n=0;n<5;n++){
  const y=keys[n],x=813;
  const hover=(r.state==='ready'||r.state==='call')&&pointer.over==='floor'+n,lit=r.floorLight===n;
  if(!hover&&!lit)continue;
  ctx.save();ctx.beginPath();ctx.arc(x,y,14,0,Math.PI*2);
  if(lit){
   ctx.fillStyle='#ffd78d';ctx.fill();
   ctx.textAlign='center';ctx.textBaseline='middle';ctx.font='bold 21px Georgia';ctx.fillStyle='#311702';ctx.fillText(String(n),x,y+.4);
  }
  ctx.strokeStyle=lit?'#ffb134':'#ffd78b';ctx.lineWidth=2;ctx.stroke();
  ctx.restore();bloom(x,y,lit?48:31,'#ffb234',lit?.55:.23);
 }
 if(r.ring||pointer.over==='phone'||r.state==='call'){
  let a=r.ring?.35+.2*Math.sin(tm*7):.28;
  bloom(907,320,65,'#ffcd69',a);bloom(907,426,55,'#ffcc6c',a*.8);
  ctx.save();ctx.fillStyle='#ffc56d';ctx.beginPath();ctx.arc(872,304,3,0,Math.PI*2);ctx.fill();ctx.restore()
 }
}
const motes=Array.from({length:42},(_,i)=>[Math.random()*W,Math.random()*H,.4+Math.random()*1.35,Math.random()*8]);
function dust(time,amount){
 ctx.save();ctx.fillStyle='#ffe9b6';
 for(const [x,y,a,v] of motes){
  ctx.globalAlpha=clamp(amount*(.3+.29*Math.sin(time*.49+v)));
  ctx.beginPath();ctx.arc(x+19*Math.sin(v+time*.16),(y+time*(v+.9))%H,a,0,Math.PI*2);ctx.fill()
 }
 ctx.restore();
}
const vignette=ctx.createRadialGradient(W/2,H*.43,235,W/2,H*.52,1008);
vignette.addColorStop(0,'#09060500');vignette.addColorStop(.69,'#08070412');vignette.addColorStop(1,'#020304a5');
function stepCamera(dt,tm,r){
 const xp=pointer.x/W-.5,yp=pointer.y/H-.5;
 const [zx,zy,zoom]=({mirror:[1308,357,1.91],hall:[421,479,1.75],panel:[867,410,2.38]})[pointer.focus]||[W/2,H/2,1.047];
 const k=1-Math.exp(-dt*9.5),inspecting=Boolean(pointer.focus);
 camera.z+=(zoom-camera.z)*k;
 const active=!prefs.calm;
 const dx=active?xp*(inspecting?162:53)+Math.sin(tm*.7)*1.25:0;
 const dy=active?yp*(inspecting?114:29)+2.5*Math.sin(tm*1.6):0;
 camera.x+=(zx+dx-camera.x)*k;camera.y+=(zy+dy-camera.y)*k;
 const shake=active&&r.state==='moving'?1+1.4*Math.cos(r.progress*Math.PI)**6:0;
 const marginX=W/2/camera.z,marginY=H/2/camera.z;
 camera.cx=clamp(camera.x+Math.sin(tm*25)*shake,marginX+1,W-marginX-1);
 camera.cy=clamp(camera.y+Math.sin(tm*29)*shake,marginY+1,H-marginY-1);
 return (camera.cx-W/2)/550;
}
function drawGame(r,dt){
 const tm=r.elapsed;
 const pan=stepCamera(dt,tm,r);
 ctx.save();ctx.translate(W/2,H/2);ctx.scale(camera.z,camera.z);ctx.translate(-camera.cx,-camera.cy);
 ctx.drawImage(pictures.cabin,0,0,W,H);
 drawDoors(r,pan);
 displayDigit(r.lie??r.floor);clockFace(r.state==='dawn'?'06:00':r.ride.hour);buttons(r,tm);
 drawGlass(r,pan);
 const side=r.onboard&&r.ride.guest==='man'&&r.forcedMirror!=='empty';
 if(side){
  ctx.save();
  ctx.translate(-52-pan*12,105);ctx.scale(.9,.9);ctx.clip(guestMask);
  ctx.drawImage(pictures.watch,0,0,W,H);ctx.restore();
 }
 const dim=r.hall==='case'||r.hall==='crowd'||r.hall==='far'||r.forcedMirror==='porter';
 if(dim){
  wash('#03101a',.42);wash('#000',.24);
  ctx.save();ctx.globalCompositeOperation='screen';
  if(r.forcedMirror==='porter'){ctx.clip(mirror);ctx.globalAlpha=.63;ctx.drawImage(pictures.case,0,0,W,H)}
  ctx.restore();
  displayDigit(r.lie??r.floor);
 }else if(r.index>4){wash('#011628',Math.min(.2,.024*(r.index-4)))}
 if(!prefs.calm){
  if(r.state==='closing'&&r.carry)wash("#000",smooth((r.t-1.17)/.31));
  if(r.state==='moving')wash("#000",smooth((r.t-r.duration+.28)/.28));
  if(r.flash>0)wash('#04060b',.25+.42*Math.abs(Math.sin(r.flash*18)));
  if(r.dip>0)wash('#000',Math.min(.99,3.8*r.dip));
 }else if(r.flash>0||r.dip>0)wash('#000',.14*Math.min(1,4*Math.max(r.flash,r.dip)));
 if(r.state==='dawn')wash('#f4d6a5',smooth(r.t/2.6)*.46);
 ctx.restore();
 ctx.fillStyle=vignette;ctx.fillRect(0,0,W,H);
 dust(tm,.19);
}
function drawMenu(time,ending){
 const drift=prefs.calm?0:Math.sin(time*.23)*5;
 ctx.save();ctx.translate(W/2,H/2);ctx.scale(1.034,1.034);ctx.translate(-W/2+drift,-H/2);
 ctx.drawImage(ending?pictures.lobby:pictures.case,0,0,W,H);
 if(ending){ctx.save();ctx.clip(opening);landing(0,0);ctx.restore()}
 ctx.restore();
 ctx.fillStyle=vignette;ctx.fillRect(0,0,W,H);
 wash('#110b07',ending?.12:.16);
 dust(time,.31);
}
