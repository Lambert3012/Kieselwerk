const K=2.5;
const SHOV=[['Hände',1,.35,0],['Sandschaufel',3,.6,1],['Spaten',8,.9,6],['Schaufel',20,1.2,30],['Großschaufel',60,1.6,200],['Baggerschaufel',200,2.2,1500],['Motorschaufel',800,3,12000],['Goldschaufel',3000,4,120000]];
module.exports={BASE:.05,WALK:14,HANDEFF:.8,TMAX:12*3600,TECH:1.8,TECHCOST:4*2.5/2.5,TECHF:2.3,SHOV,
 // current game values (r = pebbles/s at tech 0 = sc/iv)
 MT:{arm:{r:1/1.1,c:5,f:1.15},vac:{r:2/.45,c:30,f:1.16},bag:{r:4/1.5,c:150,f:1.18},loader:{r:40/1.4,c:3000,f:1.18},big:{r:150/1.2,c:25000,f:1.2},wheel:{r:1200/.4,c:1e6,f:1.25},laser:{r:8000/.25,c:25e6,f:1.3}},
 TREE:[
  {id:'shov',max:7,cost:l=>SHOV[l+1][3]*K},{id:'pow',max:10,cost:l=>5*2.3**l*K},{id:'wide',max:5,cost:l=>40*2.6**l*K},{id:'crit',max:5,cost:l=>150*2.8**l*K},
  {id:'bin',max:11,cost:l=>.75*1.9**l*K},{id:'shoes',max:6,cost:l=>3.75*2.2**l*K},{id:'magnet',max:8,cost:l=>50*3**l*K},
  {id:'sieb',max:1,cost:()=>37.5*K},{id:'silo',max:10,cost:l=>125*2.4**l*K},{id:'shake',max:10,cost:l=>300*2**l*K},{id:'press',max:10,cost:l=>2000*2**l*K},{id:'polish',max:5,cost:l=>2e4*3**l*K},
  {id:'trade',max:10,cost:l=>20*2.1**l*K}]};
