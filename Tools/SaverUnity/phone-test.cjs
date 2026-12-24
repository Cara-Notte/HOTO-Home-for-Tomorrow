// Cold-start test on a real Android phone over USB. node phone-test.cjs [runs] [Mbps]
// The PC serves the preview on local ports only and adb passes them to the phone. Every run
// uses a new port, so the phone's browser has nothing cached for it. The page plays by
// itself and reports its times back. No other tab, app or phone setting is read or changed.
const http=require('node:http'),fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib'),{execFileSync}=require('node:child_process')
// phone-test.cjs --record plays the counting engine instead and stores which functions this
// phone uses. Run package.mjs afterwards.
const recording=process.argv.includes('--record')
const root=recording?path.resolve(__dirname,'../../Builds/WebEngine-phone-site'):path.resolve(__dirname,'../../Deliverables/SaverUnity/Preview'),evidence=path.resolve(__dirname,'../../Verification/SaverUnity/phone')
// --by-hand lets a person do the tapping. The page only measures. Real touches matter, because
// Android can raise the processor speed for them.
const hand=process.argv.includes('--by-hand')
const pace=Number(process.argv.find(a=>a.startsWith('--pace='))?.slice(7))||0
const runs=Number(process.argv[2])||3,mbps=Number(process.argv[3])||10,desktop=process.argv.includes('--desktop')
const adbPath=process.env.ADB||path.join(process.env.LOCALAPPDATA||'','Android/Sdk/platform-tools/adb.exe')
const adb=(...args)=>execFileSync(adbPath,args,{encoding:'utf8'})
const save=fs.readFileSync(path.join(evidence,'save.json'),'utf8')
const types={'.html':'text/html; charset=utf-8','.js':'application/javascript','.wasm':'application/wasm','.css':'text/css','.json':'application/json','.woff2':'font/woff2','.png':'image/png','.webp':'image/webp','.ogg':'audio/ogg','.m4a':'audio/mp4'}

// Runs inside the page, before the game's own scripts.
function player(kind,save,record,trace,pace,hand){
  if(save)localStorage.setItem('hoto.unity.campaign.v1',JSON.stringify([JSON.stringify(save)]))
  const errors=[],began=[]
  // Keep the screen on while the test plays by itself.
  navigator.wakeLock?.request('screen').catch(()=>{})
  addEventListener('error',e=>errors.push(String(e.message).slice(0,200)))
  addEventListener('unhandledrejection',e=>errors.push(String(e.reason).slice(0,200)))
  // Slow graphics calls and the moments when programs are linked, for finding delays.
  const programs=[],slow=[],gl2=window.WebGL2RenderingContext?.prototype
  if(gl2&&trace){
    const link=gl2.linkProgram;gl2.linkProgram=function(p){programs.push(Math.round(performance.now()));return link.call(this,p)}
    for(const name of ['compileShader','linkProgram','getProgramParameter','getShaderParameter','checkFramebufferStatus','getParameter','getUniformLocation','getActiveUniform','getActiveAttrib','texImage2D','texSubImage2D','texStorage2D','drawElements','drawArrays','drawElementsInstanced','generateMipmap','getExtension','getContextAttributes','clientWaitSync','getError','getUniformBlockIndex','getActiveUniformBlockParameter','getProgramInfoLog','bufferSubData','bufferData']){
      const original=gl2[name]
      if(original)gl2[name]=function(...a){const t=performance.now(),v=original.apply(this,a),d=performance.now()-t;if(d>5)slow.push([name,typeof a[1]==='number'?a[1]:0,Math.round(t),Math.round(d)]);return v}
    }
  }
  const $=s=>document.querySelector(s),now=()=>Math.round(performance.now())
  const press=(type,code,key,number)=>$('canvas').dispatchEvent(new KeyboardEvent(type,{code,key,keyCode:number,which:number,bubbles:true,cancelable:true}))
  // At reading pace every page stays open for a while, as it does for a person.
  const touches=[]
  if(hand)addEventListener('pointerdown',()=>{if(!played)touches.push(now())},true)
  const tap=(name,b)=>{if(!hand&&b&&!began.includes(name)){began.push(name);setTimeout(()=>b.click(),pace)}}
  const frames=[]
  let choices,offered,played,down,sent=false
  // A recording also covers touch, the bag, the pause journal, interactions and focus changes.
  const sleep=ms=>new Promise(r=>setTimeout(r,ms))
  const key=async(code,name,number,ms=700)=>{press('keydown',code,name,number);await sleep(120);press('keyup',code,name,number);await sleep(ms)}
  const touch=async(x,y,ms=900)=>{
    const c=$('canvas'),b=c.getBoundingClientRect(),point=new Touch({identifier:1,target:c,clientX:b.left+x*b.width,clientY:b.top+y*b.height})
    c.dispatchEvent(new TouchEvent('touchstart',{touches:[point],targetTouches:[point],changedTouches:[point],bubbles:true,cancelable:true}))
    await sleep(90)
    c.dispatchEvent(new TouchEvent('touchend',{touches:[],targetTouches:[],changedTouches:[point],bubbles:true,cancelable:true}))
    await sleep(ms)
  }
  const tour=async()=>{
    await key('KeyI','i',73);await key('Escape','Escape',27);await key('Escape','Escape',27,900);await key('Escape','Escape',27,900)
    for(const [x,y] of [[.8,.62],[.2,.64],[.86,.92],[.5,.97]])await touch(x,y)
    for(let i=0;i<3&&HotoPreview.mode!=='Playing';i++)await key('Escape','Escape',27)
    await key('KeyE','e',69,1200);await key('Escape','Escape',27)
    press('keydown','KeyA','a',65);await sleep(6000);press('keyup','KeyA','a',65)
    dispatchEvent(new Event('blur'));await sleep(700);dispatchEvent(new Event('focus'));dispatchEvent(new Event('resize'));await key('Escape','Escape',27,3000)
    const wasm=HotoPreview.engine,memory=Object.values(wasm).find(v=>v instanceof WebAssembly.Memory)
    const view=new Uint8Array(memory.buffer,1<<26,600000),keep=view.slice(),size=wasm.__write_profile(1<<26,view.length),copy=view.slice(0,size)
    view.set(keep)
    await fetch('/__profile',{method:'POST',body:copy})
    finish()
  }
  const finish=()=>{
    if(sent)return
    sent=true
    const p=HotoPreview,gl=document.createElement('canvas').getContext('webgl2'),info=gl?.getExtension('WEBGL_debug_renderer_info')
    const files=performance.getEntriesByType('resource').filter(r=>r.responseEnd&&r.responseEnd<=played)
    fetch('/__result',{method:'POST',body:JSON.stringify({kind,engineReadyMs:Math.round(p.built),environmentReadyMs:Math.round(p.village),firstPlayableFrameMs:played,choicesFinishedMs:choices,...(hand&&{touches,waitAfterLastTouchMs:played-touches.at(-1)}),offeredMs:offered,
      movementResponseMs:p.moved?Math.round(p.moved-down):null,marks:Object.fromEntries(['awake','world','built','village','handoff'].map(k=>[k,p[k]&&Math.round(p[k])])),...(trace&&{files:performance.getEntriesByType('resource').filter(r=>r.startTime<p.handoff).map(r=>[r.name.split('/').pop().split('?')[0],Math.round(r.startTime),Math.round(r.responseEnd),Math.round(r.encodedBodySize/1000)]),slow,programs:programs}),running:{framesPerSecond:Math.round(1000*frames.length/frames.reduce((a,b)=>a+b,0)),longestFrameMs:Math.round(Math.max(...frames))},lastStartupFileMs:Math.round(Math.max(...files.map(r=>r.responseEnd))),bytes:files.reduce((s,r)=>s+(r.encodedBodySize||0),0),
      engineCalls:p.engineCalls,holds:p.holds||[],errors,hidden:document.hidden,
      device:{agent:navigator.userAgent,cores:navigator.hardwareConcurrency,memoryGB:navigator.deviceMemory,gpu:info?gl.getParameter(info.UNMASKED_RENDERER_WEBGL):null,screen:[innerWidth,innerHeight,devicePixelRatio]}})}).then(()=>location.replace('/__done'))
  }
  const step=()=>{
    const p=window.HotoPreview,page=p?.journalPage
    if(!played){
      const buttons=text=>[...document.querySelectorAll('#journal button')].find(b=>b.textContent.trim()===text)
      if(page==='cover')tap('cover',$('#journal button'))
      if(page==='menu')tap('menu',kind!=='new game'?$('#journal .green'):buttons('New Game'))
      if(page==='difficulty')tap('difficulty',buttons('Easy'))
      if(page==='character')tap('character',buttons('Play as Boy'))
      if(page?.startsWith('story-')){tap(page,$('#journal button'));if(!hand&&page==='story-boy')choices??=now()+pace}
      if(p?.mode==='TutorialChoice'&&$('#journal').hidden){
        offered??=now()
        if(!hand){press('keydown','Enter','Enter',13);setTimeout(()=>press('keyup','Enter','Enter',13),40)}
      }
      if(p?.mode==='Playing'&&$('#loading').hidden&&$('#journal').hidden){
        played=-1
        requestAnimationFrame(()=>requestAnimationFrame(()=>{
          played=now();down=performance.now();press('keydown','KeyD','d',68)
          // Frame times while running, as a check that the picture stays smooth.
          let last=performance.now();const beat=t=>{const n=performance.now();frames.push(n-last);last=n;if(n-down<1500)requestAnimationFrame(beat)};requestAnimationFrame(beat)
          setTimeout(()=>{press('keyup','KeyD','d',68);setTimeout(record?tour:finish,400)},1500)
        }))
      }
    }
    if(!sent)requestAnimationFrame(step)
  }
  requestAnimationFrame(step)
  setTimeout(()=>{if(!sent){sent=true;fetch('/__result',{method:'POST',body:JSON.stringify({kind,failed:true,mode:window.HotoPreview?.mode,page:window.HotoPreview?.journalPage,hidden:document.hidden,errors,at:now()})})}},record||hand?170000:85000)
}

// One pacer for every response of a run. Each tick sends what the elapsed time allows, so
// coarse timers cannot lower the average speed. Every response first waits the latency.
function pacer(){
  const rate=(recording?400:mbps)*125,active=[]
  let last=0,credit=0,timer=null
  const tick=()=>{
    const now=performance.now()
    credit=Math.min(credit+(now-last)*rate,rate*60);last=now
    while(credit>=1&&active.length){
      const job=active.shift(),size=Math.min(1448,job.body.length-job.at,Math.floor(credit))
      if(job.res.destroyed)continue
      job.res.write(job.body.subarray(job.at,job.at+size));job.at+=size;credit-=size
      if(job.at<job.body.length)active.push(job);else job.res.end()
    }
    timer=active.length?setTimeout(tick,2):null
  }
  return (res,body)=>setTimeout(()=>{
    active.push({res,body,at:0})
    if(!timer){last=performance.now();credit=0;timer=setTimeout(tick,1)}
  },recording?0:80)
}
const packed=new Map(),recorded=[]
function serve(kind,port,next,follows){
  let resolve
  const answer=new Promise(r=>{resolve=r})
  const send=pacer()
  const server=http.createServer((req,res)=>{
    const route=decodeURIComponent(new URL(req.url,'http://localhost').pathname)
    if(route==='/__result'&&req.method==='POST'){
      let text='';req.on('data',d=>text+=d);req.on('end',()=>{res.end('ok');resolve(JSON.parse(text))});return
    }
    if(route==='/__profile'&&req.method==='POST'){
      const parts=[];req.on('data',d=>parts.push(d));req.on('end',()=>{recorded.push(Buffer.concat(parts));res.end('ok')});return
    }
    if(hand&&(route==='/__start'||route==='/__done')){
      const link=route==='/__start'?'/':next
      res.setHeader('Content-Type','text/html; charset=utf-8')
      return res.end(`<meta name="viewport" content="width=device-width"><body style="font:22px sans-serif;padding:2em;line-height:1.5"><script>navigator.wakeLock?.request('screen').catch(()=>{})</script>${link?`<p>${(route==='/__start'?kind:follows)==='resume'?'<b>Continue a saved game</b><br>Tap the journal as soon as you see it, then tap Continue. When the garden appears, let go. The child runs by itself for a moment.':'<b>New game</b><br>Tap the journal, then New Game. Choose and read at your normal speed. When the game asks about the tutorial, pick either answer, then let go.'}</p><p><a href="${link}" style="display:block;padding:1em;background:#173e34;color:#fff;text-align:center;border-radius:12px;text-decoration:none">Start</a></p>`:'All done. Thank you! You can close this tab and unplug the phone.'}`)
    }
    if(route==='/__done'){
      // Unloads the game and leaves one simple page. The next run opens in the same tab.
      res.setHeader('Content-Type','text/html; charset=utf-8')
      return res.end(`<meta name="viewport" content="width=device-width"><body style="font:20px sans-serif;padding:2em">${next?'HOTO test: next run starts shortly. Please leave this page open.':'HOTO test finished. You can close this tab.'}<script>navigator.wakeLock?.request('screen').catch(()=>{});${next?`setTimeout(()=>location.replace(${JSON.stringify(next)}),${desktop?600:5000})`:''}</script>`)
    }
    const file=path.resolve(root,'.'+(route==='/'?'/index.html':route))
    if(!file.startsWith(root+path.sep)||!fs.existsSync(file)||!fs.statSync(file).isFile())return res.writeHead(404).end()
    const {type,encoding,body}=content(route,file,kind)
    if(encoding)res.setHeader('Content-Encoding',encoding)
    res.setHeader('Content-Type',type);res.setHeader('Content-Length',body.length);res.setHeader('Cache-Control','no-cache')
    send(res,body)
  })
  server.listen(port,'127.0.0.1')
  return {server,answer}
}
function content(route,file,kind){
  const id=route+(route==='/'?kind:'')
  if(!packed.has(id)){
    const type=types[path.extname(file.replace(/\.br$/,''))]||'application/octet-stream'
    let body=fs.readFileSync(file),encoding=file.endsWith('.br')?'br':null
    if(route==='/')body=Buffer.from(body.toString().replace('<head>',()=>`<head><script>(${player})(${JSON.stringify(kind)},${kind==='new game'?'null':kind==='storm'?JSON.stringify({...JSON.parse(save),playerX:10,weather:2,character:'Girl'}):save},${recording},${process.argv.includes('--trace')},${pace},${hand})</script>`))
    if(!encoding&&/^(text|application\/(javascript|json))/.test(type)){body=zlib.brotliCompressSync(body);encoding='br'}
    packed.set(id,{type,encoding,body})
  }
  return packed.get(id)
}
async function open(url){
  if(desktop){
    const {chromium}=require('playwright'),browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader']})
    await (await browser.newPage({viewport:{width:432,height:768},isMobile:true,hasTouch:true,deviceScaleFactor:2.5,reducedMotion:'reduce'})).goto(url,{waitUntil:'commit'})
    return ()=>browser.close()
  }
  adb('shell','am','start','-a','android.intent.action.VIEW','-d',url,'com.android.chrome')
  return ()=>{}
}
;(async()=>{
  if(!desktop){
    const devices=adb('devices').split(/\r?\n/).slice(1).filter(l=>l.trim())
    if(devices.length!==1||!/\tdevice$/.test(devices[0].trimEnd()))throw Error('Connect one phone, unlock it and tap Allow. adb sees: '+(devices.join(', ')||'nothing'))
  }
  // Alternate, so a phone that warms up affects both kinds alike.
  const plan=recording?['resume','new game','storm'].map((kind,i)=>({run:i+1,kind,port:0})):
    hand?['resume','resume','resume','new game'].map((kind,i)=>({run:i<3?i+1:1,kind,port:0})):
    Array.from({length:runs*2},(_,i)=>({run:(i>>1)+1,kind:i%2?'new game':'resume',port:0})),reports=[]
  const first=20000+Math.floor(Math.random()*20000)
  plan.forEach((p,i)=>{p.port=first+i})
  // Prepare files beforehand, so compression never delays a run.
  for(const name of fs.readdirSync(root,{recursive:true}).map(n=>n.replaceAll('\\','/')))
    if(/\.(js|css|json|br)$/.test(name))content('/'+name,path.join(root,name))
  for(const kind of ['resume','new game','storm'])content('/',path.join(root,'index.html'),kind)
  const sites=plan.map((p,i)=>serve(p.kind,p.port,plan[i+1]&&`http://localhost:${plan[i+1].port}/`,plan[i+1]?.kind))
  let close
  try{
    if(!desktop)for(const p of plan)adb('reverse','tcp:'+p.port,'tcp:'+p.port)
    close=await open(`http://localhost:${first}/${hand?'__start':''}`)
    for(const [i,p] of plan.entries()){
      const result=await Promise.race([sites[i].answer,new Promise(r=>setTimeout(()=>r({kind:p.kind,failed:true,reason:'No answer. Is the phone unlocked with Chrome in front?'}),hand?900000:recording?180000:110000))])
      reports.push({run:p.run,...result})
      const {device,...short}=result;console.log(JSON.stringify({run:p.run,...short}))
      if(result.failed)throw Error('This run did not finish, so the test stopped.')
    }
    await new Promise(r=>setTimeout(r,1200))
  }finally{
    if(!desktop)for(const p of plan)try{adb('reverse','--remove','tcp:'+p.port)}catch{}
    await close?.()
  }
  if(recording){
    // One file per engine build. Counts from every session are joined.
    const total=Buffer.from(recorded[0])
    for(const part of recorded)for(let i=8;i<part.length;i+=4)if(part.readUInt32LE(i))total.writeUInt32LE(1,i)
    let used=0;for(let i=8;i<total.length;i+=4)if(total.readUInt32LE(i))used++
    fs.writeFileSync(process.env.HOTO_RECORD_TO,total)
    console.log('Recorded',recorded.length,'sessions,',used,'functions, to',process.env.HOTO_RECORD_TO);process.exit(0)
  }
  const out=path.join(evidence,(desktop?'desktop-check':'phone')+(process.argv.includes('--trace')?'-trace':'')+(pace?'-reading-pace':'')+(hand?'-by-hand':'')+'.json')
  fs.writeFileSync(out,JSON.stringify({measured:new Date().toISOString(),mbps,latencyMs:80,limitedBy:'server',name:process.env.HOTO_PHONE,device:reports[0].device,reports:reports.map(({device,...r})=>r)},null,1))
  console.log('Device',JSON.stringify(reports[0].device))
  process.exit(0)
})().catch(e=>{console.error(e.message);process.exit(1)})
