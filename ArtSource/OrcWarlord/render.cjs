// Offline pixel animation rig. Run with Node and ImageMagick 7 from the project root.
const {execFileSync:run}=require('node:child_process'), fs=require('node:fs')
const source=run('magick',[__dirname+'/Rig.png','-depth','8','rgba:-'],{maxBuffer:8000000})
const dir='Assets/Sprites/OrcWarlordV5/'
const counts={
 Idle:6,Walk:8,Turn:4,ChargePrepare:4,ChargeRun:8,ChargeRecovery:4,
 JumpPrepare:4,JumpTakeoff:5,JumpImpact:7,JumpRecovery:4,
 SlashPrepare:5,SlashAttack:8,SlashRecovery:4,Hurt:4,Death:8,Transform:10,
 RageIdle:4,RageWalk:8,RageTurn:4,EarthPrepare:6,EarthImpact:8,EarthRecovery:4,
 RageJumpPrepare:4,RageJumpTakeoff:5,RageJumpImpact:8,RageJumpRecovery:4,
 DoublePrepare:4,DoubleAttack:10,DoubleRecovery:4,RageHurt:4,RageDeath:8,
 FXTransform:7,FXAura:5,FXLock:6,FXRock:6,FXRockImpact:6,FXWave:10,FXLanding:9,FXSlash:6
}
const {round,sin,cos,PI,abs,max,min}=Math, rad=PI/180
const palette='100a12 24131c 351d25 4c2b2a 693b30 91583b be7950 ffbe83 342731 503c43 725459 976f6a c59280 eebda2 fff0d3 48101b 721521 9e2028 d2362b f86133 ffcc29 ffff91 392d11 584315 81641d aa852a d9aa3a'.split(' ').map(x=>parseInt(x,16))
const ragePalette=palette.slice()
ragePalette.splice(22,5,0x491021,0x771322,0xad2423,0xe24025,0xff7835)
ragePalette[20]=0xfff68a
// Sample each part once onto its native pixel grid, then use integer joint anchors.
function part(x,y,w,h,W,H){
 const pixels=[]
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
  const k=4*(1536*Math.floor(y+(j+.5)*h/H)+Math.floor(x+(i+.5)*w/W))
  if(source[k+3]<155){pixels.push(-1);continue}
  let best=Infinity,id=0
  palette.forEach((c,l)=>{
   const d=(source[k]-(c>>16))**2+(source[k+1]-(c>>8&255))**2+(source[k+2]-(c&255))**2
   if(d<best){best=d;id=l}
  })
  pixels.push(id)
 }
 return {W,H,pixels}
}
const head=part(121,76,301,373,34,42),body=part(588,102,356,396,43,44),
 arm=part(1125,67,244,424,26,44),leg=part(186,649,198,281,21,30),
 axe=part(623,562,291,404,33,46),hand=part(1161,692,176,198,17,19)
const requestedStrips = process.argv.slice(2)
for (const name of requestedStrips) {
 if (!Object.hasOwn(counts, name)) throw Error('Unknown sprite strip: ' + name)
}
let sheet,width,offset,colors
function dot(x,y,c){
 x=round(x);y=round(y)
 if(x>=0&&x<128&&y>=0&&y<112) sheet.writeUInt32BE(c*256+255,4*(width*y+x+offset))
}
function stamp({W,H,pixels},x,y,a=0,flip=false){
 const s=sin(rad*a),c=cos(rad*a),r=Math.ceil(Math.hypot(W,H)/2)
 x=round(x);y=round(y)
 for(let j=-r;j<=r;j++)for(let i=-r;i<=r;i++){
  const u=Math.floor((c*i+s*j)*(flip?-1:1)+W/2),v=Math.floor(c*j-s*i+H/2)
  if(u<0||v<0||u>=W||v>=H)continue
  const id=pixels[v*W+u]
  if(id>=0)dot(x+i,y+j,colors[id])
 }
}
function line(x,y,X,Y,color,size=1){
 const n=Math.ceil(Math.hypot(x-X,y-Y))+1
 for(let i=0;i<=n;i++)for(let j=0;j<size;j++)for(let k=0;k<size;k++)
  dot(x+(X-x)*i/n+j,y+(Y-y)*i/n+k,color)
}
function arc(x,y,rx,ry,a,b,color,w=1){
 for(let i=a;i<=b;i+=.75)for(let m=0;m<w;m++)
  dot(x+(rx-m)*cos(i*rad),y+(ry-m)*sin(i*rad),color)
}
function slash(t,x,y,r){
 const end=-55+142*t
 for(let j=0;j<260;j++){
  const a=(end-j*.425)*rad
  for(let h=0;h<9*(1-j/260);h+=.45)
   dot(x+(r-h)*cos(a),y+(r-h)*sin(a),h<1?0xff3434:h<4?0xfff7d9:0xff6541)
 }
}
function pose(name,i,n){
 const t=i/(n-1),cycle=i/n*PI*2,move=name.replace(/^Rage/,'').replace('Double','Slash')
 const rage=/^(Rage|Double|Earth)/.test(name)||name==='Transform'&&i>=5
 colors=rage?ragePalette:palette
 let dx=0,dy=0,step=0,lift=0,lean=0,left=0,right=-12,blade=193,reach=0,fall=0,trail=-1
 const prep=move.endsWith('Prepare'),recovery=move.endsWith('Recovery')
 const guardArm = -69, guardAxe = 31, guardReach = 17
 const guarding = ['Idle','Walk','Turn','Transform'].includes(move)
 if(guarding){
  reach=guardReach
  dy=round(-1.6*sin(cycle))
  left=guardArm+4*sin(cycle)
  blade=guardAxe+4*cos(cycle)
 }
 if(move==='Turn'){dx=-4*sin(PI*t);dy=3*sin(PI*t);left=guardArm-6*sin(PI*t);right=12*sin(PI*t)}
 if(move==='Walk'||move.startsWith('Charge')){
  const run=move==='ChargeRun',walk=move==='Walk',v=prep?t:recovery?1-t:1
  step=run||walk?sin(cycle)*(run?11:7):0
  dy=walk?-3*abs(sin(cycle)):v*(run?4-4*abs(sin(cycle)):10)
  dx=(prep?-6:run?6:2)*v;lean=(walk?4:17)*v
  right=(-27-step*2)*v-12
  if(walk){
   left=guardArm+step*.65;blade=guardAxe+step*.7
  }else{
   left=(-57+step*1.6)*v;blade=193-111*v;reach=10*v
  }
 }
 if(move.startsWith('Jump')||move.startsWith('Earth')){
  const earth=move.startsWith('Earth')
  if(prep||move.endsWith('Takeoff')){
   const v=prep?t:1
   dy=prep?10*t:10-9*t;dx=-4*v;lean=-9*v
   left=145*v;right=-12-119*v;blade=193-181*v
   lift=prep?0:10*t;step=prep?0:5*t
  }else{
   const v=recovery?1-t:1
   dy=v*(recovery?10:10+6*sin(PI*t));dx=4*v;lean=13*v
   left=-54*v;right=-12-12*v;blade=193-(earth?68:62)*v;reach=7*v
   if(!recovery) debris(t,65,96,earth?52:45)
  }
 }
 if(move.startsWith('Slash')){
  let v=prep?t:1
  if(prep){left=138*v;blade=193-188*v;lean=-12*v;dx=-5*v;dy=4*v;right=-12-33*v}
  else{
   const p=name==='DoubleAttack'?i%5/4:t
   v=recovery?1-t:1
   left=(recovery?-49:-121+72*p)*v;blade=193+((recovery?131:33+98*p)-193)*v
   lean=14*v;dx=5*v;dy=(recovery?8:4+4*p)*v;reach=12*v
   if(!recovery)trail=p
  }
 }
 if(move==='Hurt'){const v=[.6,1,.7,.2][i];dx=-8*v;lean=-16*v;dy=4*v;left=30*v;right=-42*v}
 if(move==='Death'){fall=[0,.05,.17,.35,.62,.86,1,1][i];dy=fall*16+sin(t*PI)*8;dx=3*fall;lean=fall*88;left=-8*fall;right=-25;blade=193-91*fall}
 if(move==='Transform'){
  const v=sin(t*PI)
  dy=10*sin(t*2*PI);left=guardArm-16*v;right=-12-62*v;blade=guardAxe-12*v;lean=-9*v
  if(v>.01)transformAura(t,v)
 }
 const x=64+dx,y=61+dy
 for(const side of [1,-1]){
  const stride=step*side
  stamp(leg,64+side*12+stride-17*fall,83-max(0,-stride)-lift+3*fall,fall*70-stride*1.7)
 }
 function limb(side,a){
  const sx=x+side*19-lean*.09,sy=y-8+side*fall*3
  const hx=sx-sin(a*rad)*24+(side<0?reach:0),hy=sy+cos(a*rad)*22
  stamp(arm,(sx+hx)/2,(sy+hy)/2-2,a,side>0)
  if(side<0){
   const bx=sin(blade*rad),by=-cos(blade*rad)
   const extent=17*abs(bx)+12*abs(by)
   const grip=guarding?13:Math.min(9,by>0?(109-hy-extent)/by-11:9)
   stamp(axe,hx+bx*grip,hy+by*grip,blade)
   stamp(hand,hx+sin(a*rad)*4,hy-cos(a*rad)*4,a)
  }
 }
 limb(1,right)
 stamp(body,x,y,lean)
 limb(-1,left)
 stamp(head,x+3+sin(lean*rad)*21,y-21*cos(lean*rad)-3,fall*80)
 if(trail>=0)slash(trail,72,58,50)
}
function transformAura(t,strength){
 const baseY=96
 const outer=30+19*strength
 arc(64,baseY,outer,8*strength,0,360,0x982130,2)
 arc(64,baseY,outer-3,6*strength,10,145,0xff6141)
 for(let j=0;j<18;j++){
  const angle=j*2.4
  const rise=(t*2+j*.37)%1
  const x=64+cos(angle)*outer
  const y=baseY-rise*63*strength
  const height=2+7*strength*(1-rise)
  line(x,y,x+cos(angle)*4,y-height,0xb92536,2)
  if(strength>.4)dot(x+1,y,0xff9651)
 }
}
function debris(t,x,y,r){
 for(let j=0;j<14;j++){
  const X=x+cos(j*4)*r*(.5+t*.5),Y=y-abs(sin(j*7))*sin(t*PI)*20
  line(X,Y,X+cos(j*4)*3,Y-3,0x713d2e,3);line(X,Y,X+cos(j*4)*3,Y-3,0xffbf77)
 }
}
function effect(name,i,n){
 const t=i/(n-1)
 if(name==='FXSlash')slash(t,54,56,24)
 if(name==='FXLock'){
  const r=17-4*t
  arc(64,56,r,r,0,360,0xff322b,2)
  for(let a=0;a<4;a++)line(64+9*cos(a*PI/2),56+9*sin(a*PI/2),64+21*cos(a*PI/2),56+21*sin(a*PI/2),0xffc755,2)
 }
 if(name==='FXAura'||name==='FXTransform'){
  for(let j=0;j<14;j++){
   const v=(j*.39+i/n)%1,x=64+sin(j*4)*19
   line(x,70,x+3,70-32*v,0xcb1b28,3);line(x,70,x+2,70-25*v,0xff7034,2)
  }
  arc(64,69,20,5,0,360,0xffcf65,2)
 }
 if(name==='FXRock'){
  const r=9+4*t
  for(let y=-15;y<=15;y++)for(let x=-15;x<=15;x++){
   const d=max(abs(x),abs(y),abs(x+y)*.7,abs(x-y)*.75)
   if(d<r)dot(x+64,y+56,d>r-2?0x25151c:y>x*.35+3?0x5a3330:x-y>8?0x985037:x+y< -5?0xffb169:0xbb7549)
  }
 }
 if(name==='FXWave'){
  for(let j=0;j<4;j++){
   const x=46+j*9,h=7+abs(sin(t*PI+j))*12
   for(let k=0;k<10;k++)line(x+k,63,x+10,63-h,k===0?0xffd279:k<4?0xf67a36:k<8?0x96382b:0x411f24)
  }
 }
 if(name==='FXLanding'||name==='FXRockImpact'){
  const r=(name==='FXLanding'?29:19)*(.4+.6*t)
  arc(64,60,r,r*.4,0,360,0xff9b4a,3-2*t);debris(t,64,60,r)
 }
}
for(const [name,n] of Object.entries(counts)){
 if(requestedStrips.length&&!requestedStrips.includes(name))continue
 width=128*n;sheet=Buffer.alloc(width*112*4)
 for(let i=0;i<n;i++){
  offset=i*128
  if(name.startsWith('FX'))effect(name,i,n)
  else pose(name,i,n)
  for(let y=0;y<112;y++)for(let x=0;x<128;x++)
   if((!x||x===127||!y||y===111)&&sheet[4*(width*y+offset+x)+3]){throw Error([name,i,x,y])}
 }
 run('magick',['-size',width+'x112','-depth','8','rgba:-','-strip','PNG32:'+dir+name+'.png'],{input:sheet})
}
