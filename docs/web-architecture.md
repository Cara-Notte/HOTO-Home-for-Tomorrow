# How the web build starts

This is the original Unity game, with the same scene, scripts and campaign as the Windows version. The change is in what the browser downloads first.

## Before and after

| | Previous build | This build |
| --- | --- | --- |
| Engine code before play | all of it, 5.49 MB | functions a session actually runs, about 1.8 MB |
| Unity data | 3.20 MB | about 0.9 MB |
| Scenery and sounds before play | whole village bundle, 8.32 MB | pictures for the current place, about 0.4 to 0.9 MB |
| Everything else | nothing left | arrives during play |

## 1. A two-stage engine

Unity compiles the game and engine to one WebAssembly file of about 43,000 functions. In recorded sessions covering every area, shops, banking, sleep, the tutorial, all difficulties and both endings, about 12,000 of them run.

`engine-split.mjs` divides the file with Binaryen's `wasm-split`, which ships with Unity's Web support. The startup module holds the functions those sessions used. Sixteen small deferred modules hold the rest and load in the background. No function is removed, and `verify.mjs` counts them.

If the game calls a function that has not arrived, a small relay function loads its module on the spot and repeats the call. That module is at most about 0.18 MB, and two such stops on a Galaxy A15 at 10 Mbps took 0.26 and 0.27 s. With three large modules, measured stops were 1.4 to 1.9 s. `profile.cjs` records the sessions automatically for each new engine build, so the split always matches the code. Phones use some functions that PCs do not. `phone-test.cjs --record` adds a recording from a connected Android phone. Repeat it after every Unity rebuild. Without it, a phone may stop briefly during startup for each part it needs. `package.mjs` warns when it is missing.

## 2. Pictures by place

The 296 original pictures are grouped in `art-zones.json` by where they appear. The page reads the save, works out what the first screen shows, and requests only those groups. Nearby areas follow in order of distance.

Unity creates every texture at its real size immediately, and the browser fills in the pixels. The world, collisions, sorting and animations are built once, exactly as before. The ground and horizon are delivered in strips of the same texture.

Pictures are stored as lossless WebP. `art.mjs` decodes each one and compares every visible pixel with the version used in the previous web build. The ten full-page story and ending illustrations keep their previous JPEG files.

If the player reaches a place whose pictures are still downloading, game time stops and the loading layer appears until they arrive. Waits under 0.3 s pass without it. During play the page keeps fetching the nearest missing scenery around the player, so a pause should only happen on connections slower than about 10 Mbps.

## 3. Sounds and extra fonts after control

Action sounds load first and alone. Nearby scenery follows, then weather and animals, then music for other areas. In a cold start at 10 Mbps, action sounds arrived 0.8 s after the first playable frame, and weather and animal sounds 5.8 s after it. Until then those sounds are silent. In the previous build every sound was ready when play began, but play began after 15.58 s.

English and Indonesian text is in the startup data. The other six languages arrive together with the font they need, and the language list becomes available at that moment. Opening Settings early brings them forward. Indonesian loads the font before the world, because signs use it.

## 4. No 3D systems

HOTO is a 2D game, but a standard Unity project also brings a 3D renderer and a 3D physics engine. `workspace.ps1` leaves both out of the web export. The Windows game keeps its original setup.

- **Renderer:** the web player uses Unity's built-in renderer instead of the Universal Render Pipeline. The two weather light shaders have versions in `web-shaders` with the same light calculation and without URP's include files. The village is drawn at full canvas resolution. The previous build drew it at 80% and enlarged it, so edges are now slightly sharper.
- **3D physics:** the GameObject SDK is set to None, as Unity's manual describes. HOTO moves and collides with 2D physics, which is unchanged. If 3D colliders or rigidbodies are ever added to the game, remove that step from `workspace.ps1`.

`parity.cjs` compares 22 scenes from both builds, including rain, wind and night.

## 5. Less waiting inside startup

- The graphics context is created while the engine downloads. Unity then receives the same one.
- Texture uploads no longer read graphics state back, which had blocked for up to 0.5 s.
- The engine and data get the whole connection first. Pictures download while Unity initializes.
- Unity does not draw its menu while the web journal covers it.
- If the player is still turning journal pages, Unity's long setup steps wait for a pause between taps, for at most 1.5 s in total. A tap then waits for one step at most, not for all of them.
- Guides, shop and bank dialogs, difficulty and character pages, endings and the developer panel are built when first opened. Windows builds them at startup, as before.
- The interface tones are synthesized just after the first playable frames, and the diary's page sounds when first heard.
- The page turns on the graphics extensions Unity asks for while the engine downloads.
- The Unity logo, an unused sample font, test code, unused packages, terrain shaders and built-in deferred shaders are left out of the web player.

## 6. Failure handling

Every streamed part is checked against its size and SHA-256 hash, cached, and downloaded again if damaged or interrupted. Before play, repeated failures show the retry button. If an essential engine part stays unreachable for 12 seconds, the page offers to reload, and the campaign resumes from its last save.

## Isolated export

`Build.ps1` copies the project to `Builds/WebWorkspace` and exports there. The export swaps fonts, moves assets and trims packages only in that copy. The Windows project is read and never modified, so an interrupted export needs no repair.

| File in `Tools/SaverUnity` | Purpose |
| --- | --- |
| `workspace.ps1`, `web-shaders` | Mirrors the project, selects packages and leaves out the 3D systems |
| `art.mjs`, `art-zones.json` | Lossless pictures and their places |
| `data.mjs` | Repacks Unity data so Brotli compresses it better |
| `engine-split.mjs`, `profile.cjs` | Recorded session and engine split |
| `package.mjs`, `verify.mjs` | Assembles and checks the preview |
| `measure.cjs` | Cold-start acceptance test |
| `regression.cjs`, `parity.cjs` | Gameplay, network and visual checks |
| `record.cjs` | Portrait showcase recording |
| `site/src/stream.js`, `site/src/engine.js` | Streaming and engine loading in the browser |
| `windows-check.ps1` | Builds the Windows game from the same source, in the copy |
| `report.mjs` | Writes the performance and regression reports from the recorded results |

`native-load.cjs` and `revisit.cjs` measured the previous build. `measure.cjs` replaces them.

## Hosting

Files ending in `.br` need `Content-Encoding: br`. Serve `.wasm.br` as `application/wasm`. The host should also compress HTML, CSS, JavaScript and JSON, as `serve.cjs` does. Without that, startup needs about 60 KB more. The deck asks for Unity's `Build` folder exactly as exported. This build changes the files inside it, so confirm with Saver that this is acceptable.
