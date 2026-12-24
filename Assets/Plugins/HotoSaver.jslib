mergeInto(LibraryManager.library, {
  $hotoString: function (value) {
    var size = lengthBytesUTF8(value) + 1;
    var result = _malloc(size);
    stringToUTF8(value, result, size);
    return result;
  },
  HotoReady__deps: ['$hotoString'],
  HotoReady: function () { return hotoString(JSON.stringify(window.HotoHost.config)); },
  HotoSignal: function (key, value) { window.HotoHost.signal(UTF8ToString(key), value); },
  HotoPartSize: function (part) { return window.HotoHost.partSize(UTF8ToString(part)); },
  HotoPartNeeded: function (part) { window.HotoHost.needPart(UTF8ToString(part)); },
  HotoPartCopy: function (part, dest) { HEAPU8.set(window.HotoHost.takePart(UTF8ToString(part)), dest); },
  HotoTexture__deps: ['$GL'],
  HotoTexture: function (key, width, height, mips) {
    var id = GL.getNewId(GL.textures);
    var texture = window.HotoHost.texture(GLctx, UTF8ToString(key), width, height, mips);
    texture.name = id;
    GL.textures[id] = texture;
    return id;
  },
  HotoNextArt__deps: ['$hotoString'],
  HotoNextArt: function () { return hotoString(window.HotoHost.nextArt()); },
  HotoSceneReady: function (location, left, right, flags) { return window.HotoHost.sceneReady(UTF8ToString(location), left, right, flags); },
  HotoArtReady: function (key) { return window.HotoHost.artReady(UTF8ToString(key)); },
  HotoJournalInUse: function () { return window.HotoHost.journalInUse(); },
  HotoStage: function (stage) { window.HotoHost.stage(UTF8ToString(stage)); },
  HotoMusic: function (track, volume, playing) { window.HotoHost.music(track, volume, playing); },
  HotoLanguageChanged: function (ptr) { window.HotoHost.language(UTF8ToString(ptr)); },
  HotoReducedMotion: function () { return window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0; },
  HotoWrite: function (ptr) { return window.HotoHost.write(UTF8ToString(ptr)); },
  HotoRead__deps: ['$hotoString'],
  HotoRead: function (index) { return hotoString(window.HotoHost.read(index)); },
  HotoNumber__deps: ['$hotoString'],
  HotoNumber: function (ptr) { return hotoString(window.HotoHost.number(UTF8ToString(ptr))); }
});
