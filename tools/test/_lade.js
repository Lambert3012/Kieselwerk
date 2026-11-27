// Gemeinsamer Helfer: startet index.html in Chromium (Playwright) und macht Spielvariablen
// für Tests erreichbar (window.__K). Die Spieldatei selbst wird nicht verändert.
const fs=require('fs'),path=require('path'),os=require('os');
const {chromium}=require('playwright');
async function lade({viewport={width:1280,height:720},gl=true}={}){
  const src=fs.readFileSync(path.join(__dirname,'..','..','index.html'),'utf8')
    .replace('function newStats(){','window.__K=()=>({C,N,PER,HALF,ZN,heightAt,P,gen});function newStats(){');
  const tmp=path.join(os.tmpdir(),'kieselwerk-test.html');fs.writeFileSync(tmp,src);
  const browser=await chromium.launch(gl?{args:['--use-gl=swiftshader','--enable-unsafe-swiftshader']}:{});
  const page=await browser.newPage({viewport});const fehler=[];
  page.on('pageerror',e=>fehler.push(e.message));
  await page.goto('file://'+tmp);await page.waitForTimeout(9000);
  return {browser,page,fehler};
}
module.exports={lade};
