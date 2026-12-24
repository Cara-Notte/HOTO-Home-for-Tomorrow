// Superseded by measure.cjs. This script expects the previous build and its single village bundle.
const {chromium}=require('playwright'),assert=require('node:assert/strict'),fs=require('node:fs')
const base='http://127.0.0.1:8784/'
const path='../../Verification/SaverUnity/'
async function test(){
 const browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader']})
 try{
 const page=await browser.newPage({viewport:{width:390,height:844},isMobile:true,hasTouch:true,reducedMotion:'reduce'})
 const client=await page.context().newCDPSession(page)
 await client.send('Network.enable')
 const profile={offline:false,latency:80,downloadThroughput:1250000,uploadThroughput:250000,connectionType:'cellular4g'}
 await client.send('Network.emulateNetworkConditions',profile)
 const timings=[]
 for(let i=0;i<2;i++){
  await page.goto(base,{waitUntil:'domcontentloaded'})
  await page.waitForFunction(()=>window.HotoPreview?.diaryMs,null,{timeout:45000})
  const start=await page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(()=>resolve(Math.round(performance.now()))))))
  await page.touchscreen.tap(190,400)
  await page.waitForFunction(()=>!!window.HotoPreview.diaryOpen,null,{timeout:3000})
  await page.waitForFunction(()=>!!window.HotoPreview.village,null,{timeout:40000})
  await page.waitForTimeout(1200)
  const stats=await page.evaluate(()=>({tapMs:Math.round(HotoPreview.diaryOpen),cachedVillage:HotoPreview.cachedVillage,villageMs:Math.round(HotoPreview.village),bytes:performance.getEntriesByType('resource').filter(r=>r.name.startsWith('http')).reduce((s,r)=>s+r.transferSize,0)}))
  console.log(i,start,stats)
  timings.push({navigation:i?'return':'first',diaryMs:start,...stats})
  if(i===0)await page.goto('about:blank')
 }
 fs.writeFileSync(path+'revisit.json',JSON.stringify({profile,timings},null,2))
 assert(timings[1].bytes<timings[0].bytes)
 assert(timings[1].cachedVillage)
 }finally{await browser.close()}
}
test().catch(e=>{console.error(e);process.exitCode=1})
