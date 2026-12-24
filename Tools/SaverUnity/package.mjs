import {readFileSync,writeFileSync,existsSync,mkdirSync,cpSync,readdirSync,rmSync,statSync} from 'node:fs'
import {fileURLToPath} from 'node:url'
import {join,resolve,basename} from 'node:path'
import {brotliCompress,constants} from 'node:zlib'
import {promisify} from 'node:util'
import {spawnSync} from 'node:child_process'
import {createHash} from 'node:crypto'
import {buildArt,journalArt} from './art.mjs'
import {packData} from './data.mjs'
import {instrument,divide,counts} from './engine-split.mjs'
const project=fileURLToPath(new URL('../../',import.meta.url))
process.chdir(project)
const work=join(project,'Builds/WebWorkspace'),input=join(work,'Builds/SaverUnity/Build')
// --counting <folder> writes the counting site for a recording on a phone.
const countingSite=process.argv[2]==='--counting'&&resolve(process.argv[3])
const sdk=!countingSite&&process.argv[2]&&resolve(process.argv[2])
const target=join(project,'Deliverables/SaverUnity',sdk?'HostReview':'Preview')
const read=p=>readFileSync(p,'utf8').replace(/^\uFEFF/,'')
const hash=data=>createHash('sha256').update(data).digest('hex')
const compress=promisify(brotliCompress)
// A 16 MiB history window gives longer matches across IL2CPP functions. Results are cached
// by content because quality 11 is slow. verify.mjs decodes every file again.
const store=join(project,'Builds/WebCompressed')
mkdirSync(store,{recursive:true})
async function brotli(data,quality=11){
  const name=join(store,hash(data).slice(0,32)+'-'+quality+'.br')
  if(!existsSync(name))writeFileSync(name,await compress(data,{params:{[constants.BROTLI_PARAM_QUALITY]:quality,[constants.BROTLI_PARAM_LGWIN]:24,[constants.BROTLI_PARAM_SIZE_HINT]:data.length}}))
  return readFileSync(name)
}
const unity=name=>readFileSync(join(input,'SaverUnity.'+name))
if(!read(join(work,'Verification/SaverUnity/build.txt')).startsWith('Succeeded'))throw Error('The last Unity export did not succeed.')
const evidence=join(project,'Verification/SaverUnity')
for(const name of ['build.txt','settings.txt','settings.json','core-results.txt'])cpSync(join(work,'Verification/SaverUnity',name),join(evidence,name))
const raw=join(input,'SaverUnity.wasm'),folder=join(project,'Builds/WebEngine',hash(readFileSync(raw)).slice(0,16))
mkdirSync(folder,{recursive:true})
const art=await buildArt()

// Writes a complete site. The profiling pass uses the same site with a counting engine.
async function assemble(out,engine,quality){
rmSync(out,{recursive:true,force:true})
const write=(name,value)=>writeFileSync(join(out,name),JSON.stringify(value,null,2)+'\n')
for(const folder of ['assets/art','assets/parts','Build'])mkdirSync(join(out,folder),{recursive:true})
cpSync(join(project,'Tools/SaverUnity/site'),out,{recursive:true,filter:f=>!sdk||basename(f)!=='preview.js'})
await journalArt(join(out,'assets/journal'))
cpSync(join(work,'Builds/SaverUnity/StreamingAssets'),join(out,'StreamingAssets'),{recursive:true})
const files={},build={loader:'Build/SaverUnity.loader.js',framework:'Build/SaverUnity.framework.js.br',data:'Build/SaverUnity.data.br'}
writeFileSync(join(out,build.loader),unity('loader.js'))
const place=async(path,data)=>{writeFileSync(join(out,path),await brotli(data,quality));return {path,bytes:data.length,hash:hash(data)}}
const jobs=[place(build.framework,unity('framework.js')),place(build.data,packData(unity('data'))),
  ...['foley','ambience','fonts'].map(async name=>{
    const bundle=readFileSync(join(work,'Builds/HotoStream',name))
    if(bundle.subarray(0,7).toString()!=='UnityFS')throw Error('Invalid bundle '+name)
    files[name]=await place('assets/parts/'+name+'.br',bundle)
  })]
const modules={start:await place('Build/engine-start.wasm.br',readFileSync(engine.start)),later:[],table:engine.table}
if(engine.relay)modules.relay=await place('Build/engine-relay.bin.br',engine.relay)
modules.later=await Promise.all(engine.parts.map(async p=>({name:p.name,...await place('Build/engine-'+p.name+'.wasm.br',readFileSync(p.file))})))
await Promise.all(jobs)
for(const [name,bytes] of art.files){
  const path='assets/art/'+name+'.bin'
  writeFileSync(join(out,path),bytes)
  files['art/'+name]={path,bytes:bytes.length,hash:hash(bytes)}
}
const v=f=>f.path+'?v='+f.hash.slice(0,16)
const preload=(as,href,extra='')=>`<link rel="preload" as="${as}" href="${href}"${extra}>`
const page=join(out,'index.html')
writeFileSync(page,read(page).replace('<!--PRELOAD-->',[
  preload('fetch',v(modules.start),' crossorigin'),...(modules.relay?[preload('fetch',v(modules.relay),' crossorigin')]:[]),preload('fetch',build.data,' crossorigin'),
  preload('fetch','src/catalog.json.br',' crossorigin fetchpriority="high"'),preload('script',build.loader),preload('script',build.framework)].join('\n')))
if(sdk){
  if(basename(sdk)!=='saver-game.js'||existsSync(join(out,'src/preview.js')))throw Error('Verify starter kit and staging directory')
  const dest=join(out,'saver/saver-game.js')
  cpSync(sdk,dest)
  if(hash(readFileSync(sdk))!==hash(readFileSync(dest)))throw Error('SDK copy mismatch')
  const entry=join(out,'index.html')
  writeFileSync(entry,read(entry).replace('src/preview.js','saver/saver-game.js'))
}
const res=join(project,'Assets/Hoto/Resources')
for(const license of ['Manrope-OFL.txt','OFL.txt'])cpSync(join(res,license),join(out,'assets',license))
cpSync(join(project,'Assets/Plugins/iTween/LICENSE.md'),join(out,'assets/iTween-LICENSE.md'))
const tween=read(join(project,'Assets/Plugins/iTween/iTween.cs'))
writeFileSync(join(out,'assets/iTween-notices.txt'),tween.slice(0,tween.indexOf('#region Namespaces')).trim()+'\n')
cpSync(join(project,'Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt'),join(out,'assets/LiberationSans-OFL.txt'))
cpSync(join(project,'Tools/SaverUnity/web-fonts/manrope.woff2'),join(out,'assets/manrope.woff2'))
cpSync(join(project,'Tools/SaverUnity/music'),join(out,'assets/music'),{recursive:true})
const translations=join(res,'Languages')
const source={},english={},strings={}
for(const name of readdirSync(translations).filter(n=>n.endsWith('.txt')).sort()){
  for(const line of read(join(translations,name)).split(/\r?\n/)){
    if(!line.trim()||line.startsWith('//'))continue
    const row=line.split('|')
    if(row.length!==8)throw Error(name+' '+line)
    const key=name.slice(0,-4).toLowerCase()+'_'+hash(row[0]).slice(0,12)
    source[key]=row[0]
    let count=0
    english[key]=row[0].replace(/#/g,()=>'{'+count+++'}')
    strings[key]=row[1]||english[key]
  }
}
for(const line of read(join(project,'Tools/SaverUnity/labels.txt')).trim().split(/\r?\n/)){
  const [key,en,id]=line.split('|')
  english[key]=en
  strings[key]=id
}
const settings=JSON.parse(read(join(evidence,'settings.json')))
const rules={}
for(const [key,value] of Object.entries(settings)){
  const floating=/Minutes|Minute$|PerHour|PerSecond|Speed|Range|Seconds|Energy|Hours|Restore|maxStat|Time|Clock|Hunger|Effort|Recovery/.test(key)
  let minimum=floating?0.001:1,maximum=100000
  if(/^starting/.test(key)||key==='morningMinute')minimum=0
  if(key==='morningMinute')maximum=1439
  if(/InterestPercent|Rate$|Late$|Loss$/.test(key))maximum=100
  if(key==='loanLimit')maximum=999
  if(key.startsWith('toolUpgrade'))minimum=2
  rules[key]={type:floating?'number':'integer',minimum,maximum,default:value}
}
const player={language:'en',country:'ID',currency:'IDR',age:null,ageBracket:{id:3,lowerLimit:15,upperLimit:null},genderCode:'O'}
const fields=obj=>Object.fromEntries(Object.entries(obj).map(([k,v])=>[k,{type:v===null?['integer','null']:Number.isInteger(v)?'integer':typeof v,default:v}]))
const object=(properties,defaults)=>({type:'object',properties,required:Object.keys(properties),default:defaults})
const p=fields(player)
p.language.enum=['id','en']
p.ageBracket={...object(fields(player.ageBracket),player.ageBracket),type:['object','null']}
const schema={$schema:'https://json-schema.org/draft/2020-12/schema',type:'object',required:['player','settings','strings'],properties:{
  player:{...object(p,player),required:['language']},settings:object(rules,settings),strings:object(fields(english),english)
}}
write('config.schema.json',schema)
write('asset-config.json',{player,settings,strings:english})
const catalog={company:'Hoto Student Project',product:'HOTO Home for Tomorrow',version:'1.0.0',build,engine:modules,files,packs:art.index,rules,source,english,indonesian:strings}
writeFileSync(join(out,'src/catalog.json.br'),await brotli(Buffer.from(JSON.stringify(catalog)),quality))
write('manifest.json',{id:'hoto-home-for-tomorrow',version:'1.0.0',entry:'index.html',engine:'Unity WebGL',orientation:'portrait',languages:['en','id'],defaultLanguage:'en',fallbackLanguage:'en',config:'asset-config.json',schema:'config.schema.json',topics:['budgeting','savings','banking'],ageMin:15,status:sdk?'pending-host-review':'local-preview'})
return {settings:Object.keys(settings).length,phrases:Object.keys(source).length}
}

if(countingSite){
  const counting=join(folder,'counting.wasm')
  if(!existsSync(counting))instrument(raw,counting)
  await assemble(countingSite,{start:counting,parts:[],table:''},1)
  console.log('Counting site for',basename(folder))
  process.exit(0)
}
// Changing the recorded session also renews the split.
const session=hash(readFileSync(join(project,'Tools/SaverUnity/profile.cjs'))).slice(0,8)
const profile=['start','play'].map(n=>join(folder,session+'-'+n+'.prof'))
if(!profile.every(existsSync)){
  if(sdk)throw Error('Package the local preview first.')
  const counting=join(folder,'counting.wasm'),site=join(folder,'site')
  instrument(raw,counting)
  await assemble(site,{start:counting,parts:[],table:''},1)
  const result=spawnSync(process.execPath,['profile.cjs',site,...profile],{cwd:join(project,'Tools/SaverUnity'),stdio:'inherit'})
  if(result.status)throw Error('The engine profiling session failed.')
  rmSync(site,{recursive:true,force:true});rmSync(counting)
}
const [start,play]=profile.map(counts)
// Wider play needs very few functions that arriving does not, so both start together.
// Phones reach other graphics and input code, so a recording made on one is added.
const phones=readdirSync(folder).filter(n=>n.startsWith('phone')&&n.endsWith('.prof')).map(n=>counts(join(folder,n)))
if(!phones.length)console.warn('No phone recording for this engine. Run phone-test.cjs --record with a phone connected, then package again.')
const first=start.flatMap((n,i)=>n||play[i]||phones.some(p=>p[i])?[i]:[])
console.log('Functions only phones used:',first.filter(i=>!start[i]&&!play[i]).length)
const engine=divide(raw,first,start.length,folder)
console.log('Engine functions:',start.length,'total,',first.length,'in the startup module,',start.length-first.length,'deferred.')
const info=await assemble(target,engine,11)
console.log('Unity build packaged.',target,info.settings,'settings,',info.phrases,'Unity phrases.')
