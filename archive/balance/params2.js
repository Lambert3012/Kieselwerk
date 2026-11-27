const SHOV=[['Hände',1],['Sandschaufel',3,2.5],['Spaten',8,15],['Schaufel',20,90],['Großschaufel',50,600],['Baggerschaufel',120,4000],['Motorschaufel',300,30000],['Goldschaufel',800,250000]];
SHOV.forEach(s=>s[3]=s[2]);
const MT={arm:{r:1,c:5},vac:{r:3,c:45},mini:{r:8,c:350},bag:{r:20,c:2500},loader:{r:50,c:18000},big:{r:130,c:130e3},drag:{r:330,c:900e3},wheel:{r:850,c:6.5e6},blast:{r:2200,c:45e6},laser:{r:5600,c:320e6}};
for(const k in MT)MT[k].f=1.15;
module.exports={BASE:.05,WALK:14,HANDEFF:.8,TMAX:14*3600,TECH:1.25,TECHCOST:5,TECHF:3,SHOV,MT,
 TREE:[
  {id:'shov',max:7,cost:l=>SHOV[l+1][3]},{id:'pow',max:10,cost:l=>8*2.4**l},{id:'wide',max:5,cost:l=>120*3**l},{id:'crit',max:5,cost:l=>500*3.2**l},
  {id:'bin',max:11,cost:l=>.75*2.1**l},{id:'shoes',max:6,cost:l=>6*2.6**l},{id:'magnet',max:8,cost:l=>150*3.5**l},
  {id:'trade',max:10,cost:l=>25*2.6**l},{id:'sieb',max:1,cost:()=>400},{id:'silo',max:10,cost:l=>600*2.5**l},
  {id:'shake',max:10,cost:l=>3000*2.8**l},{id:'wash',max:10,cost:l=>25000*2.8**l},{id:'press',max:10,cost:l=>2e5*2.8**l},{id:'polish',max:5,cost:l=>3e6*3.5**l},
  {id:'market',max:10,cost:l=>1e5*3**l},{id:'crew',max:10,cost:l=>5000*3.2**l}]};
