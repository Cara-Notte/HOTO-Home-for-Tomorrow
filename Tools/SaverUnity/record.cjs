const {chromium}=require('playwright'),assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path')
// Records the English portrait showcase from the real game with touch controls.
const root=path.join(__dirname,'../../'),dir=root+'Verification/SaverUnity/',url=process.env.HOTO_URL||'http://127.0.0.1:8784/'
const local=root+'output/playwright/node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe',ff=process.env.FFMPEG||(fs.existsSync(local)?local:'ffmpeg')
const frames=[],log=[],errors=[]
async function run(){
 const browser=await chromium.launch({channel:'chrome',args:['--force-device-scale-factor=2.5','--enable-unsafe-swiftshader','--disable-background-timer-throttling']})
 const page=await browser.newPage({viewport:{width:432,height:768},deviceScaleFactor:2.5,isMobile:true,hasTouch:true,locale:'en-US'})
 const client=await page.context().newCDPSession(page)
 page.on('pageerror',e=>errors.push(e.message.slice(0,200)))
 page.on('dialog',async d=>{errors.push(d.message().slice(0,200));await d.dismiss()})
 page.on('console',m=>{if(m.type()==='error'||/Exception|HOTO |abort\(/.test(m.text()))console.log(m.text().slice(0,130))})
 let skipping=false,join=false,cut=0
 const wait=ms=>page.waitForTimeout(ms)
 const tap=async(x,y,ms)=>{await page.touchscreen.tap(x,y);await wait(ms)}
 const state=()=>page.evaluate(()=>JSON.parse(HotoHost.read(0)))
 const mode=()=>page.evaluate(()=>HotoPreview.mode)
 const check=async(name,expected)=>{
   const current=await mode()
   const s=await state()
   const item=[name,current,s.location,s.money,s.savings,s.meals,Math.round(s.totalMinutes)]
   log.push(item);console.log(...item)
   assert.equal(current,expected)
 }
 try{
 await client.send('Network.enable')
 await client.send('Network.emulateNetworkConditions',{offline:false,latency:80,downloadThroughput:1250000,uploadThroughput:250000,connectionType:'cellular4g'})
 await page.goto(url,{waitUntil:'domcontentloaded'})
 await page.waitForFunction(()=>window.HotoPreview?.journalMs,null,{timeout:9000})
 assert.equal(await page.evaluate(()=>document.documentElement.lang),'en')
 client.on('Page.screencastFrame',({data,metadata,sessionId})=>{
   if(!skipping){
     if(join){cut=metadata.timestamp-frames.at(-1)[0]-.06;join=false}
     const jpg=Buffer.from(data,'base64')
     if(!frames.length)fs.writeFileSync(dir+'showcase-cover.jpg',jpg)
     frames.push([metadata.timestamp-cut,jpg])
   }
   client.send('Page.screencastFrameAck',{sessionId}).catch(()=>{})
 })
 await client.send('Page.startScreencast',{format:'jpeg',quality:93,maxWidth:1080,maxHeight:1920,everyNthFrame:1})
 await wait(2250)
 for(const [name,ms] of [['Open Journal',2250],['New Game',2800],['Easy',2650],['Play as Girl',3000]]){
   await page.getByRole('button',{name,exact:true}).tap({timeout:5500});await wait(ms)
 }
 for(const name of ['forest','mom','house','girl']){
   assert.equal(await page.evaluate(()=>HotoPreview.journalPage),'story-'+name)
   if(name==='girl')await page.waitForFunction(()=>!!HotoPreview.village,null,{timeout:30000})
   await tap(205,345,3300)
 }
 await page.waitForFunction(()=>HotoPreview.mode==='TutorialChoice')
 await tap(151,430,2700)
 await check('home','Playing')
 await tap(372,704,2400)
 await check('bag','Modal')
 await tap(355,345,1050)
 if(await mode()==='Modal'){await page.keyboard.press('Escape',{delay:120});await wait(750)}
 await tap(211,745,2100)
 await check('outdoors','Playing')
 for(let i=0;i<5;i++)await tap(387,475,1120)
 await wait(700)
 await tap(213,744,2000)
 await check('merchant','Modal')
 await tap(270,432,2050)
 await tap(151,425,2400)
 await check('meal','Modal')
 assert.equal((await state()).money,24);assert.equal((await state()).meals,5)
 await tap(326,291,1200)
 for(let i=0;i<9;i++)await tap(383,523,1110)
 await wait(1100)
 skipping=true
 await page.waitForFunction(()=>JSON.parse(HotoHost.read(0)).totalMinutes>=540,null,{timeout:150000})
 skipping=false;join=true
 await wait(1400)
 await tap(215,745,1900)
 assert.equal((await state()).location,'BankInterior')
 await tap(216,476,1200)
 await tap(214,743,2300)
 await check('bank','Modal')
 await tap(261,386,2200)
 assert((await state()).savingsOpen)
 await tap(216,450,1900)
 await tap(263,404,520)
 await page.keyboard.press('End',{delay:150})
 await page.keyboard.type('0',{delay:160})
 await wait(450)
 await tap(141,376,900)
 await tap(156,436,3350)
 await check('deposited','Modal')
 assert.equal((await state()).money,14);assert.equal((await state()).savings,10)
 await tap(345,311,3050)
 await check('final','Playing')
 await client.send('Page.stopScreencast')
 assert.deepEqual(errors,[])
 fs.writeFileSync(dir+'mobile-journey.json',JSON.stringify(log,null,2))
 console.log('Captured',frames.length)
 }catch(e){await page.screenshot({path:dir+'showcase-error.png',scale:'css'}).catch(()=>{});console.log(errors);throw e}
 finally{await browser.close()}
 await encode(frames)
}
run().catch(e=>{console.error(e);process.exitCode=1})
async function encode(frames){
 const {spawn}=require('node:child_process'),{once}=require('node:events')
 const duration=frames.at(-1)[0]-frames[0][0]
 if(duration<15)return
 const encoder=spawn(ff,['-loglevel','error','-y','-f','image2pipe','-framerate','24','-vcodec','mjpeg','-i','pipe:0','-i',root+'Assets/Hoto/Resources/HotoMusic/Diary.wav','-i',root+'Assets/Hoto/Resources/HotoMusic/Cottage.wav','-i',root+'Assets/Hoto/Resources/HotoMusic/Bank.wav','-filter_complex','[1:a]atrim=duration=30[intro];[2:a]atrim=duration=39[day];[intro][day]acrossfade=d=2[mix];[mix][3:a]acrossfade=d=2,apad,afade=t=out:st='+(duration-2)+':d=2,volume=0.8[a]','-vf','setsar=1,fade=t=out:st='+(duration-0.7)+':d=0.7','-map','0:v','-map','[a]','-c:v','libx264','-preset','veryfast','-crf','17','-pix_fmt','yuv420p','-c:a','aac','-b:a','128k','-shortest','-movflags','+faststart',root+'Deliverables/SaverUnity/HOTO-Unity-en-portrait.mp4'],{stdio:['pipe','inherit','inherit']})
 let n=0
 for(let i=0;i<duration*24;i++){
   while(n<frames.length-1&&frames[n+1][0]<=frames[0][0]+i/24)n++
   if(!encoder.stdin.write(frames[n][1]))await once(encoder.stdin,'drain')
 }
 encoder.stdin.end()
 assert.equal((await once(encoder,'exit'))[0],0)
 console.log('Video',duration,'seconds')
}


