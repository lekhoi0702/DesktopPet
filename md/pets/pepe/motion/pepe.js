"use strict";
const $=id=>document.getElementById(id), stage=$("stage"), c=stage.getContext("2d");
const art={}, names={
wall:"Co gối|Vươn tay|Duỗi thân|Đạp chân|Bật lên|Bắt mép|Thu gối|Bám lại|Tuột tay",
climb:"Với lên|Tay phải|Đổi trụ|Treo người|Kéo cằm|Gác gối|Đung đưa|Chới với|Rơi",
jump:"Nhìn xuống|Lấy đà|Đạp đất|Vươn dài|Đỉnh nhảy|Hạ chân|Chạm đất|Giảm chấn|Ăn mừng",
fall:"Vấp|Loạng choạng|Chúi đầu|Nằm bẹp|Choáng|Xoa má|Chống tay|Quỳ gối|Phủi áo",
walk:"Đứng suy|Khởi bước|Sải chân|Dồn lực|Qua trụ|Nhấc gối|Đổi chân|Bước qua|Phanh",
rest:"Gãi đầu|Hạ người|Ôm gối|Chống cằm|Thở dài|Ngáp|Gật gù|Ngủ cuộn|Vươn vai",
mood:"Bẽn lẽn|Cười lớn|Hoài nghi|Giận dỗi|Sửng sốt|Mếu|Khóc òa|Che mặt|Thả tim",
touch:"Tò mò|Được xoa|Má hồng|Bị nhấc|Giãy giụa|Dỗi|Vẫy chào|Rón rén|Phóng lưỡi",
play:"Cắn cơm|Nhai|Uống nước|Ôm bóng|Lấy đà|Đá bóng|Soi gương|Tủi thân|Lau mắt"
};
const actions={
crawl:["Bò dọc","wall",6900],hop:["Bật leo","wall",4900],hang:["Đu mép","climb",5400],slip:["Tuột tay","wall",3400],
drop:["Rơi tự do","climb",3600],jump:["Nhảy xa","jump",2550],walk:["Đi bộ","walk",4900],fall:["Vấp té","fall",3750],
stand:["Đứng suy","walk",5000,"w1 r1 w1 t1 w1"],sit:["Ngồi nghỉ","rest",5200,"w1 r2 r3 r4 r5 r4 r3 r2 w1"],
sleep:["Ngủ gật","rest",7600,"r3 r6 r7 r8 r8 r8 r9 r3"],pet:["Vuốt ve","touch",3700,"t1 t2 t3 m1 m9 w1"],
drag:["Nhấc áo","touch",4400],mood:["Cảm xúc","mood",8100,"m1 m2 m3 m4 m5 m6 m7 m8 m9"],
cry:["Soi gương","play",5400,"p7 p7 m5 p8 p8 p9 m6 w1"],food:["Ăn uống","play",4900,"p1 p2 p1 p2 p3 p3 m1"],
ball:["Chơi bóng","play",3400,"p4 p5 p4 p6 m2"],hunt:["Bắt trỏ","touch",3400,"t1 t8 t8 t9 t8 m3 t7"],
hello:["Chào bạn","touch",3000,"t7 t7 m1 m9"],sulk:["Dỗi","mood",4500,"m3 m4 m3 m6 m8 m1"]
};
const shorthand={w:"walk",r:"rest",p:"play",m:"mood",t:"touch"};
const clamp=t=>Math.max(0,Math.min(1,t)),ease=t=>clamp(t)**2*(3-2*clamp(t)),mix=(a,b,t)=>a+(b-a)*t;
const floor=530, win={x:200,y:178,w:440,h:278};
let action="crawl",time=0,paused=false,mirror=false,manual=0,grab=null,lastBox={},lost=null,activeSheet="",lastStamp=0;
const images=Object.keys(frames).map(id=>{let img=art[id]=new Image();img.src=id+".png";return img.decode()});
function rect(x,y,w,h,r,color){c.fillStyle=color;c.beginPath();c.roundRect(x,y,w,h,r);c.fill()}
function oval(x,y,a,b,color){c.beginPath();c.ellipse(x,y,a,b,0,0,Math.PI*2);c.fillStyle=color;c.fill()}
function path(d,color,line="#132d12",weight=2){let p=new Path2D(d);c.fillStyle=color;c.fill(p);if(weight){c.strokeStyle=line;c.lineWidth=weight;c.stroke(p)}}
function text(str,x,y,size=16,color="#425b6f"){c.font="600 "+size+"px Segoe UI, sans-serif";c.fillStyle=color;c.fillText(str,x,y)}
function background(hidden){
 const sky=c.createLinearGradient(0,0,0,560);sky.addColorStop(0,"#aed8f1");sky.addColorStop(1,"#f7faf3");rect(0,0,840,560,0,sky);
 oval(708,75,37,37,"#fff3bc");
 for(let x of [32,310,735]){oval(x,93,80,16,"#ffffff8c");oval(x+5,79,37,22,"#ffffff8c")}
 oval(130,574,430,124,"#add6b1");oval(740,570,410,110,"#95c5aa");rect(0,floor,840,30,0,"#6c9f88");
 if(hidden)return;
 const {x,y,w,h}=win;
 rect(x-3,y+5,w+6,h+6,14,"#38597620");rect(x,y,w,h,12,"#fffefa");rect(x,y,w,41,[12,12,0,0],"#294d56");
 for(let i=0;i<3;i++)oval(x+20+18*i,y+21,5,5,["#ff977f","#ffe293","#8dd9ac"][i]);
 text("DesktopPet",x+84,y+27,16,"#fff");text("×",x+w-28,y+28,23,"white");
 rect(x+26,y+68,62,62,17,"#e1efd6");c.drawImage(art.mood,...frames.mood[0],x+40,y+70,34,57);
 text("Pepe",x+105,y+95,22,"#274f46");text("Ếch Suy",x+105,y+118,15);
 for(let i=0;i<3;i++)rect(x+26,y+159+i*28,[w-60,w-120,w-191][i],10,5,"#e6eeeb");
}
function pose(id,n,x,y,s=.39,flip=false,ax=.5,ay=1){
 const box=frames[id][n-1],w=box[2]*s,h=box[3]*s;
 c.save();c.translate(x,y);if(flip)c.scale(-1,1);
 c.drawImage(art[id],...box,-ax*w,-ay*h,w,h);c.restore();
 lastBox={x:x-(flip?1-ax:ax)*w,y:y-ay*h,w,h};caption(names[id].split("|")[n-1],id,n);
}
function caption(title,id,n){
 $("caption").textContent=actions[action][0]+"  /  "+title;
 const cards=$("gallery").children;
 for(let i=0;i<cards.length;i++){
 const value=String(activeSheet===id&&i+1===n);
 if(cards[i].getAttribute("aria-pressed")!==value)cards[i].setAttribute("aria-pressed",value)}
}
function gallery(id){
 activeSheet=id;$("gallery").replaceChildren();$("sheet").href=id+".png";
 $("label").textContent=actions[action][0]+" · 9 tư thế";
 frames[id].forEach((box,i)=>{
 const button=document.createElement("button"),a=document.createElement("canvas");a.width=200;a.height=200;
 let s=190/Math.max(box[2],box[3]);a.getContext("2d").drawImage(art[id],...box,100-box[2]*s/2,196-box[3]*s,box[2]*s,box[3]*s);
 button.append(a,names[id].split("|")[i]);button.onclick=()=>{manual=i+1;stop(true)};$("gallery").append(button);
 });
}
// Opposite limbs move together. Each pad is fixed in window space during its support phase.
function crawl(edge,cy,step,dir){
 let k=Math.floor(step),u=step-k, sway=Math.cos(step*Math.PI)*4;
 const cx=edge+dir*58+sway, body=cy+Math.sin(u*Math.PI)*3;
 c.save();c.translate(cx,body);c.lineCap="round";c.lineJoin="round";
 function limb(side,arm){
 const parity=(side===1)===arm?0:1;
 const moving=k%2===parity;
 const lift=moving?Math.sin(Math.PI*u):0;
 const advance=moving?2*ease(u)-u:1-u;
 const px=edge-cx+side*((arm?48:36)+lift*6);
 const py=cy-body+(arm?-42:56)-advance*21;
 const x0=side*(arm?27:18),y0=arm?-2:30;
 const jx=side*(arm?56:49),jy=arm?(py+y0)/2+11:23+py*.14;
 for(const [color,width] of [["#17320f",arm?17:22],[side<0?"#36862c":"#48a336",arm?13:18]]){
 c.lineWidth=width;c.strokeStyle=color;c.beginPath();c.moveTo(x0,y0);c.lineTo(jx,jy);c.lineTo(px,py);c.stroke()}
 c.save();c.translate(px,py);c.scale(side,arm?1:-1);
 for(let j=-1;j<=1;j++){
 for(const [color,width] of [["#17320f",8],["#59ac3b",4.5]]){
 c.strokeStyle=color;c.lineWidth=width;c.beginPath();c.moveTo(j*3,0);c.lineTo(j*8,-10+Math.abs(j)*3);c.stroke()}}
 oval(0,0,7,6,"#469b2d");c.restore()
 }
 for(let side of [-1,1]){limb(side,false);limb(side,true)}
 path("M-22 -14 Q-40 -14 -43 3 L-31 9 L-29 29 Q0 43 29 29 L31 9 L43 3 Q40 -14 22 -14Z","#1844bf");
 path("M-31 -12L-23 0L0 10L23 0L31 -12Z","#fff8ea","#17284a",1);
 for(let side of [-1,1]){c.save();c.scale(side,1);path("M30 6L42 0L44 5L31 11Z","#fff","#17284a",1);c.restore()}
 c.rotate(.045*sway);
 path("M-41 -27 Q-45 -44 -30 -49 Q-19 -77 1 -57 Q21 -77 33 -47 Q51 -27 35 -15 Q8 -3 -24 -11 Q-37 -14 -41 -27Z","#449e30");
 path("M-39 -27 Q-22 -7 26 -19 Q34 -21 40 -28 Q38 -12 15 -11 Q-32 -4 -39 -27Z","#307a25",null,0);
 oval(15,-55,7,3,"#78bf55");c.restore();
 lastBox={x:cx-64,y:body-80,w:128,h:150};
 caption(k%2===0?"Tay phải và chân trái vươn lên":"Tay trái và chân phải vươn lên","wall",k%2===0?2:4)
}
function perched(x,dir,t){
 const y=win.y;
 if(t<.22)pose("climb",4,x,y,.38,dir<0,.5,.035);
 else if(t<.49)pose("climb",5,x,y,.38,dir<0,.5,.32);
 else if(t<.75)pose("climb",6,x+dir*26,y,.38,dir<0,.5,.57);
 else pose("climb",7,x+dir*52,y,.38,dir<0,.5,.66);
}
function wall(t){
 const d=mirror?-1:1,e=mirror?win.x+win.w:win.x;
 const high=win.y+65,low=win.y+win.h-26;
 if(action==="hang"){perched(e+d*95,d,t);return}
 if(t>=.72){perched(e+d*(action==="crawl"?58:12),d,(t-.72)/.28);return}
 const f=t/.72;
 if(action==="crawl"){
 const step=f*6;
 crawl(e,high+126-step*21,step,d);return
 }
 const cycle=f*3,i=Math.floor(cycle),u=cycle-i;
 const y=mix(low,high,(i+ease((u-.22)/.5))/3);
 const n=u<.2?1:u<.3?4:u<.42?3:u<.6?5:u<.72?6:u<.84?7:8;
 const gap=22*Math.sin(Math.PI*clamp((u-.32)/.32));
 pose("wall",n,e-d*gap,y,.38,d===1,.05,.5)
}
function tumble(t,x,feet){
 const phase=clamp(t/.31),base=feet+(floor-feet)*phase*phase;
 if(t<.31)pose("climb",9,x,base);
 else{
 const f=(t-.31)/.69;
 const n=f<.13?4:f<.32?5:f<.52?6:f<.65?7:f<.82?8:9;
 pose("fall",n,x,floor);
 }
}
function draw(){
 const t=time/actions[action][2], d=mirror?-1:1,e=mirror?win.x+win.w:win.x;
 c.setTransform(2,0,0,2,0,0);
 background(action==="drop"&&!manual);
 if(grab?.kind==="pet"&&grab.moved){pose("touch",4+Math.floor(performance.now()/400)%3,grab.x,grab.y,.39,false,.82,.2);return}
 if(manual){pose(activeSheet,manual,420,485,.93,mirror);return}
 if(["crawl","hop","hang"].includes(action)){wall(t);return}
 if(action==="drop"){tumble(t,lost?.x??420,lost?.y??win.y+36);return}
 if(action==="slip"){
 const x=lost?.x??e-d*41,y=lost?.y??win.y+155;
 if(t<.25)pose("wall",9,x-d*8,y+25*ease(t*4),.37,d===1);
 else tumble((t-.25)/.75,x-d*18,Math.min(floor,y+25));
 return
 }
 if(action==="walk"){
 const f=clamp((t-.09)/.8),n=t<.05?1:t<.09?2:t<.89?3+Math.floor(f*36)%6:t<.95?9:1;
 pose("walk",n,mix(735,115,f),floor,.41);return
 }
 if(action==="jump"){
 const f=clamp((t-.22)/.43),n=t<.12?1:t<.22?2:t<.29?3:t<.4?4:t<.48?5:t<.62?6:t<.65?7:t<.76?8:9;
 pose("jump",n,mix(680,160,f),floor-4*198*f*(1-f));return
 }
 if(action==="fall"){
 const n=t<.09?1:t<.16?2:t<.24?3:t<.36?4:t<.5?5:t<.65?6:t<.75?7:t<.86?8:9;
 pose("fall",n,535-195*ease(t/.25),floor-(n===3?34:0));return
 }
 if(action==="drag"){
 if(t<.53)pose("touch",t<.13?4:t<.32?5:6,360+100*Math.sin(5*t),floor-255*ease(t/.32));
 else tumble((t-.53)/.47,407,275);
 return
 }
 const seq=actions[action][3].split(" "),key=seq[Math.min(seq.length-1,Math.floor(t*seq.length))];
 pose(shorthand[key[0]],Number(key[1]),420,floor,.43)
}
function stop(value){paused=value;$("pause").textContent=paused?"Tiếp tục":"Tạm dừng"}
function select(id,point=null){
 action=id;manual=0;time=0;lost=point;stop(false);
 for(const el of $("controls").children)el.setAttribute("aria-pressed",el.dataset.id===id);
 gallery(actions[id][1]);draw()
}
function frame(ts){
 if(!paused&&!grab)time=(time+Math.min(60,ts-lastStamp)*Number($("speed").value))%actions[action][2];
 lastStamp=ts;$("seek").value=time/actions[action][2]*1000;draw();requestAnimationFrame(frame)
}
function coords(ev){
 const box=stage.getBoundingClientRect();return {x:(ev.clientX-box.left)*840/box.width,y:(ev.clientY-box.top)*560/box.height}
}
function current(){return {x:Math.min(740,Math.max(100,lastBox.x+lastBox.w/2)),y:Math.min(floor,lastBox.y+lastBox.h)}}
Promise.all(images).then(()=>{
 for(const [id,[title]] of Object.entries(actions)){
 const b=document.createElement("button");b.dataset.id=id;b.textContent=title;b.onclick=()=>select(id);$("controls").append(b)
 }
 $("pause").onclick=()=>{manual=0;stop(!paused)};
 $("again").onclick=()=>select(action);
 $("seek").oninput=ev=>{manual=0;time=Number(ev.target.value)/1000*actions[action][2];stop(true)};
 $("side").onclick=()=>{mirror=!mirror;select(["crawl","hop","hang"].includes(action)?action:"crawl")};
 $("drop").onclick=()=>select("drop",current());
 $("slip").onclick=()=>select("slip",["crawl","hop","hang"].includes(action)?current():null);
 stage.onpointerdown=ev=>{
 const {x,y}=coords(ev),b=lastBox;
 if(x>=b.x&&x<=b.x+b.w&&y>=b.y&&y<=b.y+b.h)grab={kind:"pet",x,y,x0:x,y0:y};
 else if(action!=="drop"&&x>=win.x&&x<=win.x+win.w&&y>=win.y&&y<=win.y+41){
 if(x>win.x+win.w-42){select("drop",current());return}
 grab={kind:"window",dx:x-win.x,dy:y-win.y}
 }
 if(grab)stage.setPointerCapture(ev.pointerId)
 };
 stage.onpointermove=ev=>{
 if(!grab)return;
 const {x,y}=coords(ev);
 if(grab.kind==="window"){win.x=Math.max(125,Math.min(275,x-grab.dx));win.y=Math.max(120,Math.min(210,y-grab.dy))}
 else {grab.moved ||= Math.hypot(x-grab.x0,y-grab.y0)>5;grab.x=Math.max(112,Math.min(813,x));grab.y=Math.max(35,Math.min(410,y))}
 };
 stage.onpointerup=()=>{
 if(grab?.kind==="pet"){
 const point=current();if(grab.moved)select("drop",point);else select("pet")
 }
 grab=null
 };
 stage.onpointercancel=()=>{grab=null};
 select("crawl");requestAnimationFrame(frame)
}).catch(err=>{$("caption").textContent=err.message})

