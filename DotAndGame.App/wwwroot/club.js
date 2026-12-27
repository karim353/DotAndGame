window.club=(()=>{
 let ctx,fx=0,music=0,beat=0,still=false;
 function tone(f,d,g,type='sine',offset=0){
   if(!ctx||!g)return;
   const o=ctx.createOscillator(),v=ctx.createGain(),t=ctx.currentTime+offset;
   o.type=type;o.frequency.value=f;
   v.gain.setValueAtTime(.00001,t);v.gain.exponentialRampToValueAtTime(g,t+.018);
   v.gain.exponentialRampToValueAtTime(.00001,t+d);
   o.connect(v).connect(ctx.destination);o.start(t);o.stop(t+d);
 }
 function sound(kind){
   const f={Draw:580,Deal:300,Play:390,Counter:145,Destroy:91,Time:920,Magic:660,Victory:523,Turn:440,Join:350,Error:120,Enter:500,Click:330}[kind]||240;
   tone(f,.23,fx*.0012,'triangle');
   if(kind==='Victory'||kind==='Magic'||kind==='Join') [1.25,1.5,2].forEach((n,i)=>tone(n*f,.65,fx*.0009,'sine',.12*(i+1)));
 }
 document.addEventListener('pointerdown',()=>{
   ctx??=new AudioContext();ctx.resume();sound('Click');
 });
 setInterval(()=>{
   if(!music||!ctx)return;
   const root=[146.83,116.54,174.61,130.81][Math.floor(beat/8)%4];
   if(beat%4===0) tone(root/2,2.9,music*.0016);
   tone(root*[1,1.5,2,2.4,3,2,1.5,2][beat%8],1.45,music*.00058);
   beat++;
 },470);
 function event(kind){
   sound(kind);
   if(still||matchMedia('(prefers-reduced-motion:reduce)').matches)return;
   const target={Draw:'.deck',Play:'.myzone',Counter:'.stack',Destroy:'.stable',Discard:'.piles button:nth-child(3)',Steal:'.stable',Bounce:'.stable',Search:'.deck',Magic:'.felt',Turn:'.top strong',Deal:'.deck',Enter:'.myzone'}[kind];
   if(!target)return;
   if(kind==='Steal'||kind==='Bounce'){
     document.querySelectorAll('.stable').forEach(row=>row.animate(
       [{translate:'0 -8px',filter:'brightness(1.7)'},{translate:'0 0',filter:'none'}],{duration:480}));
     return;
   }
   requestAnimationFrame(()=>document.querySelector(target)?.animate({
     transform:kind==='Draw'?['translateY(0)','translateY(18px) rotate(6deg)','none']:kind==='Deal'?['rotate(-15deg)','rotate(15deg)','none']:['scale(.96)','scale(1.05)','scale(1)'],
     filter:['brightness(1)','brightness(1.7)','brightness(1)']
   },{duration:480,easing:'ease-out'}));
 }
 return {sound,event,setup:(a,b,c)=>{fx=a;music=b;still=c;document.body.classList.toggle('still',c)}};
})();
// В WebKit клик по кнопке может оставить фокус за пределами стола.
document.addEventListener("click", event => {
 const card = event.target.closest?.(".table .held, .table .stable button, .table .stack");
 if (card && document.activeElement !== card) card.focus({preventScroll:true});
}, true);
document.addEventListener("keydown", event => {
 if (event.key !== "Escape" || event.repeat || event.defaultPrevented || document.querySelector(".veil")) return;
 document.querySelector(".table .inspection")?.click();
});
// Видимая копия следует за указателем. Решение о ходе остаётся у GameTable.
let dragPreview;
function endDragPreview(){
 dragPreview?.remove();
 dragPreview=null;
}
document.addEventListener("dragstart",e=>{
 const card=e.target.closest?.(".held.playable");
 if(!card||!e.dataTransfer)return;
 e.dataTransfer.setData("text/plain",card.dataset.card);
 e.dataTransfer.effectAllowed="move";
 if(document.body.classList.contains("still"))return;
 endDragPreview();
 dragPreview=card.querySelector(".face").cloneNode(true);
 dragPreview.classList.add("drag-preview");
 document.body.append(dragPreview);
 e.dataTransfer.setDragImage(document.createElement("canvas"),0,0);
 positionPreview(e);
});
function positionPreview(e){
 if(dragPreview)dragPreview.style.translate=e.clientX+"px "+e.clientY+"px";
}
document.addEventListener("dragover",positionPreview);
document.addEventListener("dragend",endDragPreview);
document.addEventListener("drop",endDragPreview);
window.addEventListener("blur",endDragPreview);
club.testDraw=()=>document.querySelector(".deck").click();
club.layout=()=>JSON.stringify({width:innerWidth,height:innerHeight,broken:[...document.images].filter(i=>i.complete&&!i.naturalWidth).length,out:[...document.querySelectorAll("button:not(.held),input,select")].filter(b=>b.getBoundingClientRect().right>innerWidth+1).length});
club.testDrag=async (card,target)=>{
 const button=document.querySelector("[data-card=\""+card+"\"]"), seat=document.querySelectorAll(".seat")[target];
 const dataTransfer=new DataTransfer();
 const send=(node,type)=>node.dispatchEvent(new DragEvent(type,{bubbles:true,cancelable:true,dataTransfer}));
 send(button,"dragstart");await new Promise(r=>setTimeout(r,200));send(seat,"dragover");send(seat,"drop");send(button,"dragend");
};
club.testPortrait=()=>document.querySelector(".avatars button:last-child").click();
club.testSeat=()=>document.querySelectorAll(".seat")[1].click();
club.closeSeat=()=>document.querySelector(".player-detail button").click();
club.testTarget=async (card,target)=>{
 document.querySelector('.held[data-card="'+card+'"]').click();
 const seat=document.querySelectorAll(".seat")[target];
 for(let i=0;i<60;i++){
   if(seat.classList.contains("valid")){
     seat.querySelector(".portrait-art").click();
     return;
   }
   await new Promise(resolve=>setTimeout(resolve,50));
 }
 throw new Error("Портрет цели не подсвечен");
};
