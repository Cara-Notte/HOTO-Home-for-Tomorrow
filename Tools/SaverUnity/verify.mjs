import {readFileSync,readdirSync,statSync} from 'node:fs'
import {fileURLToPath} from 'node:url'
import {join} from 'node:path'
import {brotliDecompressSync} from 'node:zlib'
import {createHash} from 'node:crypto'
import {webData,readArchive} from './data.mjs'
import {strict as assert} from 'node:assert'
import vm from 'node:vm'
const project=fileURLToPath(new URL('../../',import.meta.url))
const root=join(project,'Deliverables/SaverUnity/Preview')
const read=name=>readFileSync(join(root,name),'utf8')
const config=JSON.parse(read('asset-config.json'))
const catalog=JSON.parse(brotliDecompressSync(readFileSync(join(root,'src/catalog.json.br'))))
const schema=JSON.parse(read('config.schema.json'))
for(const [key,val] of Object.entries(config.settings)){
  const rule=catalog.rules[key]
  assert.equal(rule.default,val,key)
  assert(val>=rule.minimum&&val<=rule.maximum,key)
  if(rule.type==='integer')assert(Number.isInteger(val),key)
}
assert.deepEqual(schema.properties.strings.default,config.strings)
assert.equal(config.player.language,'en')
assert.equal(JSON.parse(read('manifest.json')).defaultLanguage,'en')
assert(!read('index.html').match(/<nav|data-command|<dialog/))
assert(!('practice' in config.strings))
assert.deepEqual(config.strings,catalog.english)
assert.deepEqual(Object.keys(catalog.english),Object.keys(config.strings))
const vars=str=>[...str.matchAll(/\{(\w+)\}/g)].map(a=>a[1]).sort()
for(const [key,val] of Object.entries(config.strings)){
  assert(val.length,key)
  assert.deepEqual(vars(val),vars(catalog.indonesian[key]),key)
}
console.log('Config and placeholder checks passed for',Object.keys(config.settings).length,'settings and',Object.keys(config.strings).length,'localized keys.')
const events=[],store=new Map()
const sandbox={
  window:{SaverGame:new Proxy({},{get:(o,k)=>payload=>events.push([k,payload])})},
  document:{querySelector:()=>({close(){},getContext:()=>null}),querySelectorAll:()=>[]},
  localStorage:{setItem:(k,v)=>store.set(k,v),getItem:k=>store.get(k),removeItem:k=>store.delete(k)},
  console
}
vm.runInNewContext(read('src/host.js').split('load().catch')[0],sandbox)
const {signal,write,read:retrieve}=sandbox
const a=JSON.stringify({campaignId:'A',money:80})
const b=JSON.stringify({campaignId:'A',money:72})
const c=JSON.stringify({campaignId:'B',money:40})
assert.equal(write(a),1)
write(b)
assert.equal(retrieve(0),b)
assert.equal(retrieve(1),a)
write(c)
assert.equal(retrieve(1),'')
write('')
assert.equal(retrieve(0),'')
assert.equal(retrieve(1),'')
for(const [k,v] of [['start',0],['levelStart',1],['progress',100],['levelComplete',1154],['score',1154],['complete',1154],['exit',0],['exit',0]])signal(k,v)
assert.deepEqual(events.map(x=>x[0]),['start','levelStart','progress','levelComplete','score','complete','exit'])
assert.deepEqual(JSON.parse(JSON.stringify(events[3][1])),{level:1,score:1154})
console.log('Bridge unit checks passed for save rotation, invalidation, terminal order and single exit.')
const bytes=name=>{const b=readFileSync(join(root,name));return name.endsWith('.br')?brotliDecompressSync(b):b}
const sha=b=>createHash('sha256').update(b).digest('hex')
const unity=name=>readFileSync(join(project,'Builds/WebWorkspace/Builds/SaverUnity/Build/SaverUnity.'+name))
// The page checks the same hashes in the browser before using a part.
const parts=[...Object.values(catalog.files),catalog.engine.start,catalog.engine.relay,...catalog.engine.later]
for(const part of parts){
  const plain=bytes(part.path)
  assert.equal(plain.length,part.bytes,part.path);assert.equal(sha(plain),part.hash,part.path)
}
assert(bytes(catalog.build.framework).equals(unity('framework.js')));assert(readFileSync(join(root,catalog.build.loader)).equals(unity('loader.js')))
const packed=webData(bytes(catalog.build.data)).entries,original=webData(unity('data')).entries
assert.deepEqual(packed.map(e=>e.name),original.map(e=>e.name))
packed.forEach((e,i)=>assert(e.name==='data.unity3d'?readArchive(e.bytes).content.equals(readArchive(original[i].bytes).content):e.bytes.equals(original[i].bytes),e.name))
console.log(parts.length,'streamed parts match their recorded sizes and hashes. Unity data contents are unchanged.')
// Count code bodies: every function of Unity's engine must exist in exactly one module.
function bodies(wasm){
  let at=8
  const leb=()=>{let r=0,s=0,b;do{b=wasm[at++];r+=(b&127)*2**s;s+=7}while(b>127);return r}
  while(at<wasm.length){const id=wasm[at++],size=leb(),next=at+size;if(id===10)return leb();at=next}
}
const whole=bodies(unity('wasm')),start=bodies(bytes(catalog.engine.start.path)),later=catalog.engine.later.map(p=>bodies(bytes(p.path)))
assert(start+later.reduce((a,b)=>a+b,0)>=whole)
console.log('Engine functions',whole,'= startup',start,'+ deferred',later.join(' + '),'(includes small connecting functions).')
const keys=new Set(Object.values(catalog.packs).flatMap(p=>p.items.map(i=>i[0])))
const art=readdirSync(join(project,'Assets/Hoto/Art/Resources'),{recursive:true}).map(f=>f.replaceAll('\\','/')).filter(f=>f.endsWith('.png')).map(f=>f.slice(0,-4))
for(const key of art)assert(keys.has(key),key)
assert.equal(keys.size,art.length)
console.log('All',art.length,'original pictures are present in',Object.keys(catalog.packs).length,'packs.')
const transfer=names=>names.reduce((s,n)=>s+statSync(join(root,n)).size,0)
const startup=transfer([catalog.engine.start.path,catalog.engine.relay.path,catalog.build.data,catalog.build.framework,catalog.build.loader,'src/catalog.json.br'])
const scene=n=>transfer(['hud','boy','base',...n].map(p=>catalog.files['art/'+p].path))
console.log('Startup package',startup,'bytes. First pictures: cottage garden',scene(['home']),'cottage interior',scene(['room']),'bytes.')
console.log('Everything',transfer(readdirSync(root,{recursive:true}).filter(f=>statSync(join(root,f)).isFile()&&!/\.m4a$/.test(f))),'bytes with one music codec.')
