// Splits Unity's WebAssembly by what a real session runs. Binaryen's wasm-split ships with
// Unity's Web support. The deferred modules contain every remaining function.
import fs from 'node:fs'
import path from 'node:path'
import {execFileSync} from 'node:child_process'
import {readdirSync} from 'node:fs'
const features=['exception-handling','bulk-memory','sign-ext','mutable-globals','nontrapping-float-to-int','multivalue','simd'].map(f=>'--enable-'+f).concat('--disable-reference-types')
export function binaryen(tool){
  const version=fs.readFileSync('ProjectSettings/ProjectVersion.txt','utf8').match(/m_EditorVersion: (\S+)/)[1]
  const root=process.env.UNITY_EDITOR_ROOT||'C:/Program Files/Unity/Hub/Editor/'+version
  return path.join(root,'Editor/Data/PlaybackEngines/WebGLSupport/BuildTools/Emscripten/binaryen/bin',tool+'.exe')
}
const split=args=>execFileSync(binaryen('wasm-split'),args,{stdio:['ignore','pipe','pipe']})
export const instrument=(input,output)=>split(['--instrument',...features,input,'-o',output])
export function counts(file){
  const b=fs.readFileSync(file)
  return Array.from({length:(b.length-8)/4},(_,i)=>b.readUInt32LE(8+i*4))
}
function sections(wasm){
  let at=8
  const number=()=>{let r=0,s=0,b;do{b=wasm[at++];r+=(b&127)*2**s;s+=7}while(b>127);return r}
  const text=()=>{const n=number(),t=wasm.toString('utf8',at,at+n);at+=n;return t}
  const limits=()=>{const flags=wasm[at++];number();if(flags&1)number()}
  const types=[],imports=[]
  while(at<wasm.length){
    const id=wasm[at++],end=number()+at
    if(id===1)for(let n=number();n--;){
      if(wasm[at++]!==0x60)throw Error('Unexpected type')
      const list=()=>{const n=number(),v=[...wasm.subarray(at,at+n)];at+=n;return v}
      types.push([list(),list()])
    }
    if(id===2)for(let n=number();n--;){
      const module=text(),name=text(),kind=wasm[at++]
      if(kind===0)imports.push({module,name,type:number()})
      else if(kind===1){at++;limits()}
      else if(kind===2)limits()
      else if(kind===3)at+=2
      else{at++;number()}
    }
    at=end
  }
  return {types,imports}
}
// The startup module calls deferred functions through table slots. Binaryen would import one
// placeholder for each slot. Instead, describe the slots and let the page build an equivalent
// module of relay functions: load the owning part, then call the same slot again.
function relays(wasm,names){
  const {types,imports}=sections(wasm)
  const rows=imports.filter(i=>i.module.startsWith('placeholder.')).map(i=>[Number(i.name),i.type,names.indexOf(i.module.slice(12))]).sort((a,b)=>a[0]-b[0])
  const used=[...new Set(rows.map(r=>r[1]))],count=new Map(used.map(t=>[t,0]))
  for(const r of rows)count.set(r[1],count.get(r[1])+1)
  used.sort((a,b)=>count.get(b)-count.get(a))
  const order=new Map(used.map((t,i)=>[t,i])),out=[]
  const number=n=>{do{const b=n%128;n=Math.floor(n/128);out.push(n?b|128:b)}while(n)}
  number(used.length)
  for(const t of used)for(const list of types[t]){number(list.length);out.push(...list)}
  number(rows.length)
  // Separate columns compress better than interleaved rows.
  let last=-1
  for(const [slot] of rows){number(slot-last-1);last=slot}
  for(const [,type] of rows)number(order.get(type))
  for(const [,,part] of rows)number(part)
  return Buffer.from(out)
}
// Whatever the recorded sessions did not use is divided into many small modules. If the game
// needs one of these functions early, only its small module has to arrive, not the whole rest.
// Browsers also limit synchronous attachment to 8 MB.
function bodies(wasm){
  let at=8
  const number=()=>{let r=0,s=0,b;do{b=wasm[at++];r+=(b&127)*2**s;s+=7}while(b>127);return r}
  while(at<wasm.length){
    const id=wasm[at++],end=number()+at
    if(id===10)return Array.from({length:number()},()=>{const n=number();at+=n;return n})
    at=end
  }
}
export function divide(input,first,total,folder){
  const keep=new Set(first),rest=[]
  for(let i=0;i<total;i++)if(!keep.has(i))rest.push(i)
  // Equal shares of code, in the original order, which keeps related functions together.
  const weight=bodies(fs.readFileSync(input)),chunks=16,share=rest.reduce((s,i)=>s+weight[i],0)/chunks
  const groups=Array.from({length:chunks},(_,i)=>['later'+i,[]])
  let filled=0
  for(const i of rest){groups[Math.min(chunks-1,Math.floor(filled/share))][1].push(i);filled+=weight[i]}
  fs.writeFileSync(path.join(folder,'manifest.txt'),groups.map(([n,f])=>n+'\n'+f.join('\n')).join('\n\n')+'\n')
  const common=['--multi-split',...features,input,'--manifest='+path.join(folder,'manifest.txt'),'--out-prefix='+folder+path.sep,'--export-prefix=%','-o',path.join(folder,'start.wasm')]
  split(common)
  const relay=relays(fs.readFileSync(path.join(folder,'start.wasm')),groups.map(g=>g[0]))
  split([...common,'--no-placeholders'])
  const result=groups.map(([name])=>({name,file:path.join(folder,name+'.wasm')}))
  for(const part of result)if(fs.statSync(part.file).size>8e6)throw Error(part.name+' is too large')
  const module=new WebAssembly.Module(fs.readFileSync(path.join(folder,'start.wasm')))
  const table=WebAssembly.Module.exports(module).find(e=>e.kind==='table').name
  for(const part of result){
    // Prove that every import of a deferred module is satisfied by the startup module.
    const exported=new Set(WebAssembly.Module.exports(module).map(e=>e.name))
    for(const i of WebAssembly.Module.imports(new WebAssembly.Module(fs.readFileSync(part.file))))
      if(i.module!=='primary'||!exported.has(i.name))throw Error(part.name+' import '+i.module+'.'+i.name)
  }
  if(WebAssembly.Module.imports(module).some(i=>i.module!=='a'))throw Error('Unexpected startup import')
  return {start:path.join(folder,'start.wasm'),parts:result,table,relay}
}
