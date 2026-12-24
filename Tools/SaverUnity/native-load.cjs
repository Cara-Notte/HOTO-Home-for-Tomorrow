// Superseded by measure.cjs. This script expects the previous build and its single village bundle.
// From Tools/SaverUnity run node native-load.cjs with Playwright and Chrome installed.
const {chromium}=require('playwright'),assert=require('node:assert/strict'),fs=require('node:fs')
const dir='../../Verification/SaverUnity/',url='http://127.0.0.1:8784/',slot='hoto.unity.campaign.v1'
const reports=[],errors=[]
const device={viewport:{width:432,height:768},hasTouch:true,isMobile:true,deviceScaleFactor:2.5,reducedMotion:'reduce'}
const profile={offline:false,latency:80,downloadThroughput:1250000,uploadThroughput:250000,connectionType:'cellular4g'}
const sleep=(p,ms)=>p.waitForTimeout(ms)
async function tap(p,x,y,ms=700){await p.touchscreen.tap(x,y);await sleep(p,ms)}
const until=(p,m)=>p.waitForFunction(m=>window.HotoPreview?.mode===m,m,{timeout:38000})
const launch=()=>chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader','--disable-background-timer-throttling']})
function monitor(p){
 p.on('pageerror',e=>errors.push(e.message.slice(0,180)))
 p.on('console',m=>{if(/Exception:|abort\(|RuntimeError/.test(m.text()))errors.push(m.text().slice(0,180))})
 p.on('dialog',async d=>{errors.push(d.message().slice(0,180));await d.dismiss()})
}
async function originalSave(){
 const b=await launch(),p=await b.newPage(device);monitor(p)
 try{
  await p.goto(url,{waitUntil:'domcontentloaded'})
  await p.waitForFunction(()=>window.HotoPreview?.village&&document.querySelector('#journal').hidden)
  await sleep(p,800)
  await tap(p,216,398,1350)
  await tap(p,220,337,850)
  await until(p,'DifficultyChoice');await sleep(p,600)
  await tap(p,216,445)
  await until(p,'CharacterChoice');await tap(p,218,582)
  await until(p,'Opening')
  for(let i=0;i<4;i++)await tap(p,213,356,820)
  await until(p,'TutorialChoice')
  await tap(p,151,430,1150)
  await until(p,'Playing')
  await tap(p,215,744,1350)
  await until(p,'Playing')
  const save=await p.evaluate(k=>localStorage.getItem(k),slot)
  assert.equal(JSON.parse(JSON.parse(save)[0]).location,'Exterior')
  console.log('Fresh save from Unity village')
  return save
 }catch(e){await p.screenshot({path:dir+'native-save-error.png',scale:'css'});throw e}
 finally{await b.close()}
}
async function load(save,repeat){
 const b=await launch(),p=await b.newPage(device);monitor(p)
 try{
  await p.addInitScript(({slot,save})=>{if(location.protocol==='http:'&&!localStorage.getItem(slot))localStorage.setItem(slot,save)},{slot,save})
  const c=await p.context().newCDPSession(p)
  await c.send('Network.enable')
  await c.send('Network.emulateNetworkConditions',profile)
  for(const visit of repeat?['cold','return']:['cold']){
   await p.goto(url,{waitUntil:'domcontentloaded'})
   await p.waitForFunction(()=>window.HotoPreview?.journalPage==='cover')
   await p.getByRole('button',{name:'Open Journal',exact:true}).tap()
   await p.getByRole('button',{name:'Continue',exact:true}).tap()
   await p.waitForFunction(()=>window.HotoPreview.mode==='Playing'&&document.querySelector('#loading').hidden&&document.querySelector('#journal').hidden,null,{timeout:38000})
   const stats=await p.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done({
     nativeMs:Math.round(HotoPreview.diaryMs),villageMs:Math.round(HotoPreview.village),playingMs:Math.round(performance.now()),cachedVillage:HotoPreview.cachedVillage,
     resources:performance.getEntriesByType('resource').filter(r=>r.name.startsWith('http')).map(r=>[r.name.split('/').pop().split('?')[0],Math.round(r.startTime),Math.round(r.responseEnd),r.transferSize])
   })))))
   const read=()=>p.evaluate(()=>JSON.parse(HotoHost.read(0)))
   const before=await read()
   assert.equal(before.location,'Exterior')
   assert.equal(before.campaignId,JSON.parse(JSON.parse(save)[0]).campaignId)
   const prefix=dir+'native-check-'+reports.length
   await p.screenshot({path:prefix+'.png',scale:'css'})
   await tap(p,385,479,1100)
   await tap(p,372,704,680)
   await until(p,'Modal')
   await p.screenshot({path:prefix+'-bag.png',scale:'css'})
   await p.keyboard.press('Escape',{delay:150});await until(p,'Playing')
   await p.bringToFront()
   await p.evaluate(()=>window.dispatchEvent(new Event('blur')));await sleep(p,450)
   const after=await read()
   console.log(visit,stats.nativeMs,stats.villageMs,stats.playingMs,stats.cachedVillage,before.playerX,after.playerX)
   assert.equal(!!stats.cachedVillage,visit==='return')
   assert.deepEqual(errors,[])
   reports.push({visit,...stats,bagOpened:true,startX:before.playerX,savedX:after.playerX})
   fs.writeFileSync(dir+'native-game.json',JSON.stringify({profile,reports},null,2))
   await p.goto('about:blank')
  }
 }catch(e){await p.screenshot({path:dir+'native-game-error.png',scale:'css'}).catch(()=>{});console.log(errors);throw e}
 finally{await b.close()}
}
;(async()=>{const save=await originalSave();await load(save,true);await load(save,false)})().catch(e=>{console.error(e);process.exitCode=1})


