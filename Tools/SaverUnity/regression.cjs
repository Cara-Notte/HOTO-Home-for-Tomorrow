// Browser regression checks of the packaged game. Independent journeys run side by side.
// node regression.cjs [name ...]   HOTO_URL chooses the server.
const {chromium}=require('playwright'),assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path')
const dir=path.join(__dirname,'../../Verification/SaverUnity/regression/'),url=process.env.HOTO_URL||'http://127.0.0.1:8784/',slot='hoto.unity.campaign.v1'
fs.mkdirSync(dir,{recursive:true})
// Opens the web journal from inside the page the moment its cover appears. A busy computer
// could otherwise let Unity take over the untouched cover first, as it is designed to do.
const openCover=()=>{const timer=setInterval(()=>{if(window.HotoPreview?.journalPage==='cover'){clearInterval(timer);document.querySelector('#journal button').click()}},10)}
const only=process.argv.slice(2),results=[]
let browser
async function session(name,work,{save,query='',settings,motion,network,before,size,cover}={}){
  if(only.length&&!only.some(o=>name.startsWith(o)))return
  const context=await browser.newContext({viewport:size||{width:432,height:768},hasTouch:true,isMobile:true,deviceScaleFactor:1.25,reducedMotion:motion?'no-preference':'reduce'})
  const p=await context.newPage(),errors=[],outside=[],allowed=[]
  p.on('pageerror',e=>errors.push(e.message.slice(0,200)))
  p.on('console',m=>{if(/Exception:|abort\(|RuntimeError|Missing HOTO|Missing wildlife|Translation/.test(m.text()))errors.push(m.text().slice(0,200))})
  p.on('dialog',async d=>{errors.push(d.message().slice(0,200));await d.dismiss()})
  p.on('request',r=>{if(r.url().startsWith('http')&&!r.url().startsWith(url))outside.push(r.url())})
  const g={p,context,errors,allowed,
    wait:ms=>p.waitForTimeout(ms),
    tap:async(x,y,ms=700)=>{await p.touchscreen.tap(x,y);await p.waitForTimeout(ms)},
    key:async(k,ms=600)=>{await p.keyboard.press(k,{delay:120});await p.waitForTimeout(ms)},
    mode:()=>p.evaluate(()=>HotoPreview.mode),
    until:(m,timeout=40000)=>p.waitForFunction(m=>window.HotoPreview?.mode===m&&document.querySelector('#journal').hidden&&document.querySelector('#loading').hidden,m,{timeout}),
    state:()=>p.evaluate(()=>JSON.parse(HotoHost.read(0))),
    // The game saves on focus loss, which exposes the current position.
    saved:async()=>{await p.evaluate(()=>dispatchEvent(new Event('blur')));await p.waitForTimeout(350);const s=await g.state();await p.evaluate(()=>dispatchEvent(new Event('focus')));await p.waitForTimeout(150);if(await g.mode()==='Paused')await g.key('Escape');return s},
    snap:n=>p.screenshot({path:dir+name.replace(/\W+/g,'-')+'-'+n+'.png',scale:'css'}),
    open:async()=>{await p.waitForFunction(()=>window.HotoPreview?.journalPage==='menu',null,{timeout:40000,polling:50})},
    resume:async(m='Playing')=>{await g.open();await p.locator('#journal .green').tap();await g.until(m);await p.waitForTimeout(500)},
    begin:async(level,who)=>{
      await g.open()
      await p.getByRole('button',{name:'New Game',exact:true}).tap()
      await p.getByRole('button',{name:level,exact:true}).tap()
      await p.getByRole('button',{name:'Play as '+who,exact:true}).tap()
      for(const art of ['forest','mom','house',...(level==='Hard'?['debt']:[]),who.toLowerCase()]){
        await p.waitForFunction(n=>HotoPreview.journalPage==='story-'+n,art)
        await p.locator('#journal button').tap()
      }
      await g.until('TutorialChoice');await p.waitForTimeout(700)
    }}
  if(!cover)await p.addInitScript(openCover)
  if(settings)await p.route('**/asset-config.json',async route=>{const r=await route.fetch(),j=await r.json();Object.assign(j.settings,settings);await route.fulfill({response:r,json:j,headers:{'content-type':'application/json'}})})
  if(save)await p.addInitScript(([k,v])=>{if(!localStorage.getItem(k))localStorage.setItem(k,v)},[slot,JSON.stringify([JSON.stringify(save)])])
  if(network){const c=await context.newCDPSession(p);await c.send('Network.enable');await c.send('Network.emulateNetworkConditions',{offline:false,latency:80,uploadThroughput:250000,downloadThroughput:network*125000});g.net=c}
  const began=Date.now()
  try{
    await before?.(g)
    await p.goto(url+query,{waitUntil:'commit'})
    const detail=await work(g)
    assert.deepEqual(errors,[]);assert.deepEqual(outside,[])
    results.push({name,passed:true,seconds:Math.round((Date.now()-began)/1000),detail})
    console.log('PASS',name,JSON.stringify(detail??''))
  }catch(e){
    await p.screenshot({path:dir+name.replace(/\W+/g,'-')+'-failure.png',scale:'css'}).catch(()=>{})
    results.push({name,passed:false,error:String(e.message).slice(0,500),errors})
    console.log('FAIL',name,e.message.split('\n')[0],errors.join(' | '))
  }finally{await context.close()}
}
const together=list=>Promise.all(list.map(f=>f()))
;(async()=>{
  browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader','--disable-background-timer-throttling','--disable-renderer-backgrounding','--disable-backgrounding-occluded-windows']})
  try{
    let base
    const start=async(level,who,expected)=>session('difficulty '+level,async g=>{
      await g.begin(level,who);await g.tap(151,430,1100);await g.until('Playing')
      const s=await g.state();await g.snap('home')
      assert.equal(s.character,who);assert.equal(s.location,'Interior')
      for(const [k,v] of Object.entries(expected))assert.equal(s[k]??0,v,k)
      if(level==='Easy')base=s
      await g.p.reload({waitUntil:'commit'});await g.resume()
      const again=await g.state();assert.equal(again.campaignId,s.campaignId)
      const events=await g.p.evaluate(()=>HotoPreview.events.map(e=>e.method))
      assert(events.includes('start')&&events.includes('levelStart')&&!events.includes('answer'))
      return expected
    })
    if(only.length&&!only.includes('difficulty'))only.push('difficulty Easy')
    await together([()=>start('Easy','Boy',{difficulty:0,mortgageBalance:0,sharkBalance:0}),()=>start('Medium','Girl',{difficulty:1,mortgageBalance:180,sharkBalance:0}),()=>start('Hard','Boy',{difficulty:2,mortgageBalance:280,sharkBalance:160})])
    const day=base.totalMinutes-base.totalMinutes%1440,at=(change={})=>({...base,totalMinutes:day+660,location:'Exterior',playerY:-1.3,...change})
    // Alone, because it also reports a time.
    await (()=>session('interaction on the first playable frame at 10 Mbps',async g=>{
        await g.open();await g.p.locator('#journal .green').tap();await g.until('Playing');const t=await g.p.evaluate(()=>performance.now())
        await g.p.keyboard.press('KeyE',{delay:60});await g.until('Modal',5000);const r=await g.p.evaluate(()=>performance.now());await g.wait(300);await g.snap('merchant')
        return {playableMs:Math.round(t),panelOpenedAfterMs:Math.round(r-t),engineCalls:await g.p.evaluate(()=>HotoPreview.engineCalls)}
      },{save:at({playerX:12,playerY:-.7}),network:10}))()
    await together([
      ()=>session('movement, touch, bag and doors',async g=>{
        await g.resume();const a=await g.saved()
        await g.tap(330,480,1200);const b=await g.saved();assert(b.playerX>a.playerX+.5,'touch '+a.playerX+' '+b.playerX)
        await g.p.keyboard.down('KeyA');await g.wait(900);await g.p.keyboard.up('KeyA');const c=await g.saved();assert(c.playerX<b.playerX-.5)
        await g.tap(372,704,600);await g.until('Modal');await g.snap('bag');await g.key('Escape');await g.until('Playing')
        await g.tap(385+30,704,600);await g.until('Paused');await g.snap('pause');await g.key('Escape');await g.until('Playing')
        return {touch:[a.playerX,b.playerX],keys:c.playerX}
      },{save:at()}),
      ()=>session('shopping',async g=>{
        await g.resume();await g.key('KeyE',900);await g.until('Modal');await g.snap('shop')
        await g.tap(270,432,1500);await g.tap(151,425,2000);const s=await g.state();await g.snap('bought')
        assert.equal(s.money,24);assert.equal(s.meals,5);return {coins:s.money,meals:s.meals}
      },{save:at({playerX:12,playerY:-.7})}),
      ()=>session('bank account and deposit',async g=>{
        await g.resume();await g.key('KeyE',1200);await g.until('Modal');await g.snap('teller')
        await g.tap(261,386,1700);assert((await g.state()).savingsOpen)
        await g.tap(216,450,1500);await g.tap(263,404,500);await g.key('End',300);await g.p.keyboard.type('0',{delay:160});await g.wait(450)
        await g.tap(141,376,900);await g.tap(156,436,2500);const s=await g.state();await g.snap('deposited')
        assert.equal(s.money,30);assert.equal(s.savings,10);return {coins:s.money,savings:s.savings}
      },{save:at({location:'BankInterior',playerX:0,playerY:-1,money:40})}),
      ()=>session('gathering wood',async g=>{
        await g.resume();await g.key('KeyE',4500);const s=await g.state();assert(s.wood>base.wood,'wood');return {wood:s.wood}
      },{save:at({playerX:-13.7,playerY:-1.1})}),
      ()=>session('fishing',async g=>{
        await g.resume();await g.key('KeyE',4500);const s=await g.state();assert(s.fish>base.fish,'fish');await g.snap('shore');return {fish:s.fish}
      },{save:at({playerX:-27.5,playerY:-.6})})
    ])
    await together([
      ()=>session('Indonesian',async g=>{
        await g.p.waitForFunction(()=>window.HotoPreview?.journalPage==='cover');assert.equal(await g.p.evaluate(()=>document.documentElement.lang),'id')
        await g.p.locator('#journal button').first().tap();const words=await g.p.locator('#journal').innerText();await g.snap('journal')
        assert(/Lanjut/i.test(words),words);await g.p.locator('#journal .green').tap();await g.until('Playing');await g.wait(600);await g.snap('village')
        await g.tap(372,704,700);await g.snap('bag');return words.replace(/\s+/g,' ').slice(0,90)
      },{save:at({playerX:12,playerY:-1}),query:'?lang=id',cover:true}),
      ()=>session('switching through all eight languages in play',async g=>{
        await g.resume();await g.p.waitForFunction(()=>HotoPreview.complete&&HotoPreview.sounds&&HotoPreview.languages,null,{timeout:40000});await g.key('Escape');await g.until('Paused')
        await g.tap(220,541,900)
        // The panel title is drawn by Unity, so a real change of language changes its pixels.
        const title=async()=>(await g.p.screenshot({clip:{x:105,y:246,width:200,height:32},scale:'css'})).toString('base64'),seen=new Set([await title()])
        const option=i=>Math.round(261+28.5*i)
        const codes=['id','zh','es','ja','ko','ru','pt','en']
        for(const [n,code] of codes.entries()){
          await g.tap(216,459,450);if(n===0)await g.snap('list')
          await g.tap(200,option((n+1)%8),700);seen.add(await title());await g.snap(code)
        }
        assert(seen.size>=7,'distinct titles '+seen.size)
        await g.tap(216,459,450);await g.tap(200,option(4),600);await g.tap(318,503,600);await g.key('Escape');await g.until('Playing');await g.wait(400);await g.snap('signs-ja')
        return {distinctTitles:seen.size}
      },{save:at({playerX:12,playerY:-1})}),
      ()=>session('defeat page',async g=>{await g.resume('Defeat');await g.wait(900);await g.snap('art');await g.tap(216,500,1500);await g.snap('record')
        assert.equal(await g.p.evaluate(()=>HotoHost.read(0)),'')},{save:at({childHealth:.05,hunger:0,meals:0})}),
      ()=>session('victory page',async g=>{await g.resume('Victory');await g.wait(900);await g.snap('art');await g.tap(216,500,1500);await g.snap('record')},{save:at({cured:true,houseLevel:2,motherHealth:100})}),
      ()=>session('Hard debt and storm',async g=>{await g.resume();await g.wait(1500);await g.snap('rain');await g.key('KeyE',900);await g.until('Modal');await g.snap('shark')},
        {save:at({difficulty:2,playerX:-7.24,playerY:-.7,sharkBalance:160,mortgageBalance:280,weather:2}),motion:true}),
      ()=>session('Mom recovered at home',async g=>{await g.resume();await g.wait(700);await g.snap('home')},{save:at({location:'Interior',cured:true,houseLevel:1,playerY:-1.7})}),
      ()=>session('night in the restored cottage',async g=>{await g.resume();await g.wait(700);await g.snap('home')},{save:at({location:'Interior',houseLevel:2,totalMinutes:day+1290,playerY:-1.7})})
    ])
    const failFirst=(pattern,times,how)=>async g=>{
      let n=0
      await g.p.route(pattern,async route=>{
        if(n++>=times)return route.continue()
        if(how==='corrupt'){const r=await route.fetch(),b=Buffer.from(await r.body());b[b.length>>1]^=255;return route.fulfill({status:200,body:b,contentType:'application/octet-stream'})}
        return route.abort('connectionreset')
      })
      g.failed=()=>n
    }
    await together([
      ()=>session('interrupted scenery download',async g=>{await g.resume();assert(g.failed()>2);return {attempts:g.failed()}},{save:at(),before:failFirst('**/art/home.bin*',2)}),
      ()=>session('damaged scenery download',async g=>{await g.resume();assert(g.failed()>1);return {attempts:g.failed()}},{save:at(),before:failFirst('**/art/base.bin*',1,'corrupt')}),
      ()=>session('interrupted engine download',async g=>{await g.resume();assert(g.failed()>2);return {attempts:g.failed()}},{save:at(),before:failFirst('**/engine-start.wasm.br*',2)}),
      ()=>session('interrupted deferred engine and sounds',async g=>{
        await g.resume();await g.p.waitForFunction(()=>HotoPreview.complete&&HotoPreview.sounds,null,{timeout:60000});assert(g.failed()>=6);return {attempts:g.failed()}
      },{save:at(),before:failFirst(/engine-later|parts\//,5)}),
      ()=>session('offline walk and recovery',async g=>{
        await g.resume();await g.context.setOffline(true);await g.p.keyboard.down('KeyD');await g.wait(3500);await g.p.keyboard.up('KeyD')
        await g.snap('offline');const holds=await g.p.evaluate(()=>(HotoPreview.holds||[]).length)
        await g.context.setOffline(false);await g.until('Playing',60000);await g.wait(400);await g.snap('online');const s=await g.saved();assert(s.playerX>3);return {x:s.playerX,holds}
      },{save:at()}),
      ()=>session('walking to town on slow 3G',async g=>{
        await g.resume();const t=await g.p.evaluate(()=>performance.now());await g.p.keyboard.down('KeyD');await g.wait(9000);await g.p.keyboard.up('KeyD')
        await g.until('Playing',90000);await g.wait(600);await g.snap('town');const s=await g.saved()
        return {firstPlayMs:Math.round(t),x:s.playerX,holds:await g.p.evaluate(()=>HotoPreview.holds||[])}
      },{save:at(),network:1.6})
    ])
    // A partial run replaces only the journeys it repeated.
    const file=dir+'results.json',kept=only.length&&fs.existsSync(file)?JSON.parse(fs.readFileSync(file)).results:[]
    const all=[...kept.map(k=>results.find(r=>r.name===k.name)||k),...results.filter(r=>!kept.some(k=>k.name===r.name))]
    fs.writeFileSync(file,JSON.stringify({measured:new Date().toISOString(),results:all},null,1))
    const failed=results.filter(r=>!r.passed).length
    console.log(results.length-failed,'passed,',failed,'failed');process.exitCode=failed?1:0
  }finally{await browser.close()}
})()
