'use strict'
const el=selector=>document.querySelector(selector)
const canvas=el('canvas'), kit=window.SaverGame
const slot='hoto.unity.campaign.v1'
// Unity requests this exact context when it starts. Creating it now lets the browser set up
// the graphics device during the download. The same canvas then returns the same context.
window.HotoGraphics=(()=>{
  const gl=canvas.getContext('webgl2',{alpha:true,depth:true,stencil:true,antialias:false,premultipliedAlpha:false,
    preserveDrawingBuffer:false,powerPreference:'high-performance',failIfMajorPerformanceCaveat:false})
  if(!gl)return null
  const state=new Map([[gl.UNPACK_ALIGNMENT,4]]),original=gl.pixelStorei
  gl.pixelStorei=(name,value)=>{state.set(name,value);original.call(gl,name,value)}
  // A first command and a fence, never waited on.
  gl.clear(gl.COLOR_BUFFER_BIT);gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE,0);gl.flush()
  // Unity turns on every extension as it starts, and a phone needs up to 20 ms for each. The
  // browser remembers the ones turned on here, one per idle moment of the download.
  const extensions=gl.getSupportedExtensions().filter(name=>!/lose_context|debug/.test(name))
  const idle=window.requestIdleCallback||(run=>setTimeout(run,20))
  const next=()=>{const name=extensions.shift();if(name){gl.getExtension(name);idle(next)}}
  idle(next)
  return {get:name=>state.get(name)??(name===gl.UNPACK_COLORSPACE_CONVERSION_WEBGL?gl.BROWSER_DEFAULT_WEBGL:0)}
})()
let instance, mode, active=false, exited=false, config, format, t, journal
let stream, engine, villageDone=false, musicReady=false, musicExt, fraction=0, holding=0
// The same area fades are driven by Unity. Cache one compressed mix per track.
const tracks=['Diary','Shore','Woodland','Garden','Market','Cottage','Bank'].map(name=>({name,offset:0}))
let audio
function startTrack(track){
  if(!audio||audio.state!=='running'||track.source||!track.wanted||!track.buffer)return
  const source=audio.createBufferSource()
  source.buffer=track.buffer
  source.loop=true
  source.connect(track.gain)
  track.started=audio.currentTime
  source.start(0,track.offset)
  track.source=source
}
function unlock(){
  if(!audio||document.hidden)return
  audio.resume().then(()=>tracks.forEach(startTrack)).catch(()=>{})
}
function music(index,volume,playing){
  if(!window.AudioContext)return
  if(!audio){
    audio=new AudioContext()
    musicExt=new Audio().canPlayType('audio/ogg; codecs="opus"')?'ogg':'m4a'
    for(const item of tracks){
      item.gain=audio.createGain()
      item.gain.gain.value=0
      item.gain.connect(audio.destination)
    }
    for(const type of ['pointerdown','keydown','touchend'])document.addEventListener(type,unlock,{passive:true})
    document.addEventListener('visibilitychange',()=>document.hidden?audio.suspend().catch(()=>{}):unlock())
  }
  const track=tracks[index]
  track.gain.gain.value=Math.max(0,Math.min(1,volume))
  if(playing)prepareTrack(track)
  track.wanted=playing
  if(playing)startTrack(track)
  else if(track.source){
    track.offset=(track.offset+audio.currentTime-track.started)%track.buffer.duration
    track.source.stop()
    track.source.disconnect()
    track.source=null
  }
}
function prepareTrack(item,ahead){
  // The journal's music is only fading out here. Fetch it with the rest, not before the village's.
  if(item===tracks[0]&&mode==='Playing'&&!ahead)return
  // Music never competes with the engine and the first scene for a slow connection.
  if(!audio||!musicReady||item.fetching||item.buffer||performance.now()<(item.retry||0))return
  item.fetching=true
  fetch('assets/music/'+item.name+'.'+musicExt,{cache:'force-cache'})
    .then(r=>r.arrayBuffer()).then(bytes=>audio.decodeAudioData(bytes))
    .then(buffer=>{item.buffer=buffer;startTrack(item)})
    .catch(()=>{item.retry=performance.now()+5000;item.fetching=false})
}
function emit(method,payload){
  try {
    const result=payload===undefined?kit[method]():kit[method](payload)
    result?.catch?.(()=>console.warn(method))
  } catch {console.warn(method)}
}
function exit(){
  if(exited)return
  exited=true
  active=false
  emit('exit')
}
function signal(key,value){
  switch(key){
    case 'start':
      if(active)return
      active=true;exited=false
      emit('start');return
    case 'levelStart': emit(key,{level:value});return
    case 'progress': emit(key,{percent:value});return
    case 'levelComplete': emit(key,{level:1,score:value});return
    case 'score':case 'complete':emit(key,{score:value});return
    case 'exit':exit();return
  }
  mode=key
  if(window.HotoPreview)window.HotoPreview.mode=mode
}
function updateStream(){
  const percent=villageDone?null:Math.floor(100*(.55*Math.min(1,fraction)+.45*stream.progressShare()))
  el('progress').hidden=percent===null
  if(percent!==null)el('progress').value=percent/100
  el('#status').textContent=percent===null?'':t('loading',{percent})
}
function overlay(){
  el('#loading').hidden=false
  updateStream()
}
function askRetry(){
  overlay()
  el('#status').textContent=t('failure')
  el('#retry').hidden=false
  el('#retry').onclick=()=>location.reload()
}
function fail(error){
  console.error(error)
  askRetry()
}
function stage(phase){
  const preview=window.HotoPreview
  if(preview)preview[phase]=performance.now()
  if(phase==='waiting'&&!villageDone)overlay()
  if(phase==='hold'){
    // The player reached a place whose pictures are still arriving. Time stands still.
    // Short waits pass without flashing the loading layer.
    holding=setTimeout(overlay,300)
    if(preview)(preview.holds??=[]).push([mode,Math.round(performance.now())])
  }
  if(phase==='resume'){
    clearTimeout(holding)
    el('#loading').hidden=true
    el('#retry').hidden=true
    canvas.focus()
    preview?.holds?.at(-1).push(Math.round(performance.now()))
  }
  if(phase==='village'){
    villageDone=true
    el('#loading').hidden=true
    // The other areas' music comes last, once scenery, engine and sounds are complete.
    stream.rest(engine).then(()=>{for(const item of tracks)prepareTrack(item,true)}).catch(console.warn)
    if(journal?.visible){
      journal.flush()
      // Unity takes over an untouched cover once its own diary pictures are in place.
      const wait=()=>{
        if(!journal.visible||journal.inUse)return
        if(stream.artReady('Coastal/title_diary')&&stream.artReady('Coastal/menu_title_sky'))journal.nativeReady()
        else setTimeout(wait,50)
      }
      wait()
    }else canvas.focus()
    // The current area's score first. The others follow the scenery and engine.
    setTimeout(()=>{
      musicReady=true
      for(const item of tracks)if(item.wanted)prepareTrack(item)
    },700)
  }
}
function snapshots(){
  try {return JSON.parse(localStorage.getItem(slot))||[]} catch {return []}
}
function read(index){
  const current=snapshots()[index]
  return typeof current==='string'?current:''
}
function write(json){
  try {
    if(!json){localStorage.removeItem(slot);return 1}
    const state=JSON.parse(json)
    const history=[json]
    for(const previous of snapshots()){
      try{
        if(JSON.parse(previous).campaignId===state.campaignId){history.push(previous);break}
      }catch{}
    }
    localStorage.setItem(slot,JSON.stringify(history))
    return 1
  }catch{return 0}
}
function text(strings,key,values={}){
  return strings[key].replace(/\{(\w+)\}/g,(_,k)=>format.format(values[k]))
}
async function load(){
  const [catalog,resolved]=await Promise.all([fetch('src/catalog.json.br').then(r=>r.json()),kit.ready()])
  config=resolved
  const lang=config.player?.language==='id'?'id':'en'
  document.documentElement.lang=lang
  format=new Intl.NumberFormat(lang==='id'?'id-ID':'en')
  const strings={...catalog.english,...config.strings}
  t=(key,values)=>text(strings,key,values)
  el('h1').textContent=t('title')
  el('#sub').textContent=document.title=t('name')
  el('#retry').textContent=t('retry')
  const settings={}
  for(const [key,rule] of Object.entries(catalog.rules)){
    const value=config.settings?.[key]??rule.default
    if(!Number.isFinite(value)||value<rule.minimum||value>rule.maximum||(rule.type==='integer'&&!Number.isInteger(value)))throw Error(key)
    settings[key]=value
  }
  if(settings.mediumMortgage>settings.hardMortgage) throw Error('hardMortgage')
  config.settings=settings
  const translations=Object.entries(catalog.source).map(([key,source])=>({source,value:strings[key]}))
  function language(code){
    const locale=code==='id'?'id':'en'
    const selected=locale===lang?strings:locale==='id'?catalog.indonesian:catalog.english
    document.documentElement.lang=locale
    format=new Intl.NumberFormat(locale==='id'?'id-ID':'en')
    t=(key,values)=>text(selected,key,values)
  }
  // Choose the first pictures from the actual save. A new campaign opens at home.
  let save
  for(let i=0;i<2&&!save;i++)try{const saved=JSON.parse(read(i));if(saved?.campaignId&&!saved.terminal)save=saved}catch{}
  stream=HotoStream({catalog,save,language:lang})
  engine=HotoEngine(catalog.engine)
  stream.progress=()=>{if(!el('#loading').hidden&&!villageDone)updateStream()}
  stream.failed=()=>{if(!el('#loading').hidden||journal?.visible)askRetry()}
  let waiting=2
  const arrived=()=>{if(--waiting===0)stream.start()}
  engine.received=arrived
  // A page turn delays Unity's start by at most a second and a half in total.
  let pageLimit=Infinity
  engine.quiet=async()=>{
    pageLimit=performance.now()+1500
    while(journal?.reader===3&&performance.now()<pageLimit)await new Promise(requestAnimationFrame)
  }
  const observer=new PerformanceObserver(list=>{
    if(list.getEntries().some(e=>e.name.includes(catalog.build.data))){observer.disconnect();arrived()}
  })
  observer.observe({type:'resource',buffered:true})
  // Scenery must arrive even where resource timing is unavailable.
  setTimeout(stream.start,6000)
  window.HotoHost={config:{language:lang,settings:JSON.stringify(settings),translations},read,write,signal,music,language,stage,fail,
    texture:stream.texture,sceneReady:stream.sceneReady,artReady:stream.artReady,nextArt:stream.nextArt,
    partSize:stream.partSize,needPart:name=>{stream.get(name)},takePart:stream.takePart,journalInUse:()=>{const reader=journal?.reader||0;return reader===3&&performance.now()>pageLimit?2:reader},
    number:raw=>Number.isFinite(Number(raw))?format.format(Number(raw)):raw}
  document.addEventListener('visibilitychange',()=>{if(document.hidden&&active)instance?.SendMessage('HOTO Campaign','BrowserBackground')})
  window.addEventListener('pagehide',event=>{if(active&&!event.persisted)exit()})
  const files=catalog.build
  if(window.openHotoJournal){
    const labels=Object.fromEntries(translations.map(({source,value})=>[source,value]))
    try{
      journal=await window.openHotoJournal({
        labels,lang,read,
        ready:()=>!!instance&&villageDone,
        play:()=>{if(!audio)music(0,.34,true);unlock()},
        send:command=>instance.SendMessage('HOTO Campaign','BrowserJournal',command),
        focus:()=>canvas.focus(),
        waiting:overlay,chosen:stream.choose
      })
    }catch(error){
      console.warn('Using the Unity journal',error)
      el('#journal').hidden=true
    }
  }
  const script=document.createElement('script')
  await new Promise((resolve,reject)=>{
    script.src=files.loader
    script.onload=resolve
    script.onerror=reject
    document.head.append(script)
  })
  instance=await createUnityInstance(canvas,{
    instantiateWasm:engine.instantiateWasm,
    dataUrl:files.data,frameworkUrl:files.framework,codeUrl:catalog.engine.start.path,streamingAssetsUrl:'StreamingAssets',
    companyName:catalog.company,productName:catalog.product,productVersion:catalog.version,
    devicePixelRatio:Math.min(devicePixelRatio,innerWidth<640?1.25:1.5),
    // Unity's default is a browser alert. The last save is intact, so offer to reopen it.
    errorHandler:message=>{fail(Error(String(message).slice(0,300)));return true}
  },value=>{
    fraction=value
    if(!el('#loading').hidden&&!villageDone)updateStream()
  })
  if(window.HotoPreview)window.HotoPreview.engineMs=performance.now()
  if(!journal?.visible)canvas.focus()
  else journal.flush()
}
load().catch(async error=>{
  console.error(error)
  el('#loading').hidden=false
  const strings=(await (await fetch('asset-config.json')).json()).strings
  el('#status').textContent=strings.failure
  el('#retry').textContent=strings.retry
  el('#retry').hidden=false
  el('#retry').onclick=()=>location.reload()
})

