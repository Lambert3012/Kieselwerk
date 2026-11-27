// Economy model of Kieselwerk: greedy player, reports pacing.
const P=require(process.env.PF||'./balance-params.js');
function run(par,verbose){
 const st={money:0,sold:0,earned:0,up:{},cnt:{},lv:{}};
 for(const k in par.MT){st.cnt[k]=0;st.lv[k]=0}
 const U=k=>st.up[k]||0;
 const price=()=>par.BASE*(1+.25*U('trade'))*(U('sieb')?2:1)*(1+.5*U('shake'))*(1+.3*U('press'))*(1+.1*U('silo'))*(1+.2*U('polish'))*(1+.25*U('wash'))*(1+.1*U('market'));
 const tech=k=>par.TECH**st.lv[k];
 function machRate(){let r=0;for(const k in par.MT)r+=st.cnt[k]*par.MT[k].r*tech(k)*(1.1**U('crew'));return r}
 function handRate(){const cap=10*1.9**U('bin'),n=Math.min(cap,par.SHOV[U('shov')][1]*(1+.15*U('wide'))*(1+.05*U('crit'))),cd=.32*.85**U('pow');
   const t=Math.ceil(cap/n)*cd+par.WALK/(1+.15*U('shoes'));let r=cap/t;if(U('magnet'))r+=2**(U('magnet')-1)*(1+.3*U('magnet'))/1.2;return r*par.HANDEFF}
 const income=()=>(handRate()*(1+.2*U('hand'))+machRate())*price();
 const opts=[];
 for(const n of par.TREE)opts.push({id:n.id,kind:'up',max:n.max,cost:l=>n.cost(l)});
 for(const k in par.MT){const M=par.MT[k];opts.push({id:'m_'+k,kind:'m',k,max:1e9,cost:c=>M.c*M.f**c});
   opts.push({id:'lv_'+k,kind:'lv',k,max:15,cost:l=>M.c*par.TECHCOST*par.TECHF**l,req:()=>st.cnt[k]>0})}
 const lvl=o=>o.kind==='up'?U(o.id):o.kind==='m'?st.cnt[o.k]:st.lv[o.k];
 const apply=(o,d)=>{if(o.kind==='up')st.up[o.id]=U(o.id)+d;else if(o.kind==='m')st.cnt[o.k]+=d;else st.lv[o.k]+=d};
 let t=0,last=0,gaps=[],log=[],firsts={},maxGap=0,maxGapAt='';
 const marks=[250,250e3,1e6,1e7,1e8];const markT={};const snaps=[600,1800,3600,7200,4*3600,6*3600,8*3600,10*3600,12*3600];const snap=[];
 while(t<par.TMAX){
   const inc=income();let best=null,bs=Infinity;
   for(const o of opts){const l=lvl(o);if(l>=o.max)continue;if(o.req&&!o.req())continue;const c=o.cost(l);
     apply(o,1);const d=income()-inc;apply(o,-1);if(d<=1e-9)continue;
     const sc=Math.max(0,c-st.money)/inc+c/d;if(sc<bs){bs=sc;best={o,c}}}
   if(!best)break;
   const wait=Math.max(0,(best.c-st.money)/inc);t+=wait;st.money+=wait*inc;st.earned+=wait*inc;st.sold+=wait*(handRate()+machRate());
   for(const m of marks)if(!markT[m]&&st.earned>=m)markT[m]=t;
   while(snaps.length&&t>=snaps[0]){snaps.shift();snap.push({t:fmtT(t),'€/s':inc.toPrecision(3),'€/Kiesel':price().toPrecision(3),'Kiesel/s':(handRate()+machRate()).toPrecision(3),verkauft:st.sold.toPrecision(3),maschinen:Object.values(st.cnt).reduce((a,b)=>a+b,0)})}
   st.money-=best.c;apply(best.o,1);
   const gap=t-last;if(gap>maxGap&&t>60){maxGap=gap;maxGapAt=best.o.id+'@'+fmtT(t)}gaps.push([t,gap]);last=t;
   if(best.o.kind==='m'&&!firsts[best.o.k])firsts[best.o.k]=t;
   if(verbose)log.push(fmtT(t)+'  '+best.o.id+' lv'+lvl(best.o)+'  '+best.c.toFixed(2)+'€  inc '+income().toFixed(2)+'€/s');
   if(st.sold>25e6){firsts.empty=t;break}
 }
 const per=(a,b)=>gaps.filter(g=>g[0]>=a&&g[0]<b).map(g=>g[1]);
 const med=a=>{a=a.slice().sort((x,y)=>x-y);return a.length?a[a.length>>1]:0};
 return{snap,firsts,markT,maxGap,maxGapAt,log,gapStats:[[0,600],[600,3600],[3600,3*3600],[3*3600,8*3600]].map(([a,b])=>({von:fmtT(a),n:per(a,b).length,median:med(per(a,b)).toFixed(0),max:Math.max(0,...per(a,b)).toFixed(0)}))}
}
function fmtT(s){s=Math.round(s);return Math.floor(s/3600)+'h'+String(Math.floor(s%3600/60)).padStart(2,'0')+'m'+String(s%60).padStart(2,'0')}
const r=run(P,process.argv[2]==='v');
if(process.argv[2]==='v')console.log(r.log.join('\n'));
console.log('Erste Maschinen:',Object.fromEntries(Object.entries(r.firsts).map(([k,v])=>[k,fmtT(v)])));
console.log('Verdienst-Marken:',Object.fromEntries(Object.entries(r.markT).map(([k,v])=>[k,fmtT(v)])));
console.log('Längste Pause:',r.maxGap.toFixed(0)+'s vor',r.maxGapAt);
console.table(r.gapStats);console.table(r.snap);
