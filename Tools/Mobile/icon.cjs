// Draws the app icon from the game's own journal art. node icon.cjs (needs Chrome and playwright)
const {chromium}=require('playwright'),fs=require('node:fs'),path=require('node:path')
const root=path.resolve(__dirname,'../..'),art=fs.readFileSync(root+'/Assets/Hoto/Art/Resources/Coastal/title_diary.png').toString('base64')
;(async()=>{
  const browser=await chromium.launch({channel:'chrome'}),page=await browser.newPage()
  const made=await page.evaluate(async art=>{
    const image=new Image();image.src='data:image/png;base64,'+art;await image.decode()
    const draw=work=>{const c=document.createElement('canvas');c.width=c.height=432;const g=c.getContext('2d');g.imageSmoothingEnabled=false;work(g);return c.toDataURL().split(',')[1]}
    // Android crops the background to a shape and keeps the middle two thirds always visible.
    const cloth=g=>g.drawImage(image,210,60,108,108,0,0,432,432)
    const clover=g=>g.drawImage(image,202,292,36,38,90,83,252,266)
    return {'icon-background':draw(cloth),'icon-foreground':draw(clover),'icon-legacy':draw(g=>{cloth(g);clover(g)})}
  },art)
  for(const [name,data] of Object.entries(made))fs.writeFileSync(path.join(__dirname,name+'.png'),Buffer.from(data,'base64'))
  await browser.close()
})()
