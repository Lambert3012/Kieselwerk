const SHOV=[['Hände',1],['Sandschaufel',3,2.5],['Spaten',8,15],['Schaufel',20,90],['Großschaufel',50,600],['Baggerschaufel',120,4000],['Motorschaufel',300,30000],['Goldschaufel',800,250000]];
SHOV.forEach(s=>s[3]=s[2]);
const MT={arm:{r:1,c:5},vac:{r:3,c:45},mini:{r:8,c:400},bag:{r:20,c:3500},loader:{r:45,c:30e3},big:{r:100,c:250e3},drag:{r:220,c:2e6},wheel:{r:480,c:16e6},blast:{r:1000,c:130e6},laser:{r:2100,c:1e9}};
for(const k in MT)MT[k].f=1.18;
module.exports={BASE:.05,WALK:14,HANDEFF:.8,TMAX:14*3600,TECH:1.2,TECHCOST:6,TECHF:3.5,SHOV,MT,
 TREE:[
  {id:'shov',max:7,cost:l=>SHOV[l+1][3]},{id:'pow',max:10,cost:l=>8*2.6**l},{id:'wide',max:5,cost:l=>150*3.5**l},{id:'crit',max:5,cost:l=>800*4**l},
  {id:'bin',max:11,cost:l=>.75*2.4**l},{id:'shoes',max:6,cost:l=>6*3**l},{id:'magnet',max:8,cost:l=>200*4**l},
  {id:'trade',max:10,cost:l=>30*3.2**l},{id:'sieb',max:1,cost:()=>1500},{id:'silo',max:10,cost:l=>2500*3.2**l},
  {id:'shake',max:10,cost:l=>2e4*4**l},{id:'wash',max:10,cost:l=>3e5*4**l},{id:'press',max:10,cost:l=>5e6*4.5**l},{id:'polish',max:5,cost:l=>2e8*5**l},
  {id:'market',max:10,cost:l=>1e6*5**l},{id:'crew',max:10,cost:l=>2e4*4**l}]};
