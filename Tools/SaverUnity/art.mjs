// Encodes the pictures of the web build without loss and groups them by place.
// Input pixels are the ones the previous build shipped: Builds/MobileImages where a mobile
// copy exists, otherwise the original PNG. Every encoded file is decoded and compared.
import fs from 'node:fs'
import path from 'node:path'
import {fileURLToPath} from 'node:url'
import {spawn} from 'node:child_process'
import {createHash} from 'node:crypto'
import {availableParallelism} from 'node:os'
process.chdir(fileURLToPath(new URL('../../',import.meta.url)))
const root='Assets/Hoto/Art/Resources/',mobile='Builds/MobileImages/',cache='Builds/WebArt/'
const local='output/playwright/node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe'
const ff=process.env.FFMPEG||(fs.existsSync(local)?local:'ffmpeg')
const hash=b=>createHash('sha256').update(b).digest('hex')
const run=args=>new Promise((resolve,reject)=>{
  const p=spawn(ff,['-loglevel','error','-y',...args]),out=[],err=[]
  p.stdout.on('data',d=>out.push(d));p.stderr.on('data',d=>err.push(d))
  p.on('error',reject)
  p.on('close',code=>code?reject(Error(args.join(' ')+'\n'+Buffer.concat(err))):resolve(Buffer.concat(out)))
})
const encoded=new Map()
let compared=0
function encode(file,crop){
  // Several poses are byte-for-byte copies of another file. Encode and store them once.
  const source=fs.readFileSync(file),part=crop?'crop='+crop.join(':'):'null'
  const alpha=[4,6].includes(source[25])||source.includes('tRNS')
  const name=cache+hash(Buffer.concat([source,Buffer.from('v1'+part)])).slice(0,24)+'.webp'
  if(!encoded.has(name))encoded.set(name,write(name,file,part,alpha))
  return encoded.get(name)
}
async function write(name,file,part,alpha){
  if(!fs.existsSync(name)){
    const temporary=name.replace('.webp','.tmp.webp')
    await run(['-i',file,'-vf',part,'-pix_fmt',alpha?'bgra':'bgr0','-c:v','libwebp','-lossless','1','-compression_level','6','-quality','90',temporary])
    const [a,b]=await Promise.all([run(['-i',file,'-vf',part,'-f','rawvideo','-pix_fmt','rgba','-']),run(['-i',temporary,'-f','rawvideo','-pix_fmt','rgba','-'])])
    if(a.length!==b.length)throw Error('size '+file)
    const left=new Uint32Array(a.buffer.slice(a.byteOffset,a.byteOffset+a.length)),right=new Uint32Array(b.buffer.slice(b.byteOffset,b.byteOffset+b.length))
    for(let i=0;i<a.length;i+=4){
      if(left[i/4]===right[i/4])continue
      if(a[i+3]!==b[i+3]||(a[i+3]&&(a[i]!==b[i]||a[i+1]!==b[i+1]||a[i+2]!==b[i+2])))throw Error('pixels '+file)
    }
    compared++
    fs.renameSync(temporary,name)
  }
  return fs.readFileSync(name)
}
async function each(list,work){
  let next=0
  await Promise.all(Array.from({length:Math.min(8,availableParallelism())},async()=>{while(next<list.length)await work(list[next++])}))
}
const png=b=>[b.readUInt32BE(16),b.readUInt32BE(20)]
export async function buildArt(){
  fs.mkdirSync(cache,{recursive:true})
  const {tiles,packs:zones}=JSON.parse(fs.readFileSync('Tools/SaverUnity/art-zones.json','utf8'))
  const packs=new Map(),jobs=[]
  const add=(pack,key,extra,job)=>{
    if(!packs.has(pack))packs.set(pack,{...extra,items:[]})
    const item={key,...job}
    packs.get(pack).items.push(item);jobs.push(item)
  }
  const keys=fs.readdirSync(root,{recursive:true}).map(f=>f.replaceAll('\\','/')).filter(f=>f.endsWith('.png')).map(f=>f.slice(0,-4)).sort()
  for(const key of keys){
    const original=fs.readFileSync(root+key+'.png'),[width,height]=png(original)
    const file=fs.existsSync(mobile+key+'.png')?mobile+key+'.png':root+key+'.png'
    const zone=zones.find(z=>new RegExp(z.match).test(key))
    const extra={x:zone.x&&[zone.x],onDemand:zone.onDemand}
    if(zone.onDemand){add(zone.name,key,extra,{jpeg:mobile+key+'.png.jpg',x:0,y:0});continue}
    if(tiles.keys.includes(key)){
      for(let i=0;i*tiles.width<width;i++){
        const a=tiles.origin+i*tiles.width/tiles.pixelsPerUnit,b=a+tiles.width/tiles.pixelsPerUnit
        const at={x:i*tiles.width,y:0,file,crop:[tiles.width,height,i*tiles.width,0]}
        // The two tiles in front of the cottage travel with it.
        if(i===5||i===6)add('home',key,{x:[zones.find(z=>z.name==='home').x]},at)
        else add('ground'+i,key,{x:[[a,b],[tiles.mirror-b,tiles.mirror-a]].filter(([l,r])=>r>-33&&l<41)},at)
      }
      continue
    }
    if(key==='Characters/characters-prepared'){
      // The two children occupy separate halves of the original sheet.
      add('boy',key,{},{file,crop:[width,height/2,0,0],x:0,y:height/2})
      add('girl',key,{},{file,crop:[width,height/2,0,height/2],x:0,y:0})
      continue
    }
    add(zone.name,key,extra,{file,x:0,y:0})
  }
  await each(jobs,async job=>{job.bytes=job.jpeg?fs.readFileSync(job.jpeg):await encode(job.file,job.crop)})
  const files=new Map(),index={}
  for(const [name,pack] of packs){
    let offset=0
    const seen=new Map(),parts=[]
    const items=pack.items.map(({key,bytes,x,y})=>{
      const id=hash(bytes)
      if(!seen.has(id)){seen.set(id,offset);parts.push(bytes);offset+=bytes.length}
      return [key,seen.get(id),bytes.length,x,y]
    })
    files.set(name,Buffer.concat(parts))
    index[name]={...(pack.x&&{x:pack.x}),...(pack.onDemand&&{onDemand:true}),items}
  }
  console.log('Pictures',keys.length,'in',packs.size,'packs,',[...files.values()].reduce((s,b)=>s+b.length,0),'bytes. Newly encoded and compared:',compared)
  return {files,index}
}
export async function journalArt(folder){
  // The web journal's PNG pages, also without loss.
  for(const name of ['title_diary','diary_page','event_sleepless_night','menu_choice_boy','menu_choice_girl'])
    fs.writeFileSync(path.join(folder,name+'.webp'),await encode(root+'Coastal/'+name+'.png'))
}
if(process.argv[1]===fileURLToPath(import.meta.url)){
  const {files}=await buildArt()
  for(const [name,b] of [...files].sort((a,b)=>b[1].length-a[1].length))console.log(name,b.length)
}
