// Writes the delivered reports from the recorded results, so figures cannot drift by hand.
import fs from 'node:fs'
import path from 'node:path'
import {fileURLToPath} from 'node:url'
process.chdir(fileURLToPath(new URL('../../',import.meta.url)))
const evidence='Verification/SaverUnity/',out='Deliverables/SaverUnity/'
const json=f=>JSON.parse(fs.readFileSync(evidence+f,'utf8')),s=ms=>(ms/1000).toFixed(2)+' s',mb=b=>(b/1e6).toFixed(2)+' MB'
const fast=json('performance-10mbps-performance.json'),little=json('performance-10mbps-efficiency.json'),slow=json('performance-10mbps-cpu4.json'),tests=json('regression/results.json'),parity=json('parity/parity.json')
if([fast,little,slow].some(m=>m.errors.length))throw Error('Measured runs reported errors')
const pick=(m,k,visit='cold')=>m.reports.filter(r=>r.kind===k&&r.visit===visit)
const range=(rows,key)=>{const v=rows.map(r=>r[key]),a=s(Math.min(...v)),b=s(Math.max(...v));return a===b?a:a.replace(' s','')+' to '+b}
const play='firstPlayableFrameMs',resumed=pick(fast,'resume'),fresh=pick(fast,'new game'),resumedLittle=pick(little,'resume'),freshLittle=pick(little,'new game')
for(const rows of [resumed,fresh,resumedLittle,freshLittle])if(rows.length<3)throw Error('Three cold runs of each kind are required')
const back=pick(fast,'resume','return')[0]
const size=f=>fs.statSync(out+'Preview/'+f).size
const engine=size('Build/engine-start.wasm.br'),data=size('Build/SaverUnity.data.br')
const later=fs.readdirSync(out+'Preview/Build').filter(n=>n.startsWith('engine-later')).reduce((n,f)=>n+size('Build/'+f),0)
const scene=['hud','boy','base','home'].reduce((n,f)=>n+size(`assets/art/${f}.bin`),0)
const row=cores=>r=>`| ${r.kind==='resume'?'Resumed save':'New game'} ${r.run} | ${cores} | ${s(r.engineReadyMs)} | ${s(r.environmentReadyMs)} | **${s(r[play])}** | ${r.movementResponseMs<0?'already walking':r.movementResponseMs+' ms'} | ${r.inventoryResponseMs} ms | ${mb(r.completedBytesBeforePlay)} |`
const slowResume=pick(slow,'resume')[0],slowNew=pick(slow,'new game')[0]
const every=[...resumed,...fresh,...resumedLittle,...freshLittle],passed=every.filter(r=>r[play]<5000).length
const sprint=[...resumed,...resumedLittle].flatMap(r=>r.pausesWhileRunning.map(p=>p[1]))
const first=resumed.find(r=>r.afterPlay),lag=k=>((first.afterPlay[k]-first[play])/1000).toFixed(1)
const phoneFile=evidence+'phone/phone.json',phone=fs.existsSync(phoneFile)?JSON.parse(fs.readFileSync(phoneFile,'utf8')):null
const phoneRows=k=>phone.reports.filter(r=>r.kind===k&&!r.failed)
// By hand, the finger decides when to start, so only the wait after the last touch is comparable.
const extra=JSON.parse(fs.readFileSync(evidence+'new-game-repeats.json','utf8')),median=l=>{const a=[...l].sort((x,y)=>x-y),m=a.length>>1;return a.length%2?a[m]:(a[m-1]+a[m])/2}
const handFile=evidence+'phone/phone-by-hand.json',hand=fs.existsSync(handFile)?JSON.parse(fs.readFileSync(handFile,'utf8')):null
const handPart=hand?`### Played by hand

A person did the tapping and the page only measured. Real touches matter, because Android can raise the processor speed for them. The last column is the time from the final tap to control. The start time includes however long the player waited or read, so it is not a loading time for a new game. A round where the player chose New Game on the saved-game page counts as a new game.

| Run | First playable frame | Wait after the last tap |
| --- | ---: | ---: |
${hand.reports.filter(r=>!r.failed).map(r=>`| ${r.kind==='resume'&&!r.offeredMs?'Resumed save':'New game, read at the player\'s own pace'} | **${s(r[play])}** | ${s(r.waitAfterLastTouchMs)} |`).join('\n')}

`:''
const phonePart=phone?`## On a real phone

${phone.name||'An Android phone'} over USB, with the PC limiting the game to 10 Mbps with 80 ms latency. Each run used a new address, so nothing was cached.${phone.note?' **'+phone.note+'**':''}

| Run | Last startup file | Engine and world built | First playable frame | Movement response | Frames per second while running |
| --- | ---: | ---: | ---: | ---: | ---: |
${phone.reports.filter(r=>!r.failed).map(r=>`| ${r.kind==='resume'?'Resumed save':'New game'} ${r.run} | ${s(r.lastStartupFileMs)} | ${s(r.engineReadyMs)} | **${s(r[play])}** | ${r.movementResponseMs===null?'not recorded':r.movementResponseMs+' ms'} | ${r.running?.framesPerSecond??'not recorded'} |`).join('\n')}

These runs tap through the journal by themselves and never touch the screen. The new game taps through the whole opening story instantly, which nobody reading it would do.

${handPart}`:''
fs.writeFileSync(out+'Performance-report.md',`# HOTO cold-start performance

At 10 Mbps, a resumed save became playable in ${range(resumed,play)} on this PC's performance cores and ${range(resumedLittle,play)} on its slower efficiency cores. A new game took ${range(fresh,play)} and ${range(freshLittle,play)}. ${passed} of ${every.length} cold runs were under five seconds. The previous build took 15.58 s to resume a save.

The result depends on the processor. Windows decides which kind of core the browser gets, so the same build can land in either range. An earlier version of this report listed only runs that had landed on the fast cores.

${phone?`On the real phone tested, a resumed save took ${range(phoneRows('resume'),play)} and a new game ${range(phoneRows('new game'),play)}. The PC runs below use Chrome with a simulated phone screen and connection.`:`These runs used Chrome on the development PC with a simulated phone screen and connection. They are not phone results. With the processor slowed four times, a resumed save took ${s(slowResume[play])} and a new game ${s(slowNew[play])}. **Expect a mid-range phone to miss five seconds** until it has been tested and tuned on the device.`}

${phonePart}## Before and after

| | Previous build | This build |
| --- | ---: | ---: |
| Cold start to playable, resumed save, performance cores | 15.58 s | ${range(resumed,play)} |
| Cached return visit | 1.42 s | ${s(back[play])} |
| Engine code needed to start | 5.49 MB | ${mb(engine)} |
| Unity data | 3.20 MB | ${mb(data)} |
| Pictures and sounds needed to start | 8.32 MB | ${mb(scene)} |
| Total received before play, resumed save | 17.9 MB | ${mb(Math.max(...resumed.map(r=>r.completedBytesBeforePlay)))} |

No gameplay, content or quality was removed to get here. Unity's 3D renderer and 3D physics engine, which HOTO does not use, are left out of the web build. Another ${mb(later)} of engine code, the remaining pictures, the sounds and the music arrive during play. The previous build was not measured separately on each kind of core.

## Cold runs on the PC

Each run used a new Chrome profile with no game files. Resumed runs started with only a real campaign save, made by playing through the cottage door.

| Run | Cores | Engine and world built | Environment ready | First playable frame | Movement response | Bag opens | Received before play |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
${[...[...resumed,...fresh].map(row('Performance')),...[...resumedLittle,...freshLittle].map(row('Efficiency'))].join('\n')}

- **Engine and world built:** Unity is running and the complete world and interface exist.
- **Environment ready:** every picture for the first location is on its texture.
- **First playable frame:** the game reports Playing, the journal and loading layer are gone, and two more frames have been drawn. Every time is counted from page navigation.
- **Movement response:** from pressing a direction key to Unity moving the player. "Already walking" means one of the test's quick taps on Skip had landed on the ground and moved the player before the key was pressed.
- **Received before play:** files that had finished downloading. A part still in progress is not counted.

A new game takes longer because the four story illustrations share the connection. The test taps through the story as fast as the pages allow, so someone who reads the story should wait less or not at all.

### An occasional delay on this PC

In about one new game in six, two graphics calls in Unity's first frame each blocked for almost exactly half a second. They normally take 30 ms together. It happened in ${extra.runsWithGraphicsDriverStall} of ${extra.newGamePlayableMs.length} extra runs of this build and in ${extra.earlierRunsWithGraphicsDriverStall} of ${extra.earlierVersionPlayableMs.length} runs of the version before the renderer change, so it is not new. Neither a browser that had been open for longer nor preparing the graphics programs early removed it. The phone traces did not show it. Its cause is not known.

Across those ${extra.newGamePlayableMs.length} runs on the performance cores, including the delayed ones, the middle result was ${s(median(extra.newGamePlayableMs))} and ${extra.newGamePlayableMs.filter(x=>x<5000).length} were under five seconds. The earlier version's middle result was ${s(median(extra.earlierVersionPlayableMs))}.

### What is still arriving when play begins

- Action sounds arrived ${lag('actionSoundsMs')} s after the first playable frame, and weather and animal sounds ${lag('weatherAndAnimalsMs')} s after it. Those sounds are silent until then.
- After the first frame, the resumed runs sprinted right for four seconds, the fastest way to outrun the scenery. ${sprint.length?`The game paused ${sprint.length} times in ${resumed.length+resumedLittle.length} runs, for ${Math.min(...sprint)} to ${Math.max(...sprint)} ms, while the next pictures arrived.`:`The game did not pause for scenery in any of the ${resumed.length+resumedLittle.length} runs.`} A pause shows the loading layer only after 300 ms.
- The rest of the engine, all pictures and the other languages were in place at ${s(first.afterPlay.everythingButMusicMs)}.

## Method

10 Mbps down, 2 Mbps up, 80 ms latency, 432 × 768 viewport at 2.5 pixel density, touch input, reduced motion, local server with Brotli. To repeat it, start the preview and run \`Tools/SaverUnity/measure.ps1\`. The raw timings, including every download, are in \`Verification/SaverUnity/performance-10mbps-*.json\`. \`phone-test.cjs\` runs the same journeys on an Android phone over USB.

## What still limits the start

1. **Processor time.** The last file a resumed save needs arrives at about ${s(Math.max(...resumed.flatMap(r=>r.received.filter(f=>f[2]<=r[play]).map(f=>f[2]))))}, and Unity does part of its setup meanwhile. On a slower processor that setup dominates. In a function-level profile, Unity's own start is now the largest part, followed by the interface and the world. An eight-core phone like the Galaxy A15 has two fast cores and six slow ones, and Android decides which one runs the game.
2. **Connection.** ${mb(Math.max(...resumed.map(r=>r.completedBytesBeforePlay)))} needs ${s(Math.max(...resumed.map(r=>r.completedBytesBeforePlay))/1250)} at 10 Mbps before latency. At 1.6 Mbps the first playable frame took about ${Math.round((tests.results.find(r=>r.name.includes('slow 3G'))?.detail?.firstPlayMs||0)/1000)} s.
`)
const failed=tests.results.filter(r=>!r.passed)
const core=fs.readFileSync(evidence+'core-results.txt','utf8').match(/RESULT: .*/)[0]
const scenes=Object.entries(parity),worst=scenes.sort((a,b)=>b[1].changedPercent-a[1].changedPercent)[0]
const windows=fs.existsSync(evidence+'windows-check.txt')?fs.readFileSync(evidence+'windows-check.txt','utf8').trim():'Not run.'
const note=r=>r.detail&&typeof r.detail==='object'?Object.entries(r.detail).map(([k,v])=>k+': '+(typeof v==='object'?JSON.stringify(v):v)).join(', '):String(r.detail||'')
fs.writeFileSync(out+'Regression-results.md',`# HOTO regression results

| Check | Result |
| --- | --- |
| Original simulation checks | ${core.replace('RESULT: ','')} |
| Browser journeys | ${tests.results.length-failed.length} passed, ${failed.length} failed |
| Pictures | All 296 present. Every lossless copy matches the previous web build's visible pixels |
| Recorded sounds and music | ${fs.readFileSync(evidence+'audio.txt','utf8').trim().replace(/\n/g,' ')} |
| Original assets | ${fs.readFileSync(evidence+'preservation.txt','utf8').trim()} |
| Windows game | ${windows.replace(/\n/g,' ')} |

## Browser journeys

| Journey | Result | Recorded values |
| --- | --- | --- |
${tests.results.map(r=>`| ${r.name} | ${r.passed?'Passed':'**Failed**: '+r.error} | ${note(r).replace(/\|/g,'/')} |`).join('\n')}

Most journeys run side by side, so times in this table are not performance results.

## Visual comparison

${scenes.length} scenes were opened from identical saves in the previous and the new build. The share of clearly different pixels was at most ${worst[1].changedPercent}% (${worst[0]}). The previous build drew the village at 80% resolution and enlarged it. This one draws it at full canvas resolution, so edges are slightly sharper and count as different. Averaged over small blocks, colours match to within 2 of 255 steps. Apart from edges, the inspected pairs differ only in moving things: animals, gulls, blinking, rain, light and the fading status message. The image pairs are in \`Verification/SaverUnity/parity\`.

## Not covered

- Gameplay journeys on real phones, Safari and Firefox. These checks used Chrome on the development PC. The phone test covers starting, running and smoothness only.
- A complete campaign played by hand in the browser from the diary to an ending. The endings were opened from prepared saves.
- Listening tests. The sound data is identical and every clip loaded, but nobody compared playback by ear.
- The six languages other than English and Indonesian were only checked on the settings page, plus the village signs in Japanese. Their other screens were not reviewed.
- The official Saver SDK and host. Both are still pending, so the local substitute was used. This is not a compliance result.
`)
const timing=`In a cold start at 10 Mbps, action sounds arrived ${lag('actionSoundsMs')} s after the first playable frame, and weather and animal sounds ${lag('weatherAndAnimalsMs')} s after it. Until then those sounds are silent.`
const design=fs.readFileSync(out+'Architecture.md','utf8')
fs.writeFileSync(out+'Architecture.md',design.includes('SOUND_TIMING')?design.replace('SOUND_TIMING',timing):design.replace(/In a cold start at 10 Mbps, action sounds arrived.*?those sounds are silent\./,timing))
const summary=`At 10 Mbps, a cold start reaches playable Unity gameplay in ${range(resumed,play)} for a resumed save and ${range(fresh,play)} for a new game on the PC's fast processor cores. On its slower cores that becomes ${range(resumedLittle,play)} and ${range(freshLittle,play)}. The previous build took 15.58 s to resume. ${phone?`On a real phone it took ${range(phoneRows('resume'),play)} and ${range(phoneRows('new game'),play)}.`:'These are desktop simulations, so test real phones before relying on five seconds.'}`
const readme=fs.readFileSync(out+'README.md','utf8')
fs.writeFileSync(out+'README.md',readme.includes('PERFORMANCE_SUMMARY')?readme.replace('PERFORMANCE_SUMMARY',summary):readme.replace(/At 10 Mbps, a cold start reaches playable.*/,summary))
console.log(summary)
