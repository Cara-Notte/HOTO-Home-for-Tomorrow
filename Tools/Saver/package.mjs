import {readFileSync,writeFileSync,mkdirSync,cpSync,existsSync} from 'node:fs'
import {fileURLToPath} from 'node:url'
import {join,resolve} from 'node:path'
import {createHash} from 'node:crypto'
const root=fileURLToPath(new URL('../../',import.meta.url)), web=join(root,'SaverWeb')
const read=name=>readFileSync(join(web,name),'utf8')
const embed=(name,type)=>'data:'+type+';base64,'+readFileSync(join(web,'assets',name)).toString('base64')
const dist=join(root,'Deliverables/SaverPreview')
mkdirSync(dist,{recursive:true})
// Single-file demo keeps config, art, audio and both languages available without HTTP.
const payload=Object.fromEntries(['asset-config.json','src/en.json','assets/rects.json'].map(f=>[f,JSON.parse(read(f))]))
const css=read('src/style.css').replace('../assets/manrope.woff2',embed('manrope.woff2','font/woff2'))
const code=['src/preview.js','src/scene.mjs','src/game.mjs','src/main.mjs'].map(read).join('\n')
  .replace(/^import .*$/gm,'').replace(/^export /gm,'')
  .replace("const res=await fetch(url)","const res=await localFile(url)")
  .replaceAll("await fetch('./","await localFile('")
  .replace('assets/coast.webp',embed('coast.webp','image/webp'))
  .replace('assets/diary.ogg',embed('diary.ogg','audio/ogg'))
const offline=read('index.html').replace(/  <link rel="stylesheet".*\n.*\n.*\n/,()=>'<style>'+css+'</style>\n')
  .replace('</body>',()=>'<script>\nconst resources='+JSON.stringify(payload).replaceAll('<','\\u003c')+
  ';\nconst localFile=async url=>({ok:true,json:async()=>resources[url]});\n'+code+'\n</script></body>')
if(offline.includes('src="src/')||offline.includes('await fetch(')) throw Error('Unbundled script')
writeFileSync(join(dist,'HOTO-Play.html'),offline)
cpSync(join(web,'assets/Manrope-OFL.txt'),join(dist,'Manrope-OFL.txt'))
// Explicit SDK staging path only. No publishing and no fabricated replacement SDK.
if(process.argv[2]){
  const sdk=resolve(process.argv[2])
  if(!existsSync(sdk)||!sdk.endsWith('saver-game.js'))throw Error('Supply the original saver-game.js')
  const staging=join(root,'Builds/SaverHostReview')
  mkdirSync(staging,{recursive:true})
  for(const name of ['assets','src','asset-config.json','config.schema.json']){
    cpSync(join(web,name),join(staging,name),{recursive:true,filter:src=>!src.endsWith('preview.js')})
  }
  const manifest=JSON.parse(read('manifest.json'))
  manifest.status='pending-host-review'
  writeFileSync(join(staging,'manifest.json'),JSON.stringify(manifest,null,2))
  writeFileSync(join(staging,'index.html'),read('index.html').replace('src/preview.js','saver/saver-game.js'))
  const dest=join(staging,'saver/saver-game.js')
  cpSync(sdk,dest)
  const hash=file=>createHash('sha256').update(readFileSync(file)).digest('hex')
  if(hash(sdk)!==hash(dest)||existsSync(join(staging,'src/preview.js')))throw Error('Check staging contents')
  console.log('SDK SHA256',hash(dest))
}
