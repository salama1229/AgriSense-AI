(()=>{
const el=id=>document.getElementById(id), ar=document.documentElement.lang==='ar', t=(a,b)=>ar?a:b;
const keys=['temperature','humidity','soil'], units=['°C','RH %','ADC'];
const period=el('period')||el('defaultPeriod'), metric=el('metric');
let data, page=0, request=0;
const fmt=n=>n==null?'—':String(+n.toFixed(2));
const date=n=>new Date(n).toLocaleString(ar?'ar-EG':'en-GB');
function table(id,rows){
  el(id).replaceChildren(...rows.map(values=>{
    const tr=document.createElement('tr');
    for(const v of values) tr.insertCell().textContent=v;
    return tr;
  }));
}
function render(){
  if(!data)return;
  const {latest,rows,state,checked}=data;
  const age=latest?Math.floor((Date.now()-latest.time)/1000):0;
  el('status').textContent=(state==='setup'?t('لم يُربط مصدر البيانات بعد','Data source not configured'):
    state==='error'?t('تعذرت المزامنة','Sync failed'):
    !latest?t('لا توجد قياسات خلال أسبوع','No measurements this week'):
    age>120?t('قراءات قديمة','Stale readings'):t('قياسات حديثة','Recent readings'))
    +' · '+(data.plant||data.device)+(checked?' · '+t('آخر مزامنة ','Last sync ')+date(checked):'');
  if(el('stamp'))el('stamp').textContent=latest?date(latest.time)+' · '+age+t(' ثانية',' s'):t('بانتظار أول قياس','Waiting for first measurement');
  document.querySelectorAll('.sensors b').forEach((b,i)=>b.textContent=fmt(latest?.[keys[i]]));
  if(el('export'))el('export').hidden=!rows.length;
  if(el('rows')){
    const pages=Math.max(1,Math.ceil(rows.length/30));
    page=Math.min(page,pages-1);
    table('rows',rows.slice(Math.max(0,rows.length-30*(page+1)),rows.length-30*page).reverse()
      .map(r=>[new Date(r.time).toISOString(),...keys.map(k=>fmt(r[k]))]));
    el('page').textContent=rows.length?(page+1)+' / '+pages:t('لا توجد قراءات','No readings');
    el('prev').disabled=!page;el('next').disabled=page+1>=pages;
  }
  if(el('stats'))table('stats',keys.map((k,i)=>{
    const v=rows.map(r=>r[k]).filter(Number.isFinite);
    return [units[i],v.length,...(v.length?[Math.min(...v),v.reduce((a,b)=>a+b,0)/v.length,Math.max(...v)].map(fmt):['—','—','—'])];
  }));
  draw();
}
function draw(){
  if(!metric||!data)return;
  const c=el('plot'),k=keys[metric.selectedIndex],v=data.rows.map(r=>r[k]).filter(Number.isFinite);
  c.hidden=!v.length;
  el('empty').textContent=v.length?t('الفواصل تشير إلى قياسات مفقودة','Breaks indicate missing measurements'):t('لا توجد قيم لهذا المقياس في الفترة المحددة','No values for this period');
  if(!v.length)return;
  const w=c.clientWidth,h=275,d=devicePixelRatio;
  c.width=w*d;c.height=h*d;
  const g=c.getContext('2d');g.scale(d,d);
  const hi=Math.max(...v)+1,lo=Math.min(...v)-1,end=data.rows.at(-1).time+30000,span=Math.max(60000,end-data.rows[0].time+30000);
  g.fillStyle=getComputedStyle(c).color;
  for(let i=0;i<=4;i++){
    g.fillText(fmt(hi-(hi-lo)*i/4),1,24+i*54);
    g.globalAlpha=.16;g.fillRect(46,20+i*54,w-50,1);g.globalAlpha=1;
  }
  for(let i=0;i<=2;i++)g.fillText(new Date(end-span+i*span/2).toLocaleString('en-GB',span>86400000?{day:'numeric',month:'short'}:{hour:'2-digit',minute:'2-digit'}),45+(w-90)*i/2,260);
  g.strokeStyle=g.fillStyle=getComputedStyle(c).getPropertyValue('--accent');g.lineWidth=2;
  let last=0;
  for(const r of data.rows){
    if(r[k]==null){last=0;continue}
    const x=46+(w-52)*(1+(r.time-end)/span),y=20+216*(hi-r[k])/(hi-lo);
    if(r.time-last>90000){g.moveTo(x,y);g.fillRect(x-1,y-1,3,3)}else g.lineTo(x,y);
    last=r.time;
  }
  g.stroke();
  el('empty').textContent=date(data.rows[0].time)+' — '+date(data.rows.at(-1).time)+' · '+el('empty').textContent;
}
async function sync(){
  const id=++request,url='/api/readings?hours='+(period?.value||1);
  try{
    const res=await fetch(url,{signal:AbortSignal.timeout(10000)});
    if(res.status===401){location.replace('/login');return}
    if(res.status===403){el('status').textContent=t('لا يوجد جهاز مرتبط بحسابك. اربط جهازك من صفحة الأجهزة.','Pair a station on Devices');if(data)location.reload();return}
    if(!res.ok)throw Error();
    const next=await res.json();
    if(id!==request)return;
    data=next;
    if(el('station'))el('station').textContent=next.plant||next.device;
    if(el('calibration'))el('calibration').textContent=next.percent==null?t('رطوبة التربة النسبية غير متاحة','Relative moisture unavailable'):t('رطوبة التربة النسبية ','Relative soil moisture ')+next.percent+'%';
    if(el('export'))el('export').href=url+'&csv=true&device='+encodeURIComponent(next.device);
    render();
  }catch{if(id===request)el('status').textContent=t('تعذر تحديث الصفحة','Refresh failed')}
}
if(period){
  period.value=localStorage.period||'168';
  period.onchange=()=>{page=0;if(period.id==='defaultPeriod')localStorage.period=period.value;sync()};
}
if(metric){metric.onchange=draw;window.onresize=draw;el('theme').addEventListener('click',()=>requestAnimationFrame(draw))}
if(el('prev')){el('prev').onclick=()=>{page--;render()};el('next').onclick=()=>{page++;render()}}
sync();
setInterval(sync,60000);
const hub=new signalR.HubConnectionBuilder().withUrl('/station').withAutomaticReconnect().build();
function offline(){el('live').textContent=t('إعادة الاتصال','Reconnecting')}
function online(){el('live').textContent=t('متصل بالموقع','Website connected');sync()}
async function start(){try{await hub.start();online()}catch{offline();setTimeout(start,5000)}}
hub.on('Sync',sync);hub.onreconnecting(offline);hub.onreconnected(online);hub.onclose(start);start();
})();
