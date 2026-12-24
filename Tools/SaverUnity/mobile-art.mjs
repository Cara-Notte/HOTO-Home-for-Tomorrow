// Build-only mobile copies. Original sprites, dimensions, pivots and alpha stay intact.
import fs from 'node:fs'
import z from 'node:zlib'
import path from 'node:path'
import {fileURLToPath} from 'node:url'
import {spawnSync} from 'node:child_process'
process.chdir(fileURLToPath(new URL('../../',import.meta.url)))
const root='Assets/Hoto/Art/Resources/',out='Builds/MobileImages/'
const ff=process.env.FFMPEG || (fs.existsSync('output/playwright/node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe')?'output/playwright/node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe':'ffmpeg')
function chunk(type,data){
  const b=Buffer.alloc(12+data.length)
  b.writeUInt32BE(data.length)
  b.write(type,4)
  data.copy(b,8)
  b.writeUInt32BE(z.crc32(b.subarray(4,-4)),b.length-4)
  return b
}
function paeth(a,b,c){
 const p=a+b-c,da=Math.abs(p-a),db=Math.abs(p-b),dc=Math.abs(p-c)
 return da<=db&&da<=dc?a:db<=dc?b:c
}
function pack(b){
 if(b[24]!==8||b[25]!==6||b[28]!==0)return b
 const w=b.readUInt32BE(16),h=b.readUInt32BE(20),stride=w*4+1,parts=[]
 for(let i=8;i<b.length;){
   const n=b.readUInt32BE(i)
   if(b.toString('ascii',i+4,i+8)==='IDAT')parts.push(b.subarray(i+8,i+8+n))
   i+=12+n
 }
 const raw=z.inflateSync(Buffer.concat(parts))
 if(raw.length!==h*stride)throw Error('dimensions')
 for(let y=0;y<raw.length;y+=stride){
   const f=raw[y]
   if(f>4)throw Error('filter')
   for(let j=y+1;j<y+stride;j++){
     const a=j-y>4?raw[j-4]:0,u=y?raw[j-stride]:0,c=y&&j-y>4?raw[j-stride-4]:0
     raw[j]+=f===4?paeth(a,u,c):f===3?(a+u)>>1:f===2?u:f===1?a:0
   }
   raw[y]=0
 }
 const colors=new Set()
 for(let y=0;y<raw.length;y+=stride)for(let j=y+1;j<y+stride;j+=4){
   if(!raw[j+3])raw.fill(0,j,j+3)
   if(colors.size<=256)colors.add(raw.readUInt32BE(j))
 }
 // Keep pixel art with small palettes exact. For detailed paintings and
 // sheets use 5 RGB bits per channel, with at most four levels of error.
 const lut=Array.from({length:256},(_,i)=>Math.round(Math.round(i*31/255)*255/31))
 if(colors.size>256)for(let y=0;y<raw.length;y+=stride)for(let j=y+1;j<y+stride;j+=4){
   for(let k=j;k<j+3;k++)raw[k]=lut[raw[k]]
 }
 const data=z.deflateSync(raw,{level:9})
 return Buffer.concat([b.subarray(0,33),chunk('IDAT',data),chunk('IEND',Buffer.alloc(0))])
}
let before=0,after=0
for(const dir of ['Coastal','Characters']){
 for(const file of fs.readdirSync(root+dir,{recursive:true}).filter(s=>s.endsWith('.png'))){
  const source=root+dir+'/'+file,dest=out+dir+'/'+file
  const b=fs.readFileSync(source)
  if(b.length<10000)continue
  fs.mkdirSync(path.dirname(dest),{recursive:true})
  if(/^(Opening|Ending)[\\/]/.test(file)){
   const proc=spawnSync(ff,['-loglevel','error','-y','-i',source,'-vf','scale=1080:-2:flags=lanczos','-q:v','7',dest+'.jpg'])
   if(proc.status!==0)throw Error(proc.error||proc.stderr.toString())
   continue
  }
  const compact=pack(b)
  const best=compact.length<b.length*.92?compact:b
  fs.writeFileSync(dest,best)
  before+=b.length;after+=best.length
 }
}
console.log('Mobile PNG totals',before,after)
