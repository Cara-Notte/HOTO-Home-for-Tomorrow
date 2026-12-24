const {chromium}=require('playwright'),assert=require('node:assert/strict'),fs=require('node:fs')
const path='../../Verification/SaverUnity/',url='http://127.0.0.1:8784/'
const results=[]
async function test(level,who){
 const browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader','--disable-background-timer-throttling']})
 const page=await browser.newPage({viewport:{width:432,height:768},deviceScaleFactor:2.5,isMobile:true,hasTouch:true})
 const errors=[],modes=[]
 page.on('pageerror',e=>errors.push(e.message.slice(0,180)))
 page.on('console',m=>{if(m.type()==='error'||/Exception|abort\(|HOTO |Unity journal/i.test(m.text()))console.log(m.text().slice(0,160))})
 page.on('dialog',async d=>{errors.push(d.message().slice(0,200));await d.dismiss()})
 page.on('requestfailed',r=>console.log('failed',r.url().slice(0,100)))
 const client=await page.context().newCDPSession(page)
 const profile={offline:false,latency:80,downloadThroughput:1250000,uploadThroughput:250000,connectionType:'cellular4g'}
 const snap=async name=>{
   if(!results.length)await page.screenshot({path:path+'progressive-'+name+'.png',scale:'css'})
 }
 const phase=async name=>{await page.waitForFunction(s=>window.HotoPreview?.journalPage===s,safe(name),{timeout:10000});modes.push(name)}
 const safe=s=>s
 const time=()=>page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(()=>resolve(Math.round(performance.now()))))))
 const tap=async label=>page.getByRole('button',{name:label,exact:true}).tap({timeout:5000})
 try{
 await client.send('Network.enable')
 await client.send('Network.setCacheDisabled',{cacheDisabled:true})
 await client.send('Network.emulateNetworkConditions',profile)
 await page.goto(url,{waitUntil:'domcontentloaded'})
 await page.waitForFunction(()=>window.HotoPreview?.journalMs,null,{timeout:9000})
 const renderedMs=await time()
 await snap('title')
 await tap('Open Journal')
 await phase('menu')
 const menuMs=await time()
 await page.waitForTimeout(420)
 await snap('menu')
 await tap('New Game')
 await phase('difficulty')
 await page.waitForTimeout(440)
 await snap('difficulty')
 await tap(level)
 await phase('character')
 const selectedMs=await time()
 console.log(level,who,'rendered, opened, difficulty chosen',renderedMs,menuMs,selectedMs)
 await page.waitForTimeout(420)
 await snap('character')
 await tap('Play as '+who)
 const scenes=['forest','mom','house',...(level==='Hard'?['debt']:[]),who.toLowerCase()]
 for(const scene of scenes){
   await phase('story-'+scene)
   await page.waitForTimeout(530)
   await snap(scene)
   await page.touchscreen.tap(210,350)
 }
 await page.waitForFunction(()=>window.HotoPreview.mode==='TutorialChoice'&&document.querySelector('#journal').hidden,null,{timeout:43000})
 await page.waitForTimeout(750)
 await snap('offer')
 const report=await page.evaluate(()=>({nativeMs:Math.round(HotoPreview.diaryMs),villageMs:Math.round(HotoPreview.village),handoffMs:Math.round(HotoPreview.handoff),bytesAtJournal:performance.getEntriesByType('resource').filter(r=>r.responseEnd<=HotoPreview.journalMs).reduce((a,b)=>a+b.encodedBodySize,0)}))
 await page.touchscreen.tap(154,426)
 await page.waitForFunction(()=>window.HotoPreview.mode==='Playing',null,{timeout:5000})
 await page.waitForTimeout(850)
 await snap('home')
 const state=await page.evaluate(()=>{const s=JSON.parse(HotoHost.read(0));return [s.character,s.difficulty,s.money,s.mortgageBalance,s.sharkBalance,HotoPreview.events.filter(e=>e.method==='levelStart').length]})
 console.log(report,state)
 assert.deepEqual(state,[who,['Easy','Medium','Hard'].indexOf(level),40,level==='Hard'?280:level==='Medium'?180:0,level==='Hard'?160:0,1])
 assert.equal(await page.locator('nav,dialog,[data-command]').count(),0)
 assert.deepEqual(errors,[])
 assert(menuMs<5000)
 results.push({level,who,profile,renderedMs,menuMs,selectedMs,...report,modes,state})
 fs.writeFileSync(path+'journal-cold.json',JSON.stringify(results,null,2))
 }catch(e){await page.screenshot({path:path+'progressive-error.png',scale:'css',timeout:4000}).catch(()=>{});console.log(errors);throw e}
 finally{await browser.close()}
}
;(async()=>{for(const level of process.argv.slice(2))await test(level,level==='Hard'?'Boy':'Girl')})().catch(e=>{console.error(e);process.exitCode=1})
