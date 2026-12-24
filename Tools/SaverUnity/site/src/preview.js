// Only present in local showcases. The host bundle loads saver/saver-game.js instead.
if (!window.SaverGame) {
  const events=[]
  window.HotoPreview={events}
  window.SaverGame={
    async ready() {
      events.push({method:'ready'})
      const config=await (await fetch('asset-config.json')).json()
      const lang=new URLSearchParams(location.search).get('lang')
      if((lang==='id'||lang==='en') && lang!==config.player.language){
        config.player.language=lang
        config.strings=(await (await fetch('src/catalog.json.br')).json())[lang==='id'?'indonesian':'english']
      }
      return config
    }
  }
  for(const method of ['start','levelStart','progress','levelComplete','score','complete','exit']){
    window.SaverGame[method]=payload=>events.push({method,payload})
  }
}
