'use strict'
// Unity's compiled engine in a startup module and later modules, split by function with
// Binaryen's wasm-split. All functions remain. A call into a module that has not been
// attached yet loads it on the spot and then continues with the same arguments.
window.HotoEngine=function(files){
  let exports,table
  const later=files.later.map((info,index)=>({...info,index}))
  const url=info=>info.path+'?v='+info.hash.slice(0,16)
  const log=[]
  if(window.HotoPreview)window.HotoPreview.engineCalls=log
  function now(part,slot){
    if(part.done)return
    const began=performance.now()
    if(!part.module){
      // Compiled code cannot pause halfway, so a dropped connection is retried here for a while.
      let request
      for(;;){
        request=new XMLHttpRequest()
        request.open('GET',url(part),false)
        request.overrideMimeType('text/plain; charset=x-user-defined')
        try{request.send();if(request.status===200)break}catch{}
        if(performance.now()-began>12000)throw Error('engine part '+part.index)
        for(const pause=performance.now()+400;performance.now()<pause;);
      }
      const text=request.responseText,bytes=new Uint8Array(text.length)
      for(let i=0;i<bytes.length;i++)bytes[i]=text.charCodeAt(i)
      part.module=new WebAssembly.Module(bytes)
    }
    new WebAssembly.Instance(part.module,{primary:exports})
    part.done=true
    log.push({part:part.index,slot,ms:Math.round(performance.now()-began),at:Math.round(performance.now())})
  }
  // One relay per deferred table slot: attach the owning part, then repeat the call. Each
  // is a tiny WebAssembly function, so numbers of every width pass through unchanged.
  function relays(list){
    let at=0
    const read=()=>{let r=0,s=0,b;do{b=list[at++];r+=(b&127)*2**s;s+=7}while(b>127);return r}
    const types=Array.from({length:read()},()=>[0,0].map(()=>{const n=read(),v=list.subarray(at,at+n);at+=n;return v}))
    const count=read(),slots=new Uint32Array(count),kinds=new Uint16Array(count),owners=new Uint8Array(count)
    for(let i=0,last=-1;i<count;i++)last=slots[i]=last+1+read()
    for(let i=0;i<count;i++)kinds[i]=read()
    for(let i=0;i<count;i++)owners[i]=read()
    const out=new Uint8Array(1<<22)
    let end=0
    const put=(...bytes)=>{for(const b of bytes)out[end++]=b}
    const num=n=>{do{const b=n%128;n=Math.floor(n/128);out[end++]=n?b|128:b}while(n)}
    const signed=n=>{for(;;){const b=n&127;n>>=7;if(n===0&&!(b&64)){out[end++]=b;return}out[end++]=b|128}}
    const section=(id,write)=>{
      out[end++]=id
      const start=end;end+=5;write()
      // Fixed-width length, padded as the format allows.
      let n=end-start-5
      for(let i=0;i<5;i++){out[start+i]=n&127|(i<4?128:0);n>>>=7}
    }
    put(0,97,115,109,1,0,0,0)
    section(1,()=>{num(types.length+1);put(0x60,2,0x7f,0x7f,0);for(const t of types){put(0x60);for(const v of t){num(v.length);put(...v)}}})
    section(2,()=>{num(2);put(1,101,1,110,0,0,1,101,1,116,1,0x70,0,0)})
    section(3,()=>{num(count);for(let i=0;i<count;i++)num(kinds[i]+1)})
    section(9,()=>{
      const runs=[]
      for(let i=0;i<count;i++)if(i&&slots[i]===slots[i-1]+1)runs.at(-1)[1]++;else runs.push([i,1])
      num(runs.length)
      for(const [first,length] of runs){put(0,0x41);signed(slots[first]);put(0x0b);num(length);for(let i=0;i<length;i++)num(first+i+1)}
    })
    section(10,()=>{
      num(count)
      for(let i=0;i<count;i++){
        const place=end++
        put(0,0x41);signed(owners[i]);put(0x41);signed(slots[i]);put(0x10,0)
        for(let p=0;p<types[kinds[i]][0].length;p++){put(0x20);num(p)}
        put(0x41);signed(slots[i]);put(0x11);num(kinds[i]+1);put(0,0x0b)
        if(end-place-1>127)throw Error('relay size')
        out[place]=end-place-1
      }
    })
    return out.slice(0,end)
  }
  async function relayModule(){
    if(!files.relay)return null
    const response=await fetch(url(files.relay),{credentials:'same-origin'})
    if(!response.ok)throw Error('engine '+response.status)
    return WebAssembly.compile(relays(new Uint8Array(await response.arrayBuffer())))
  }
  async function attach(part){
    for(let tries=0;!part.done;tries++){
      try{
        part.module??=await compile(part)
        if(!part.done){
          await WebAssembly.instantiate(part.module,{primary:exports})
          part.done=true
        }
      }catch(error){
        console.warn('engine part',part.index,error.message)
        await new Promise(r=>setTimeout(r,Math.min(15000,600*2**tries)))
      }
    }
  }
  async function compile(info){
    const response=await fetch(url(info),{credentials:'same-origin'})
    if(!response.ok)throw Error('engine '+response.status)
    return WebAssembly.compileStreaming(response)
  }
  const api={
    received:null,quiet:null,
    instantiateWasm(info,done){
      ;(async()=>{
        for(let tries=0;;tries++){
          try{
            const [module,relay]=await Promise.all([compile(files.start),relayModule()])
            api.received?.()
            const instance=await WebAssembly.instantiate(module,info)
            exports=instance.exports
            table=exports[files.table]
            if(relay)await WebAssembly.instantiate(relay,{e:{n:(index,slot)=>now(later[index],slot),t:table}})
            if(window.HotoPreview)window.HotoPreview.engine=exports
            await api.quiet?.()
            done(instance,module)
            return
          }catch(error){
            if(tries===3)throw error
            await new Promise(r=>setTimeout(r,600*2**tries))
          }
        }
      })().catch(error=>window.HotoHost.fail(error))
      return {}
    },
    async finish(){
      const waiting=[...later],lane=async()=>{while(waiting.length)await attach(waiting.shift())}
      await Promise.all([lane(),lane()])
    }
  }
  return api
}
