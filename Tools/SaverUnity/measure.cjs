// Cold-start acceptance test of the packaged build. Every run uses a new browser profile
// with no game files. A resumed run starts with nothing but a real campaign save.
// node measure.cjs [runs] [cpu slowdown] [Mbps]
const {chromium}=require('playwright'),assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path')
const evidence=path.join(__dirname,'../../Verification/SaverUnity/'),url=process.env.HOTO_URL||'http://127.0.0.1:8784/',slot='hoto.unity.campaign.v1'
const runs=Number(process.argv[2])||3,cpu=Number(process.argv[3])||1,mbps=Number(process.argv[4])||10
const device={viewport:{width:432,height:768},hasTouch:true,isMobile:true,deviceScaleFactor:2.5,reducedMotion:'reduce'}
const network={offline:false,latency:80,downloadThroughput:mbps*125000,uploadThroughput:250000,connectionType:'cellular4g'}
const errors=[]
async function open(limited){
  const browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader','--disable-background-timer-throttling']})
  const page=await browser.newPage(device)
  page.on('pageerror',e=>errors.push(e.message.slice(0,200)))
  page.on('console',m=>{if(/Exception:|abort\(|RuntimeError|Missing HOTO/.test(m.text()))errors.push(m.text().slice(0,200))})
  if(limited){
    const c=await page.context().newCDPSession(page)
    await c.send('Network.enable');await c.send('Network.emulateNetworkConditions',network)
    if(cpu>1)await c.send('Emulation.setCPUThrottlingRate',{rate:cpu})
  }
  return {browser,page}
}
const until=(p,m)=>p.waitForFunction(m=>window.HotoPreview?.mode===m&&document.querySelector('#journal').hidden,m,{timeout:90000,polling:'raf'})
const playable=p=>p.waitForFunction(()=>window.HotoPreview?.mode==='Playing'&&document.querySelector('#loading').hidden&&document.querySelector('#journal').hidden,null,{timeout:90000,polling:'raf'})
// Two animation frames after the last layer goes, so the scene is on screen.
const frame=p=>p.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done(performance.now())))))
async function story(p,level='Easy',who='Boy'){
  await p.waitForFunction(()=>window.HotoPreview?.journalPage==='cover',null,{timeout:60000,polling:'raf'})
  await p.locator('#journal button').first().tap()
  await p.getByRole('button',{name:'New Game',exact:true}).tap()
  await p.getByRole('button',{name:level,exact:true}).tap()
  await p.getByRole('button',{name:'Play as '+who,exact:true}).tap()
  for(const art of ['forest','mom','house',...(level==='Hard'?['debt']:[]),who.toLowerCase()]){
    await p.waitForFunction(n=>HotoPreview.journalPage==='story-'+n,art,{timeout:60000,polling:'raf'})
    await p.locator('#journal button').tap()
  }
  const asked=await p.evaluate(()=>performance.now())
  await until(p,'TutorialChoice')
  return asked
}
async function finish(p,label,run){
  const first=await frame(p)
  const state=await p.evaluate(()=>({...HotoPreview,events:undefined,engine:undefined,received:performance.getEntriesByType('resource').filter(r=>r.responseEnd&&r.name.startsWith('http')).map(r=>[r.name.split('/').slice(3).join('/').split('?')[0],Math.round(r.startTime),Math.round(r.responseEnd),r.transferSize])}))
  await p.screenshot({path:evidence+label+'.png',scale:'css'})
  // Real input: hold a direction until Unity moves the player, then open the bag.
  const down=await p.evaluate(()=>performance.now())
  await p.keyboard.down('KeyD')
  await p.waitForFunction(()=>HotoPreview.moved,null,{timeout:20000,polling:'raf'})
  const moved=await p.evaluate(()=>HotoPreview.moved)
  // Keep running right for four seconds, the fastest way to outrun the scenery.
  if(run)await p.waitForTimeout(4000)
  await p.keyboard.up('KeyD')
  const pauses=await p.evaluate(()=>(HotoPreview.holds||[]).filter(h=>h[0]==='Playing').map(h=>[h[1],(h[2]??performance.now())-h[1]]))
  const asked=await p.evaluate(()=>performance.now())
  await p.keyboard.press('KeyI',{delay:80})
  await until(p,'Modal')
  const bag=await p.evaluate(()=>performance.now())
  await p.waitForTimeout(350)
  await p.screenshot({path:evidence+label+'-bag.png',scale:'css'})
  await p.keyboard.press('Escape',{delay:80});await until(p,'Playing')
  const bytes=state.received.filter(r=>r[2]<=first).reduce((s,r)=>s+r[3],0)
  return {engineReadyMs:Math.round(state.built),environmentReadyMs:Math.round(state.village),firstPlayableFrameMs:Math.round(first),
    movementResponseMs:Math.round(moved-down),inventoryResponseMs:Math.round(bag-asked),completedBytesBeforePlay:bytes,
    synchronousEngineLoads:state.engineCalls||[],holds:state.holds||[],...(run&&{pausesWhileRunning:pauses}),received:state.received}
}
async function realSave(){
  // Made by playing the actual Unity game through the cottage door.
  const {browser,page:p}=await open(false)
  try{
    await p.goto(url);await story(p);await p.waitForTimeout(500)
    await p.touchscreen.tap(151,430);await until(p,'Playing')
    await p.waitForTimeout(800)
    await p.touchscreen.tap(215,744);await p.waitForTimeout(1300)
    const text=await p.evaluate(k=>localStorage.getItem(k),slot)
    assert.equal(JSON.parse(JSON.parse(text)[0]).location,'Exterior')
    return text
  }catch(e){await p.screenshot({path:evidence+'measure-error.png'});throw e}finally{await browser.close()}
}
async function resume(save,i,again){
  const {browser,page:p}=await open(true),out=[]
  try{
    await p.addInitScript(([k,v])=>{if(location.protocol==='http:'&&!localStorage.getItem(k))localStorage.setItem(k,v)},[slot,save])
    for(const visit of again?['cold','return']:['cold']){
      await p.goto(url,{waitUntil:'commit'})
      await p.waitForFunction(()=>window.HotoPreview?.journalPage==='cover',null,{timeout:60000,polling:'raf'})
      await p.locator('#journal button').first().tap()
      await p.locator('#journal .green').tap()
      await playable(p)
      out.push({kind:'resume',visit,run:i,...await finish(p,'cold-resume-'+visit+i,visit==='cold')})
      if(again&&visit==='cold'){
        await p.waitForFunction(()=>HotoPreview.complete&&HotoPreview.sounds&&HotoPreview.languages,null,{timeout:90000})
        // When the parts that follow the first playable frame have arrived.
        out[0].afterPlay=await p.evaluate(()=>{
          const end=n=>Math.round(Math.max(...performance.getEntriesByType('resource').filter(r=>r.name.includes(n)).map(r=>r.responseEnd)))
          return {actionSoundsMs:end('parts/foley'),weatherAndAnimalsMs:Math.round(HotoPreview.sounds),languagesMs:Math.round(HotoPreview.languages),engineMs:end('engine-later'),everythingButMusicMs:Math.round(HotoPreview.complete)}
        })
      }
      await p.goto('about:blank')
    }
    return out
  }catch(e){await p.screenshot({path:evidence+'measure-error.png'}).catch(()=>{});throw e}finally{await browser.close()}
}
async function fresh(i){
  const {browser,page:p}=await open(true)
  try{
    await p.goto(url,{waitUntil:'commit'})
    const asked=await story(p)
    const offered=await frame(p)
    // The tutorial question is the game's own first choice. Tap Skip until Unity accepts it.
    while(await p.evaluate(()=>HotoPreview.mode)==='TutorialChoice'){await p.touchscreen.tap(151,430);await p.waitForTimeout(40)}
    await playable(p)
    return [{kind:'new game',visit:'cold',run:i,choicesFinishedMs:Math.round(asked),gameTookOverMs:Math.round(offered),...await finish(p,'cold-new-'+i)}]
  }catch(e){await p.screenshot({path:evidence+'measure-error.png'}).catch(()=>{});throw e}finally{await browser.close()}
}
;(async()=>{
  const save=await realSave(),reports=[]
  // One at a time, so runs never share the processor or the connection.
  for(let i=1;i<=runs;i++)reports.push(...await resume(save,i,i===1))
  for(let i=1;i<=runs;i++)reports.push(...await fresh(i))
  for(const {received,...r} of reports)console.log(JSON.stringify(r))
  const cores=process.env.HOTO_CORES||''
  const name=`performance-${mbps}mbps${cpu>1?'-cpu'+cpu:''}${cores?'-'+cores:''}.json`
  fs.writeFileSync(evidence+name,JSON.stringify({url,network,cpuSlowdown:cpu,cores,device,measured:new Date().toISOString(),errors,reports},null,1))
  assert.deepEqual(errors,[])
})().catch(e=>{console.error(errors,e);process.exitCode=1})
