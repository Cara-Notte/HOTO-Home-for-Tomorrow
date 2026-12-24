'use strict'
// Delivery only. Everything here fetches the original engine code, pictures and recordings
// in the order the current save needs them. No game rules, scenes or stand-ins live here.
window.HotoStream=function({catalog,save,language}){
  const preview=window.HotoPreview
  const sleep=ms=>new Promise(r=>setTimeout(r,ms))
  const online=()=>navigator.onLine===false?new Promise(r=>addEventListener('online',r,{once:true})):null
  const state={failed:null,progress:()=>{},started:false}

  // ---- Verified, cached, retried downloads ----
  const files=new Map()
  function entry(name){
    if(!files.has(name))files.set(name,{name,info:catalog.files[name],received:0,task:null,bytes:null})
    return files.get(name)
  }
  async function attempt(item,force){
    const {path,bytes:size,hash}=item.info
    const url=new URL(path,document.baseURI)
    url.searchParams.set('v',hash.slice(0,16))
    let cache,hit
    try{
      if(window.caches){
        cache=await caches.open('hoto-parts-v2')
        if(!force)hit=await cache.match(url)
      }
    }catch{}
    const response=hit||await fetch(url,{cache:force?'reload':'default'})
    if(!response.ok)throw Error(path+' '+response.status)
    const bytes=new Uint8Array(size),reader=response.body.getReader()
    item.received=0
    for(;;){
      const part=await reader.read()
      if(part.done)break
      if(item.received+part.value.length>size)throw Error(path+' length')
      bytes.set(part.value,item.received)
      item.received+=part.value.length
      state.progress()
    }
    if(item.received!==size)throw Error(path+' incomplete')
    if(window.crypto?.subtle){
      const digest=new Uint8Array(await crypto.subtle.digest('SHA-256',bytes))
      if(Array.from(digest,b=>b.toString(16).padStart(2,'0')).join('')!==hash)throw Error(path+' version')
    }
    item.cached=!!hit
    if(cache&&!hit)cache.put(url,new Response(bytes)).then(async()=>{
      for(const request of await cache.keys()){
        const old=new URL(request.url)
        if(old.pathname===url.pathname&&old.href!==url.href)await cache.delete(request)
      }
    }).catch(()=>{})
    return bytes
  }
  function get(name){
    const item=entry(name)
    return item.task??=(async()=>{
      for(let tries=0;;tries++){
        try{return item.bytes=await attempt(item,tries>0)}
        catch(error){
          console.warn(error.message)
          // Before play, tell the player after a few tries. Later parts keep trying quietly,
          // and a scene that needs one shows the loading layer until it arrives.
          if(tries>=3&&(!state.started||item.wanted))state.failed?.(name)
          await online()
          await sleep(Math.min(15000,600*2**tries))
        }
      }
    })()
  }

  // ---- Pictures ----
  const pictures=new Map(),packs=new Map(),warm=[]
  const flipped=(async()=>{
    // Unity stores rows bottom first. Older browsers flip during upload instead.
    try{
      const c=document.createElement('canvas');c.width=1;c.height=2
      const g=c.getContext('2d');g.fillStyle='#f00';g.fillRect(0,0,1,1);g.fillStyle='#00f';g.fillRect(0,1,1,1)
      const map=await createImageBitmap(await new Promise(r=>c.toBlob(r)),{imageOrientation:'flipY',premultiplyAlpha:'none',colorSpaceConversion:'none'})
      g.clearRect(0,0,1,2);g.drawImage(map,0,0)
      return g.getImageData(0,0,1,1).data[2]>200
    }catch{return false}
  })()
  async function decode(blob){
    if(await flipped)return {source:await createImageBitmap(blob,{imageOrientation:'flipY',premultiplyAlpha:'none',colorSpaceConversion:'none'}),flip:false}
    const img=new Image(),url=URL.createObjectURL(blob)
    img.src=url
    await img.decode()
    URL.revokeObjectURL(url)
    return {source:img,flip:true}
  }
  for(const [name,pack] of Object.entries(catalog.packs)){
    packs.set(name,{...pack,name,pieces:pack.items.map(([key,offset,length,x,y])=>({key,offset,length,x,y,pack:name})),done:false})
    for(const piece of packs.get(name).pieces){
      if(!pictures.has(piece.key))pictures.set(piece.key,{key:piece.key,pieces:[],texture:null,left:0,onDemand:!!pack.onDemand})
      const picture=pictures.get(piece.key)
      piece.picture=picture;picture.pieces.push(piece);picture.left++
    }
  }
  const stores=['UNPACK_FLIP_Y_WEBGL','UNPACK_PREMULTIPLY_ALPHA_WEBGL','UNPACK_COLORSPACE_CONVERSION_WEBGL','UNPACK_ALIGNMENT','UNPACK_ROW_LENGTH','UNPACK_SKIP_ROWS','UNPACK_SKIP_PIXELS']
  function upload(piece){
    const {gl,texture,mips}=piece.picture
    const keep=[gl.getParameter(gl.TEXTURE_BINDING_2D),gl.getParameter(gl.PIXEL_UNPACK_BUFFER_BINDING)]
    // Reading some of these back would stall for the graphics process, so host.js notes them.
    const store=stores.map(n=>window.HotoGraphics.get(gl[n]))
    gl.bindTexture(gl.TEXTURE_2D,texture)
    gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER,null)
    const values=[piece.image.flip,false,gl.NONE,4,0,0,0]
    stores.forEach((n,i)=>gl.pixelStorei(gl[n],values[i]))
    gl.texSubImage2D(gl.TEXTURE_2D,0,piece.x,piece.y,gl.RGBA,gl.UNSIGNED_BYTE,piece.image.source)
    stores.forEach((n,i)=>gl.pixelStorei(gl[n],store[i]))
    if(--piece.picture.left===0&&mips)gl.generateMipmap(gl.TEXTURE_2D)
    gl.bindTexture(gl.TEXTURE_2D,keep[0])
    gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER,keep[1])
    piece.image.source.close?.()
    piece.image=null
    piece.shown=true
  }
  const queue=[]
  let pumping=false
  function pump(){
    // Before play, upload at once. During play, stay inside a small slice of each frame.
    const limit=performance.now()+(state.started?3:1000)
    while(queue.length&&performance.now()<limit)upload(queue.shift())
    pumping=queue.length>0
    if(pumping)requestAnimationFrame(pump)
  }
  function show(piece,now){
    if(piece.shown||!piece.image||!piece.picture.texture||piece.queued)return
    if(now){upload(piece);return}
    piece.queued=true
    queue.push(piece)
    if(!pumping){pumping=true;state.started?requestAnimationFrame(pump):pump()}
  }
  async function prepare(piece){
    if(piece.image||piece.shown||piece.decoding)return
    piece.decoding=true
    piece.image=await decode(piece.blob)
    piece.blob=null
    show(piece)
  }
  function open(name){
    const pack=packs.get(name)
    return pack.task??=(async()=>{
      const bytes=await get('art/'+name)
      for(const piece of pack.pieces)piece.blob=new Blob([bytes.subarray(piece.offset,piece.offset+piece.length)],{type:bytes[piece.offset]===255?'image/jpeg':'image/webp'})
      entry('art/'+name).bytes=null
      if(!pack.onDemand){
        await Promise.all(pack.pieces.map(prepare))
        for(const key of new Set(pack.pieces.map(p=>p.key)))warm.push(key)
      }else for(const piece of pack.pieces)if(piece.picture.texture)prepare(piece)
      pack.done=true
    })()
  }
  function texture(gl,key,width,height,mips){
    const picture=pictures.get(key)
    if(!picture)throw Error('picture '+key)
    const handle=gl.createTexture(),bound=gl.getParameter(gl.TEXTURE_BINDING_2D)
    gl.bindTexture(gl.TEXTURE_2D,handle)
    // Storage starts transparent. Pictures are sRGB in this linear-color project.
    gl.texStorage2D(gl.TEXTURE_2D,mips?1+Math.floor(Math.log2(Math.max(width,height))):1,gl.SRGB8_ALPHA8,width,height)
    const filter=mips?gl.LINEAR:gl.NEAREST
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,mips?gl.LINEAR_MIPMAP_LINEAR:filter)
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,filter)
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE)
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE)
    gl.bindTexture(gl.TEXTURE_2D,bound)
    Object.assign(picture,{gl,texture:handle,mips})
    for(const piece of picture.pieces){
      if(piece.image)show(piece,true)
      else if(piece.blob)prepare(piece)
    }
    return handle
  }

  // ---- What does this place need? ----
  const hero=flags=>flags&1?'girl':'boy'
  function needs(place,left,right,flags){
    const level=flags>>2,list=['hud',hero(flags),'base']
    if(place==='BankInterior')return [...list,'lobby']
    if(place==='Interior'){
      list.push('room')
      if(level)list.push('room'+level)
      if(flags&2)list.push('mom')
      return list
    }
    for(const pack of packs.values())
      if(pack.x&&pack.x.some(([a,b])=>a<right&&b>left))list.push(pack.name)
    if(flags&2&&left<4.6&&right>2.6)list.push('mom')
    return list
  }
  const settled=name=>{const pack=packs.get(name);return pack.done&&pack.pieces.every(p=>p.shown||!p.picture.texture)}
  function rush(name){
    entry('art/'+name).wanted=true
    open(name)
  }
  // The journal knows the child before the game does.
  function choose(character){
    const wanted=character==='Girl'?'girl':'boy',place=opening.findIndex(n=>n==='girl'||n==='boy')
    if(!save&&!begun)opening[place]=wanted
    else open(wanted)
  }
  // Stay ahead of the player. A run covers twelve units in about two and a half seconds, so
  // fetch the nearest missing scenery within that distance, two groups at a time.
  const ahead=new Set()
  let centre=null,heading=0
  function follow(left,right){
    const now=(left+right)/2
    if(centre!==null&&Math.abs(now-centre)>.01)heading=Math.sign(now-centre)
    centre=now
    for(const name of ahead)if(packs.get(name).done)ahead.delete(name)
    if(ahead.size>1)return
    let nearest,best=12
    for(const pack of packs.values()){
      if(!pack.x||pack.task)continue
      for(const [a,b] of pack.x){
        // Scenery behind a running player can wait a little.
        const gap=Math.max(a-right,left-b)+(heading*((a+b)/2-now)<0?6:0)
        if(gap<best){best=gap;nearest=pack.name}
      }
    }
    if(nearest){ahead.add(nearest);open(nearest)}
  }
  function sceneReady(place,left,right,flags){
    let ready=1
    // Indoors, prepare the street outside the door.
    const door=place==='Interior'?0:place==='BankInterior'?33.5:null
    if(state.started)door===null?follow(left,right):follow(door-4,door+4)
    for(const name of needs(place,left,right,flags))if(!settled(name)){rush(name);ready=0}
    return ready
  }
  function artReady(key){
    if(!key)return opening.every(settled)?1:0
    const picture=pictures.get(key)
    if(picture.texture&&picture.left===0)return 1
    if(!picture.texture&&picture.pieces.every(p=>packs.get(p.pack).done))return 1
    for(const piece of picture.pieces)rush(piece.pack)
    return 0
  }

  // ---- Order ----
  // The world camera shows 5.4 units above and below its centre, whatever the screen shape.
  // The extra width covers the first steps in either direction.
  const half=5.4*innerWidth/Math.max(1,innerHeight)+2
  const outside=save&&save.location!=='Interior'&&save.location!=='BankInterior'
  const flags=save?(save.character==='Girl'?1:0)|(save.cured?2:0)|(save.houseLevel||0)<<2:0
  const at=outside?Math.max(-32+half,Math.min(38.1-half,save.playerX)):0
  const opening=needs(save?save.location:'Interior',at-half,at+half,flags)
  // The engine and its data need every byte of a slow connection first. The pictures then
  // arrive while Unity initializes, which would otherwise leave the connection idle.
  let begun
  const start=()=>begun??=Promise.all(opening.map(open))
  // Signs in other languages need their font before the world can be built.
  if(language!=='en')get('fonts')
  const parts={fonts:'fonts',foley:'foley',ambience:'ambience'}
  async function rest(engine){
    state.started=true
    const distance=pack=>pack.x?Math.min(...pack.x.map(([a,b])=>Math.max(0,a-at,at-b))):60
    // Rooms are entered through the cottage door in the middle of the map.
    const reach=pack=>pack.name==='room'?Math.abs(at)+5:distance(pack)
    const near=[...packs.values()].filter(p=>p.x||p.name==='room').sort((a,b)=>reach(a)-reach(b))
    const close=near.filter(p=>reach(p)<14).map(p=>p.name),far=near.filter(p=>reach(p)>=14).map(p=>p.name)
    // The child crosses a whole screen in under two seconds, so scenery within a short walk
    // comes first (follow), beside the footsteps and action sounds. The rest of the engine
    // waits for that, but never longer than two and a half seconds.
    const storm=save&&save.weather?['ambience']:[]
    const order=['foley','room','calm','book','engine:rest',...close,...storm,'ambience','menu',...far,'fonts','lobby','events',
      flags&1?'boy':'girl','room1','room2','mom','story','endings','extra']
    const jobs=[...new Set(order)]
    // Two lanes keep the connection busy while leaving room for anything the player walks into.
    const lane=async()=>{
      while(jobs.length){
        const job=jobs.shift()
        if(job==='calm')for(const end=performance.now()+2500;performance.now()<end&&(await sleep(60),ahead.size););
        else if(job==='engine:rest')await engine.finish()
        else if(parts[job])await get(job)
        else await open(job)
      }
    }
    await Promise.all([lane(),lane()])
    if(preview)preview.complete=performance.now()
  }
  return Object.assign(state,{get,start,rest,choose,opening,texture,sceneReady,artReady,
    progressShare(){
      const list=[...opening.map(n=>'art/'+n),...(language!=='en'?['fonts']:[])].map(entry)
      return list.reduce((s,i)=>s+i.received,0)/list.reduce((s,i)=>s+i.info.bytes,0)
    },
    partSize:name=>entry(name).bytes?.length||0,
    takePart(name){const item=entry(name),bytes=item.bytes;item.bytes=null;return bytes},
    nextArt(){
      while(warm.length){const key=warm.shift();if(!pictures.get(key).texture)return key}
      return [...packs.values()].every(p=>p.done)?'end':''
    },
    pending:()=>[...packs.values()].filter(p=>!p.done).map(p=>p.name)})
}
