// Macht Bilder aus festen Blickwinkeln nach docs/screenshots/test-*.png.
// Aufruf: node tools/test/screenshots.js
const path=require('path'),{lade}=require('./_lade');
const ANSICHTEN=[['hof',0,-8,Math.PI,.2],['bergfuss',2,10,Math.PI,.5],['gipfel',0,96,Math.PI,-.25]];
(async()=>{const {browser,page,fehler}=await lade();
  await page.click('#play').catch(()=>fehler.push('Spielen-Knopf fehlt'));await page.waitForTimeout(1500);
  for(const [n,x,z,yaw,pitch] of ANSICHTEN){
    await page.evaluate(([x,z,yaw,pitch])=>{const k=window.__K(),P=k.P;P.x=x;P.z=z;P.yaw=yaw;P.pitch=pitch;if(P.y!=null)P.y=k.heightAt(x,z)+1.7},[x,z,yaw,pitch]);
    await page.waitForTimeout(1500);
    await page.screenshot({path:path.join(__dirname,'..','..','docs','screenshots','test-'+n+'.png')})}
  console.log(fehler.length?fehler:'ok');await browser.close()})();
