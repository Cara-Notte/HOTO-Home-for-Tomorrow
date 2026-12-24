const {chromium}=require('playwright'),assert=require('node:assert/strict')
async function run(){
 const browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader']})
 const issues=[]
 const page=await browser.newPage({viewport:{width:390,height:844},isMobile:true,hasTouch:true,reducedMotion:'reduce'})
 const url=process.env.HOTO_URL||'http://127.0.0.1:8784/'
 const enter=async()=>{await page.goto(url,{waitUntil:'domcontentloaded'});await page.waitForFunction(()=>{if(window.HotoPreview?.journalPage!=='cover')return false;document.querySelector('#journal button').click();return true},null,{polling:'raf'})}
 const tap=label=>page.getByRole('button',{name:label,exact:true}).tap({timeout:4500})
 const mode=async m=>page.waitForFunction(value=>HotoPreview.mode===value&&document.querySelector('#journal').hidden,m,{timeout:13000})
 const save=()=>page.evaluate(()=>JSON.parse(HotoHost.read(0)))
 page.on('pageerror',e=>issues.push(e.message.slice(0,120)))
 page.on('console',m=>{if(/exception|abort\(/i.test(m.text()))issues.push(m.text().slice(0,150))})
 page.on('dialog',async d=>{issues.push(d.message().slice(0,150));await d.dismiss()})
 try{
 for(const [button,expected] of [['How to Play','Modal'],['Compare difficulties','Modal'],['Settings','MainMenu']]){
    await enter()
    if(button.startsWith('Compare'))await tap('New Game')
    await tap(button)
    await mode(expected)
    await page.waitForTimeout(1100)
    await page.screenshot({path:__dirname+'/../../Verification/SaverUnity/handoff-'+button.split(' ')[0]+'.png'})
    console.log(button,expected)
 }
 await enter()
 await tap('New Game')
 await tap('Medium')
 await tap('Play as Boy')
 for(const art of ['forest','mom','house','boy']){
    await page.waitForFunction(n=>HotoPreview.journalPage==='story-'+n,art)
    await page.touchscreen.tap(200,410)
 }
 await mode('TutorialChoice')
 await page.waitForTimeout(800)
 await page.touchscreen.tap(132,466)
 await mode('Playing')
 const before=await save()
 await enter()
 await tap('Continue')
 await mode('Playing')
 const after=await save()
 assert.equal(before.campaignId,after.campaignId)
 assert.equal(after.mortgageBalance,180)
 assert.equal(after.character,'Boy')
 assert.deepEqual(issues,[])
 console.log('Resumed same save in Unity after a fresh navigation')
 }catch(e){console.log(issues);throw e}finally{await browser.close()}
}
run().catch(e=>{console.error(e);process.exitCode=1})
