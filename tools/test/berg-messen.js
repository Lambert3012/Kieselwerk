// Misst den Kiesberg: Gipfelhöhe, Anzahl Kiesel, Ausdehnung und Zeit für das Erzeugen.
// Aufruf: node tools/test/berg-messen.js
const {lade}=require('./_lade');
(async()=>{const {browser,page,fehler}=await lade({gl:false});
  const r=await page.evaluate(()=>{const {C,N,PER,HALF,ZN,gen}=window.__K();
    let mx=0,mq=0,t=0,minz=1e9,maxx=0;
    for(let q=0;q<N*N;q++){t+=C[q];const h=C[q]/PER;if(h>mx){mx=h;mq=q}
      if(C[q]>0&&ZN[q]===1){minz=Math.min(minz,Math.floor(q/N)-HALF);maxx=Math.max(maxx,Math.abs(q%N-HALF))}}
    const t0=performance.now();gen();const ms=Math.round(performance.now()-t0);
    return{gipfel_m:+mx.toFixed(1),gipfel_bei:[mq%N-HALF,Math.floor(mq/N)-HALF],kiesel:t,fuss_z:minz,halbe_breite_m:maxx,erzeugen_ms:ms}});
  console.log(r);if(fehler.length)console.log('Fehler:',fehler);await browser.close()})();
