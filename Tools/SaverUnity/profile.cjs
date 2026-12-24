// Plays the counting build to learn which engine functions a session uses. The first file
// covers arriving at every kind of save, walking, doors, the bag, the journal and hasty taps. The second
// adds shops, banking, sleep, settings, languages, the tutorial, all difficulties and endings.
const {spawn}=require('node:child_process'),fs=require('node:fs'),path=require('node:path')
const {chromium}=require('playwright')
const [,,site,startFile,playFile]=process.argv,port=8791,url='http://127.0.0.1:'+port+'/',slot='hoto.unity.campaign.v1'
const device={viewport:{width:432,height:768},hasTouch:true,isMobile:true,deviceScaleFactor:1.25}
const totals={start:null,play:null}
const until=(p,m)=>p.waitForFunction(m=>window.HotoPreview?.mode===m,m,{timeout:60000})
const wait=(p,ms)=>p.waitForTimeout(ms)
const key=async(p,k,ms=500)=>{await p.keyboard.press(k,{delay:90});await wait(p,ms)}
const tap=async(p,x,y,ms=600)=>{await p.touchscreen.tap(x,y);await wait(p,ms)}
async function collect(p,name){
  const text=await p.evaluate(()=>{
    // Borrow a region of engine memory for the export and put its bytes back.
    const wasm=HotoPreview.engine,memory=Object.values(wasm).find(v=>v instanceof WebAssembly.Memory)
    const view=new Uint8Array(memory.buffer,1<<26,600000),keep=view.slice(),size=wasm.__write_profile(1<<26,view.length),copy=view.slice(0,size)
    view.set(keep)
    let s='';for(let i=0;i<copy.length;i+=8192)s+=String.fromCharCode(...copy.subarray(i,i+8192))
    return btoa(s)
  })
  const bytes=Buffer.from(text,'base64'),total=totals[name]??=Buffer.from(bytes)
  for(let i=8;i<bytes.length;i+=4)if(bytes.readUInt32LE(i))total.writeUInt32LE(1,i)
}
async function visit(browser,save,query,work,arrival='Playing',cpu=0){
  const context=await browser.newContext({...device,reducedMotion:query.includes('motion')?'no-preference':'reduce'}),p=await context.newPage()
  p.on('pageerror',e=>console.log('page',e.message.slice(0,200)))
  p.on('response',r=>{if(r.status()>399)console.log(r.status(),r.url())})
  p.on('console',m=>{if(m.type()==='error')console.log('console',m.text().slice(0,200))})
  // Slow processors reach catch-up code that a fast one never needs.
  if(cpu)await (await context.newCDPSession(p)).send('Emulation.setCPUThrottlingRate',{rate:cpu})
  if(save)await p.addInitScript(([k,v])=>localStorage.setItem(k,v),[slot,JSON.stringify([JSON.stringify(save)])])
  try{
    // The second pass of a slow session is a return visit, with stored preferences and files.
    for(let pass=0;pass<(cpu?2:1);pass++){
    await p.goto(url+query)
    await p.waitForFunction(()=>window.HotoPreview?.journalPage==='cover',null,{timeout:cpu?60000:25000})
    if(save){
      await p.locator('#journal button').first().tap()
      await p.locator('#journal .green').tap()
      await until(p,arrival)
      await p.waitForFunction(()=>document.querySelector('#journal').hidden,null,{timeout:60000})
      await wait(p,600)
    }
    await work(p)
    }
  }catch(e){await p.screenshot({path:path.join(path.dirname(startFile),'profile-error.png')});throw e}
  finally{await context.close()}
}
async function begin(p,level,who='Boy',pause=700){
  await p.locator('#journal button').first().tap()
  await p.getByRole('button',{name:'New Game',exact:true}).tap()
  await p.getByRole('button',{name:level,exact:true}).tap()
  await p.getByRole('button',{name:'Play as '+who,exact:true}).tap()
  for(const art of ['forest','mom','house',...(level==='Hard'?['debt']:[]),who.toLowerCase()]){
    await p.waitForFunction(n=>HotoPreview.journalPage==='story-'+n,art)
    await p.locator('#journal button').tap()
  }
  await until(p,'TutorialChoice');if(pause)await wait(p,pause)
}
const read=p=>p.evaluate(()=>JSON.parse(HotoHost.read(0)))
async function run(){
  const server=spawn(process.execPath,[path.join(__dirname,'../../Deliverables/SaverUnity/serve.cjs')],{env:{...process.env,HOTO_ROOT:path.resolve(site),HOTO_PORT:String(port)},stdio:'ignore'})
  const browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader','--disable-background-timer-throttling','--disable-renderer-backgrounding','--disable-backgrounding-occluded-windows']})
  try{
    await new Promise(r=>setTimeout(r,500))
    let base
    await visit(browser,null,'',async p=>{
      await begin(p,'Easy')
      await tap(p,151,430,1100);await until(p,'Playing')
      await key(p,'KeyD');await key(p,'KeyI');await until(p,'Modal');await key(p,'Escape');await key(p,'Escape');await until(p,'Paused');await key(p,'Escape')
      base=await read(p)
      await collect(p,'start')
    })
    const saves=[{location:'Exterior',playerX:0,playerY:-1.3},{location:'Exterior',playerX:12,weather:2,totalMinutes:base.totalMinutes+780,character:'Girl'},
      {location:'Interior',houseLevel:2,weather:1},{location:'BankInterior',playerX:0,totalMinutes:base.totalMinutes+240},{location:'Exterior',playerX:-26,houseLevel:1}]
    const arrive=change=>visit(browser,{...base,...change},'?motion',async p=>{
      await key(p,'KeyA');await tap(p,300,480,700);await tap(p,120,500,500)
      await key(p,'KeyE',700);await key(p,'Escape');if(await p.evaluate(()=>HotoPreview.mode)==='Paused')await key(p,'Escape')
      await tap(p,372,704);await key(p,'Escape')
      await p.evaluate(()=>dispatchEvent(new Event('blur')));await wait(p,300)
      await collect(p,'start')
    })
    await Promise.all(saves.slice(0,3).map(arrive));await Promise.all(saves.slice(3).map(arrive))
    const rich={...base,money:3000,location:'Exterior',totalMinutes:base.totalMinutes-base.totalMinutes%1440+660}
    // Try every option of an open panel, then leave it.
    const explore=async(p,times)=>{
      await key(p,'KeyE',800)
      for(let i=0;i<times;i++){await key(p,'Tab',60);await key(p,'Enter',420)}
      for(let i=0;i<4&&await p.evaluate(()=>HotoPreview.mode)!=='Playing';i++)await key(p,'Escape',400)
    }
    const tour=change=>visit(browser,{...rich,...change},'?motion',async p=>{await explore(p,14);await explore(p,8);await wait(p,800);await collect(p,'play')})
    await Promise.all([tour({playerX:12,playerY:-.7}),tour({playerX:19,playerY:-.7}),tour({playerX:26,playerY:-.7}),tour({location:'BankInterior',playerX:0,playerY:-1})])
    await Promise.all([tour({location:'Interior',playerX:-4.3,playerY:-1.2}),tour({location:'Interior',playerX:4,playerY:-1}),tour({location:'Interior',playerX:5.4,playerY:-2.4}),tour({playerX:-13.7,playerY:-1.1})])
    await Promise.all([tour({playerX:-27.5,playerY:-.6}),tour({playerX:-7.24,playerY:-.7,difficulty:2,sharkBalance:160,weather:2}),
      tour({location:'Interior',cured:true,houseLevel:1,playerX:2.2,playerY:-1}),
      visit(browser,{...rich,childHealth:.05,hunger:0,meals:0},'',async p=>{await wait(p,1200);await key(p,'Enter',900);await key(p,'Enter',900);await collect(p,'play')},'Defeat')])
    await Promise.all([
      visit(browser,null,'?lang=id',async p=>{await p.waitForFunction(()=>document.querySelector('#journal').hidden,null,{timeout:60000});await wait(p,900);await tap(p,216,398,1300);for(let i=0;i<9;i++){await key(p,'Tab',90);await key(p,'Enter',650)}await collect(p,'play')}),
      visit(browser,null,'',async p=>{await begin(p,'Hard','Girl');await tap(p,281,430,1200);await key(p,'KeyA',900);await key(p,'KeyE',700);await key(p,'Enter',800);await collect(p,'play')}),
      visit(browser,{...rich,cured:true,houseLevel:2},'?motion',async p=>{await wait(p,900);await tap(p,216,500,1200);await key(p,'Enter',900);await collect(p,'play')},'Victory'),
      visit(browser,null,'',async p=>{await begin(p,'Medium');await tap(p,151,430,1000);await key(p,'KeyF');await key(p,'Escape');for(let i=0;i<6;i++){await key(p,'Tab',90);await key(p,'Enter',600)}await collect(p,'play')})])
    // Long walks reach periodic work: memory collection, wildlife, thunder, music changes.
    const stroll=(change,k)=>visit(browser,{...rich,...change},'?motion',async p=>{
      await p.waitForFunction(()=>HotoPreview.complete&&HotoPreview.sounds,null,{timeout:25000})
      for(let i=0;i<3;i++){
        if(k){await p.keyboard.down(k);await wait(p,8500);await p.keyboard.up(k)}else await wait(p,8500)
        await key(p,'KeyI',700);await key(p,'Escape',500)
        if(await p.evaluate(()=>HotoPreview.mode)==='Paused')await key(p,'Escape')
      }
      await collect(p,'play')
    })
    const midnight=base.totalMinutes-base.totalMinutes%1440
    await Promise.all([stroll({playerX:-31},'KeyD'),stroll({playerX:37,totalMinutes:midnight+1250},'KeyA'),stroll({playerX:0,weather:2},'KeyD'),
      stroll({playerX:0,weather:1,totalMinutes:midnight+330},'KeyA'),stroll({location:'Interior',weather:2}),stroll({playerX:5,totalMinutes:midnight+1410})])
    const slowly=async p=>{await key(p,'KeyI',900);await key(p,'Escape',700);await p.keyboard.down('KeyD');await wait(p,6000);await p.keyboard.up('KeyD');await wait(p,4000);await collect(p,'start')}
    await Promise.all([visit(browser,{...base,location:'Exterior',playerY:-1.3},'',slowly,'Playing',4),visit(browser,{...rich,playerX:10,weather:2},'?motion',slowly,'Playing',6),visit(browser,base,'?motion',slowly,'Playing',3)])
    // Impatient players press buttons while popups are still opening and closing.
    const mash=async(p,rounds=3)=>{
      for(let i=0;i<rounds;i++)for(const k of ['KeyI','Escape','KeyE','Enter','Escape','KeyF','Escape','Escape','KeyI','Tab','Enter','Escape'])await key(p,k,[30,90,180][i%3])
      for(let i=0;i<6&&await p.evaluate(()=>HotoPreview.mode)!=='Playing';i++)await key(p,'Escape',250)
      await wait(p,400);await collect(p,'start')
    }
    const answer=(x,query,cpu)=>visit(browser,null,query,async p=>{
      await begin(p,'Easy','Boy',0)
      while(await p.evaluate(()=>HotoPreview.mode)==='TutorialChoice'){await p.touchscreen.tap(x,430);await wait(p,40)}
      await mash(p)
    },'Playing',cpu)
    await Promise.all([answer(151,''),answer(151,'?motion'),answer(281,'?motion'),answer(151,'?motion',4)])
    await Promise.all([[{playerX:0},''],[{playerX:12,playerY:-.7},'?motion'],[{location:'BankInterior',playerX:0,playerY:-1},'?motion'],[{location:'Interior',playerX:-4.3,playerY:-1.2},'?motion']]
      .map(([change,query])=>visit(browser,{...rich,...change},query,p=>mash(p,4))))
    fs.writeFileSync(startFile,totals.start);fs.writeFileSync(playFile,totals.play)
    const used=b=>{let n=0;for(let i=8;i<b.length;i+=4)if(b.readUInt32LE(i))n++;return n}
    console.log('Profiled functions: arrival',used(totals.start),'wider play',used(totals.play))
  }finally{await browser.close();server.kill()}
}
run().catch(e=>{console.error(e);process.exitCode=1})
