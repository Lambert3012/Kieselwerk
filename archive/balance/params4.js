const SHOV=[['Hände',1],['Sandschaufel',3,2.5],['Spaten',6,15],['Schaufel',12,90],['Großschaufel',25,700],['Baggerschaufel',50,6000],['Motorschaufel',100,50000],['Goldschaufel',200,500000]];
SHOV.forEach(s=>s[3]=s[2]);
const MT={arm:{r:.5,c:5},vac:{r:1.2,c:40},mini:{r:3,c:350},bag:{r:6,c:2500},loader:{r:12,c:18e3},big:{r:25,c:130e3},drag:{r:50,c:950e3},wheel:{r:100,c:7e6},blast:{r:200,c:50e6},laser:{r:400,c:370e6}};
for(const k in MT)MT[k].f=1.2;
module.exports={BASE:.05,WALK:20,HANDEFF:.8,TMAX:14*3600,TECH:1.15,TECHCOST:6,TECHF:4,SHOV,MT,
 TREE:[
  {id:'shov',max:7,cost:l=>SHOV[l+1][3]},{id:'pow',max:10,cost:l=>8*2.8**l},{id:'wide',max:5,cost:l=>200*4**l},{id:'crit',max:5,cost:l=>1000*4.5**l},
  {id:'bin',max:11,cost:l=>.75*2.6**l},{id:'shoes',max:6,cost:l=>6*3.2**l},{id:'magnet',max:8,cost:l=>300*4.5**l},
  {id:'trade',max:10,cost:l=>25*3.2**l},{id:'sieb',max:1,cost:()=>800},{id:'silo',max:10,cost:l=>2000*3.3**l},
  {id:'shake',max:10,cost:l=>1.5e4*3.6**l},{id:'wash',max:10,cost:l=>2e5*3.6**l},{id:'press',max:10,cost:l=>3e6*3.8**l},{id:'polish',max:5,cost:l=>1e8*4.5**l},
  {id:'market',max:10,cost:l=>6e5*4.5**l},{id:'crew',max:10,cost:l=>1e4*4**l}]};
