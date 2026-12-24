# HOTO cold-start performance

At 10 Mbps, a resumed save became playable in 3.50 to 3.52 s on this PC's performance cores and 4.01 to 4.33 s on its slower efficiency cores. A new game took 4.14 to 4.18 s and 4.67 to 4.71 s. 12 of 12 cold runs were under five seconds. The previous build took 15.58 s to resume a save.

The result depends on the processor. Windows decides which kind of core the browser gets, so the same build can land in either range. An earlier version of this report listed only runs that had landed on the fast cores.

On the real phone tested, a resumed save took 4.02 to 4.96 s and a new game 5.54 to 5.73 s. The PC runs below use Chrome with a simulated phone screen and connection.

## On a real phone

Samsung Galaxy A15 over USB, with the PC limiting the game to 10 Mbps with 80 ms latency. Each run used a new address, so nothing was cached.

| Run | Last startup file | Engine and world built | First playable frame | Movement response | Frames per second while running |
| --- | ---: | ---: | ---: | ---: | ---: |
| Resumed save 1 | 3.26 s | 4.27 s | **4.96 s** | 91 ms | 84 |
| New game 1 | 3.79 s | 4.86 s | **5.73 s** | 14 ms | 88 |
| Resumed save 2 | 3.26 s | 3.49 s | **4.02 s** | 77 ms | 86 |
| New game 2 | 3.76 s | 4.71 s | **5.59 s** | 24 ms | 87 |
| Resumed save 3 | 3.25 s | 4.17 s | **4.90 s** | 82 ms | 84 |
| New game 3 | 3.76 s | 4.70 s | **5.54 s** | 19 ms | 88 |

These runs tap through the journal by themselves and never touch the screen. The new game taps through the whole opening story instantly, which nobody reading it would do.

### Played by hand

A person did the tapping and the page only measured. Real touches matter, because Android can raise the processor speed for them. The last column is the time from the final tap to control. The start time includes however long the player waited or read, so it is not a loading time for a new game. A round where the player chose New Game on the saved-game page counts as a new game.

| Run | First playable frame | Wait after the last tap |
| --- | ---: | ---: |
| New game, read at the player's own pace | **12.59 s** | 0.22 s |
| Resumed save | **5.81 s** | 0.42 s |
| Resumed save | **3.84 s** | 1.31 s |
| New game, read at the player's own pace | **16.27 s** | 0.28 s |

## Before and after

| | Previous build | This build |
| --- | ---: | ---: |
| Cold start to playable, resumed save, performance cores | 15.58 s | 3.50 to 3.52 s |
| Cached return visit | 1.42 s | 1.16 s |
| Engine code needed to start | 5.49 MB | 1.77 MB |
| Unity data | 3.20 MB | 0.88 MB |
| Pictures and sounds needed to start | 8.32 MB | 0.45 MB |
| Total received before play, resumed save | 17.9 MB | 3.48 MB |

No gameplay, content or quality was removed to get here. Unity's 3D renderer and 3D physics engine, which HOTO does not use, are left out of the web build. Another 2.48 MB of engine code, the remaining pictures, the sounds and the music arrive during play. The previous build was not measured separately on each kind of core.

## Cold runs on the PC

Each run used a new Chrome profile with no game files. Resumed runs started with only a real campaign save, made by playing through the cottage door.

| Run | Cores | Engine and world built | Environment ready | First playable frame | Movement response | Bag opens | Received before play |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Resumed save 1 | Performance | 3.18 s | 3.31 s | **3.51 s** | 12 ms | 92 ms | 3.48 MB |
| Resumed save 2 | Performance | 3.16 s | 3.31 s | **3.52 s** | 23 ms | 89 ms | 3.48 MB |
| Resumed save 3 | Performance | 3.15 s | 3.31 s | **3.50 s** | 25 ms | 89 ms | 3.48 MB |
| New game 1 | Performance | 3.70 s | 3.83 s | **4.14 s** | 23 ms | 84 ms | 4.15 MB |
| New game 2 | Performance | 3.74 s | 3.87 s | **4.18 s** | 15 ms | 99 ms | 4.15 MB |
| New game 3 | Performance | 3.71 s | 3.84 s | **4.17 s** | 12 ms | 96 ms | 4.15 MB |
| Resumed save 1 | Efficiency | 3.50 s | 3.67 s | **4.01 s** | 16 ms | 178 ms | 3.48 MB |
| Resumed save 2 | Efficiency | 3.45 s | 3.66 s | **4.07 s** | 30 ms | 163 ms | 3.48 MB |
| Resumed save 3 | Efficiency | 3.68 s | 3.89 s | **4.33 s** | 24 ms | 143 ms | 3.48 MB |
| New game 1 | Efficiency | 4.05 s | 4.21 s | **4.67 s** | 18 ms | 139 ms | 4.15 MB |
| New game 2 | Efficiency | 4.06 s | 4.23 s | **4.71 s** | 10 ms | 132 ms | 4.15 MB |
| New game 3 | Efficiency | 4.02 s | 4.18 s | **4.70 s** | 26 ms | 146 ms | 4.15 MB |

- **Engine and world built:** Unity is running and the complete world and interface exist.
- **Environment ready:** every picture for the first location is on its texture.
- **First playable frame:** the game reports Playing, the journal and loading layer are gone, and two more frames have been drawn. Every time is counted from page navigation.
- **Movement response:** from pressing a direction key to Unity moving the player. "Already walking" means one of the test's quick taps on Skip had landed on the ground and moved the player before the key was pressed.
- **Received before play:** files that had finished downloading. A part still in progress is not counted.

A new game takes longer because the four story illustrations share the connection. The test taps through the story as fast as the pages allow, so someone who reads the story should wait less or not at all.

### An occasional delay on this PC

In about one new game in six, two graphics calls in Unity's first frame each blocked for almost exactly half a second. They normally take 30 ms together. It happened in 9 of 53 extra runs of this build and in 2 of 10 runs of the version before the renderer change, so it is not new. Neither a browser that had been open for longer nor preparing the graphics programs early removed it. The phone traces did not show it. Its cause is not known.

Across those 53 runs on the performance cores, including the delayed ones, the middle result was 4.53 s and 43 were under five seconds. The earlier version's middle result was 5.16 s.

### What is still arriving when play begins

- Action sounds arrived 0.8 s after the first playable frame, and weather and animal sounds 5.8 s after it. Those sounds are silent until then.
- After the first frame, the resumed runs sprinted right for four seconds, the fastest way to outrun the scenery. The game did not pause for scenery in any of the 6 runs. A pause shows the loading layer only after 300 ms.
- The rest of the engine, all pictures and the other languages were in place at 12.49 s.

## Method

10 Mbps down, 2 Mbps up, 80 ms latency, 432 × 768 viewport at 2.5 pixel density, touch input, reduced motion, local server with Brotli. To repeat it, start the preview and run `Tools/SaverUnity/measure.ps1`. The raw timings, including every download, are in `Verification/SaverUnity/performance-10mbps-*.json`. `phone-test.cjs` runs the same journeys on an Android phone over USB.

## What still limits the start

1. **Processor time.** The last file a resumed save needs arrives at about 3.30 s, and Unity does part of its setup meanwhile. On a slower processor that setup dominates. In a function-level profile, Unity's own start is now the largest part, followed by the interface and the world. An eight-core phone like the Galaxy A15 has two fast cores and six slow ones, and Android decides which one runs the game.
2. **Connection.** 3.48 MB needs 2.78 s at 10 Mbps before latency. At 1.6 Mbps the first playable frame took about 19 s.
