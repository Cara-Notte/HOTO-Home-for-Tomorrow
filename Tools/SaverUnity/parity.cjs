// Compares two packaged builds from identical saves. node parity.cjs <old url> <new url>
const {chromium}=require('playwright'),fs=require('node:fs'),path=require('node:path')
const dir=path.join(__dirname,'../../Verification/SaverUnity/parity/'),slot='hoto.unity.campaign.v1'
const [,,before,after]=process.argv
fs.mkdirSync(dir,{recursive:true})
// Opens the web journal from inside the page the moment its cover appears. A busy computer
// could otherwise let Unity take over the untouched cover first, as it is designed to do.
const openCover=()=>{const timer=setInterval(()=>{if(window.HotoPreview?.journalPage==='cover'){clearInterval(timer);document.querySelector('#journal button').click()}},10)}
const base={...JSON.parse(fs.readFileSync(process.env.HOTO_SAVE,'utf8'))};const save=JSON.parse(base[0]||base['0']),day=save.totalMinutes-save.totalMinutes%1440
const at=c=>({...save,totalMinutes:day+660,location:'Exterior',playerY:-1.3,...c})
const scenes={cottage:at({}),cottage1:at({houseLevel:1}),cottage2:at({houseLevel:2}),market:at({playerX:12}),clinic:at({playerX:19}),workshop:at({playerX:26}),bank:at({playerX:33.5}),
  forest:at({playerX:-13}),beach:at({playerX:-26}),shark:at({playerX:-7.24,difficulty:2,sharkBalance:160,mortgageBalance:280}),girl:at({character:'Girl',playerX:5}),evening:at({totalMinutes:day+1110,playerX:12}),
  rain:at({weather:2,playerX:5}),rainnight:at({weather:2,totalMinutes:day+1320,playerX:5}),night:at({totalMinutes:day+1320}),wind:at({weather:1,playerX:-13}),rainhome:at({weather:2,location:'Interior',playerY:-1.7}),
  home0:at({location:'Interior',playerY:-1.7}),home1:at({location:'Interior',playerY:-1.7,houseLevel:1}),home2:at({location:'Interior',playerY:-1.7,houseLevel:2}),
  mom:at({location:'Interior',playerY:-1.7,houseLevel:1,cured:true}),lobby:at({location:'BankInterior',playerY:-1.7})}
async function shot(browser,url,state,file,panel){
  const context=await browser.newContext({viewport:{width:432,height:768},hasTouch:true,isMobile:true,deviceScaleFactor:1.25,reducedMotion:'reduce'}),p=await context.newPage()
  try{
    await p.addInitScript(openCover)
    await p.addInitScript(([k,v])=>localStorage.setItem(k,v),[slot,JSON.stringify([JSON.stringify(state)])])
    await p.goto(url);await p.waitForFunction(()=>window.HotoPreview?.journalPage==='menu',null,{timeout:40000,polling:50})
    await p.locator('#journal .green').tap()
    await p.waitForFunction(()=>HotoPreview.mode==='Playing'&&document.querySelector('#journal').hidden&&document.querySelector('#loading').hidden,null,{timeout:40000})
    await p.waitForTimeout(3200)
    return await p.screenshot({path:dir+file+'.png',scale:'css'})
  }finally{await context.close()}
}
;(async()=>{
  const browser=await chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader','--disable-renderer-backgrounding','--disable-backgrounding-occluded-windows']})
  const only=process.argv.slice(4),names=Object.keys(scenes).filter(n=>!only.length||only.includes(n)),file=dir+'parity.json'
  try{
    const report=only.length&&fs.existsSync(file)?JSON.parse(fs.readFileSync(file)):{}
    const judge=await browser.newPage()
    let next=0
    await Promise.all([0,1,2].map(async()=>{while(next<names.length){
      const n=names[next++]
      const [a,b]=await Promise.all([shot(browser,before,scenes[n],n+'-before'),shot(browser,after,scenes[n],n+'-after')])
      report[n]=await judge.evaluate(async images=>{
        const [a,b]=await Promise.all(images.map(async s=>{const i=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob()),c=new OffscreenCanvas(i.width,i.height),g=c.getContext('2d');g.drawImage(i,0,0);return g.getImageData(0,0,i.width,i.height)}))
        let changed=0,sum=0
        for(let i=0;i<a.data.length;i+=4){const d=Math.max(Math.abs(a.data[i]-b.data[i]),Math.abs(a.data[i+1]-b.data[i+1]),Math.abs(a.data[i+2]-b.data[i+2]));sum+=d;if(d>24)changed++}
        return {changedPercent:+(400*changed/a.data.length).toFixed(2),meanDifference:+(4*sum/a.data.length).toFixed(2)}
      },[a.toString('base64'),b.toString('base64')])
      console.log(n,JSON.stringify(report[n]));fs.writeFileSync(file,JSON.stringify(report,null,1))
    }}))
    fs.writeFileSync(file,JSON.stringify(report,null,1))
  }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
