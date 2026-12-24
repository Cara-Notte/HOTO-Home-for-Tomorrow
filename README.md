# HOTO: Home for Tomorrow

A cozy pixel-art survival game about keeping a family together. Your mom is ill, the cottage is falling apart and the bills are due. Gather, trade, cook and care for her, one day at a time.

![The opened journal on the title screen](docs/screenshots/menu.png)

## Download

Get the latest version from the [Releases page](../../releases/latest).

| Platform | How to play |
| --- | --- |
| **Windows** | Extract the ZIP and open `HOTO.exe`. Keep the files beside it. |
| **Android** | Download `HOTO-Android.apk` on your phone and open it. Android asks you to allow the install. |
| **Web** | Extract the ZIP and open `Play-HOTO.cmd`. It needs [Node.js](https://nodejs.org) and opens the game in your browser. |

## The game

- **Win** by curing Mom, finishing both house repairs and clearing every debt while you both stay alive.
- **Explore** a beach, a forest, your home and a town, on foot in either direction.
- **Earn a living** by chopping wood, fishing, working shifts and trading at the market.
- **Handle money**: a savings account, credit cards with real trade-offs, a mortgage and a loan shark.
- **Watch the sky**: sun, wind, rain and storms change how fast you walk, and day turns to night.
- **Three difficulties**, two playable characters, and an illustrated opening and endings.
- **Eight languages**: English, Bahasa Indonesia, 简体中文, Español, 日本語, 한국어, Русский and Português.

| | |
| --- | --- |
| ![The family home](docs/screenshots/interior.png) | ![The town merchant](docs/screenshots/shop.png) |
| ![Choosing a character](docs/screenshots/choice.png) | ![A winning ending](docs/screenshots/victory.png) |

On a phone:

<img src="docs/screenshots/phone-menu.png" alt="The journal on a phone" width="240"> <img src="docs/screenshots/phone-choice.png" alt="Choosing a character on a phone" width="240"> <img src="docs/screenshots/phone-home.png" alt="Caring for Mom on a phone" width="240">

## Controls

| Action | Keyboard and mouse | Touch |
| --- | --- | --- |
| Walk | WASD, arrow keys or click the ground | Tap the ground |
| Interact | E | Tap the prompt |
| Bag | I or Tab | Tap the bag |
| Pause or go back | Esc | Tap the pause button or use the back button |

## Behind the scenes

- **One codebase, three platforms.** Platform differences are small `#if` branches in the same C# source.
- **Fast web start.** The web version splits Unity's engine so the browser first downloads only what it needs. A saved game became playable after 3.5 MB instead of 17.9 MB. On a Samsung Galaxy A15 at a simulated 10 Mbps it took 4.0 to 5.0 seconds, and a new game took 5.5 to 5.7. See the [performance report](docs/web-performance.md) and [how it works](docs/web-architecture.md).
- **Made for phones too.** The Android app has phone-sized text, touch wording in all eight languages and saves when you leave. It ran at 90 frames per second on a Galaxy A15. Build it with `Tools/Mobile/Build.ps1`.
- **Tested by playing itself.** The Windows game has a built-in self-test with 7,416 checks. The web version has 22 automated playthroughs.
- **Art and sound tools.** Many illustrations, music tracks and sound effects are produced by the Python scripts in `Tools`.

## Open the project

1. Install **Unity 6000.5.10f1**.
2. Open this folder in Unity Hub and open `Assets/Hoto/Scenes/Hoto.unity`.
3. Press Play, or use **HOTO > Build Windows**.

The game code is in `Assets/Hoto/Scripts`. Balance settings are in `Assets/StreamingAssets/hoto-config.json`.

## Credits and license

Game by [Cara-Notte](https://github.com/Cara-Notte).

- [iTween](https://openupm.com/packages/com.pixelplacement.itween/) by Bob Berkebile, used under the license in `Assets/Plugins/iTween`
- Manrope and Noto Sans CJK fonts, under the SIL Open Font License files in `Assets/Hoto/Resources`
- Liberation Sans, included with Unity's TextMesh Pro resources

You are welcome to read the code. The game's code, art and audio are not licensed for reuse. All rights reserved.
