'use strict'
// Progressive input for the existing campaign. No wallet, simulation, or
// save writer lives here. BrowserJournal hands the choices to GameController.
window.openHotoJournal=async function({labels,lang,read,ready,send,play,waiting,focus,chosen}){
  const root=document.querySelector('#journal'), loading=document.querySelector('#loading')
  const directory='assets/journal/', preview=window.HotoPreview
  const tr=s=>labels[s]||s
  const assets=new Map()
  function preload(file){
    if(!assets.has(file)){
      const img=new Image()
      img.src=directory+file
      assets.set(file,img)
    }
    return assets.get(file)
  }
  const sheet=preload('title_diary.webp'), paper=preload('diary_page.webp')
  await Promise.race([Promise.all([sheet.decode(),paper.decode()]),new Promise((_,reject)=>setTimeout(()=>reject(Error('atlas')),3100))])

  const node=(name,cls='',line='')=>{
    const item=document.createElement(name)
    item.className=cls
    if(line)item.textContent=tr(line)
    return item
  }
  const pic=(file,cls)=>{
    const img=preload(file).cloneNode()
    img.alt=''
    img.className=cls
    return img
  }
  function fragment(x,y,w,h,cls){
    const piece=node('canvas',cls)
    piece.width=w;piece.height=h
    piece.getContext('2d').drawImage(sheet,x,y,w,h,0,0,w,h)
    return piece
  }
  const cloth=fragment(328,270,128,192,'cloth')
  let pending='',level,character,pages,index=0,touched=false,handed=false,sent=false,locked=false,tapped=0
  function swap(page,content){
    root.dataset.page=page
    root.replaceChildren(cloth,content)
    root.scrollTop=0
    if(preview)preview.journalPage=page
    root.querySelector('.primary')?.focus({preventScroll:true,focusVisible:false})
  }
  function button(label,run,cls=''){
    const b=node('button',cls,label)
    b.type='button'
    b.onclick=()=>{
      if(locked||handed||pending)return
      touched=true
      tapped=performance.now()
      play()
      run()
    }
    return b
  }
  function savedRun(){
    for(let i=0;i<2;i++){
      try{
        const s=JSON.parse(read(i))
        if(s?.campaignId&&!s.terminal&&Number.isFinite(s.money))return s
      }catch{}
    }
  }
  function title(){
    const book=button('',menu,'closed primary')
    book.setAttribute('aria-label',lang==='id'?'Buka jurnal':'Open Journal')
    book.append(fragment(356,0,192,266,'stack'),fragment(0,0,176,251,'front'),
      fragment(202,270,72,20,'strap'),fragment(202,292,36,38,'clover'),
      fragment(242,294,84,14,'invitation'))
    swap('cover',book)
  }
  function menu(){
    const book=node('div','paper menu')
    const h=node('div','bookTitle')
    const settings=button('',()=>commit('settings'),'gear')
    settings.setAttribute('aria-label',tr('Settings'))
    settings.textContent='⚙'
    h.append(node('strong','','HOTO'),settings)
    book.append(h,node('div','subtitle','Home for Tomorrow'))
    const s=savedRun()
    if(s){
      book.append(button('Continue',()=>commit('continue'),'primary green'))
      const day=Math.floor(s.totalMinutes/1440)+1
      book.append(node('div','detail',(lang==='id'?'Hari ':'Day ')+day+' · '+s.money+(lang==='id'?' koin':' coins')))
    }
    book.append(button('New Game',difficulty,s?'':'primary green'),
      button('How to Play',()=>commit('help'),'quiet'),
      button('Quit Game',()=>commit('quit'),'quiet'),button('Back',title,'return'))
    swap('menu',book)
  }
  function difficulty(){
    for(const name of ['event_sleepless_night.webp','menu_choice_boy.webp','menu_choice_girl.webp'])preload(name)
    const page=node('div','paper decisions')
    page.append(node('div','chapter','Chapter I'),node('h2','','A new beginning'),
      pic('event_sleepless_night.webp','room'),node('div','goal','Help Mom recover and save your home.'),
      node('h2','','Choose difficulty'))
    for(const [i,choice] of ['Easy','Medium','Hard'].entries()){
      page.append(button(choice,()=>{level=choice;choose()},['primary green','ochre','red'][i]))
    }
    page.append(button('Compare difficulties',()=>commit('compare'),'quiet'),button('Back',menu,'return'))
    swap('difficulty',page)
    preload('forest.webp')
  }
  function choose(){
    const page=node('div','paper choose')
    page.append(node('div','chapter',tr('Chapter II')+' · '+tr(level)),node('h2','','Who will you be?'))
    for(const who of ['Boy','Girl']){
      const b=button('',()=>opening(who),who==='Boy'?'portrait primary':'portrait')
      b.append(pic('menu_choice_'+who.toLowerCase()+'.webp','scene'),node('span','','Play as '+who))
      page.append(b)
    }
    page.append(node('div','detail','Both children start with the same supplies and abilities.'),button('Back',difficulty,'return'))
    swap('character',page)
    preload('mom.webp')
  }
  function opening(who){
    character=who
    chosen?.(who)
    pages=[
      ['forest',"Dad went into the woods one evening. He still hasn't come home."],
      ['mom','Now Mom is too sick to get out of bed.'],
      ['house','Every time it rains, I have to move her bed away from the leaks.']
    ]
    if(level==='Hard')pages.push(['debt',"We owe the loan shark a fortune. He's come to collect."])
    pages.push([who.toLowerCase(),'I can fix this, Mom. One nail at a time.'])
    index=0
    for(const [file] of pages)preload(file+'.webp')
    showPage()
  }
  function showPage(){
    const [art,line]=pages[index]
    const b=button('',()=>{
      if(index+1===pages.length)commit(level+'|'+character)
      else{index++;showPage()}
    },'illustration primary')
    const img=pic(art+'.webp','storyArt')
    const note=node('span','caption'),hint=node('span','hint')
    hint.append(pic('story_pointer.png','pointer'),node('span','',tr('Tap / Click').split(' / ')[0]))
    note.append(node('span','',line),hint)
    b.append(img,note)
    locked=true
    img.decode().then(()=>{
      swap('story-'+art,b)
      locked=false
    }).catch(()=>{
      // Remain recoverable if the optional progressive art cannot load.
      if(!handed){locked=false;menu()}
    })
  }
  function dismiss(){
    handed=true
    document.removeEventListener('keydown',key,true)
    root.hidden=true
    root.replaceChildren()
    assets.clear()
    if(preview)preview.journalPage=null
    focus()
  }
  function flush(){
    if(handed||!pending||!ready())return
    // Never reenter WebAssembly from the village-ready notification. This callback runs before
    // Unity's next frame. A timer would not: busy frames can hold timers back for a second.
    requestAnimationFrame(()=>{
      if(handed||sent)return
      sent=true
      send(pending)
      if(preview)preview.handoff=performance.now()
      requestAnimationFrame(()=>{dismiss();loading.hidden=true})
    })
  }
  function commit(command){
    pending=command
    if(!ready())waiting()
    flush()
  }
  function key(e){
    if(handed||!loading.hidden)return
    if(!['Enter',' ','Escape','ArrowDown','ArrowUp'].includes(e.key))return
    e.stopImmediatePropagation()
    e.preventDefault()
    if(e.repeat||locked||pending)return
    const buttons=[...root.querySelectorAll('button')]
    const i=buttons.indexOf(document.activeElement)
    if(e.key==='Escape')root.querySelector('.return')?.click()
    else if(e.key.startsWith('Arrow'))buttons[(i+(e.key==='ArrowUp'?-1:1)+buttons.length)%buttons.length]?.focus()
    else (buttons[i]||root.querySelector('.primary'))?.click()
  }
  document.addEventListener('keydown',key,true)
  root.hidden=false
  loading.hidden=true
  title()
  requestAnimationFrame(()=>requestAnimationFrame(()=>{
    if(preview)preview.journalMs=performance.now()
  }))
  return {
    get visible(){return !handed},
    // A touched journal always ends by sending a choice to Unity.
    get inUse(){return !handed&&touched},
    // 0 untouched, 1 choice made, 2 reading, 3 a page was turned a moment ago. Unity's long
    // startup steps wait out a page turn, so a tap is never stuck behind all of them.
    get reader(){return handed||!touched?0:pending?1:performance.now()-tapped<250?3:2},
    nativeReady(){
      // If the player has not begun, Unity can take over the cover directly.
      if(!touched&&!root.matches(':active'))dismiss()
    },
    flush
  }
}

