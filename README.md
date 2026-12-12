# Bunny Dash

**A 3D endless runner for Windows. Hop, slide and dodge down a three-lane track through four wild worlds, grab every
carrot you can, and dress up your bunny with the winnings.**

![Title screen](docs/screenshots/title.jpg)

| 1. Clover Meadow | 2. Maple Hollow |
|---|---|
| ![Clover Meadow](docs/screenshots/meadow.jpg) | ![Maple Hollow](docs/screenshots/maple.jpg) |
| **3. Frostfall Peaks** | **4. Glowcap Caverns** |
| ![Frostfall Peaks](docs/screenshots/frost.jpg) | ![Glowcap Caverns](docs/screenshots/caverns.jpg) |

## Download and play

1. Open the **[latest release](../../releases/latest)** and download `BunnyDash-Windows.zip`.
2. Right-click the zip, choose **Extract All**, then open the extracted folder.
3. Double-click **`BunnyDash.exe`**. No installer needed. Keep the files next to it where they are.

> **"Windows protected your PC"?** The game isn't code-signed, so SmartScreen may warn you the first time. Click
> **More info → Run anyway**.

**Requirements:** Windows 10 or 11 (64-bit) with a DirectX 11 graphics card or integrated GPU. A keyboard, a mouse or
touch screen, or an Xbox-style gamepad.

## The story

Pip is a small cream-coloured bunny with lavender ear tips, a striped scarf and a serious carrot habit. One morning the
whole winter store is gone, and a trail of crumbs leads out of the burrow.

It runs across **Clover Meadow**, down into **Maple Hollow**, up over **Frostfall Peaks** and deep into the
**Glowcap Caverns**, then all the way round again. Pip has never been good at stopping.

## How to play

Pip runs forward automatically and keeps getting faster. Stay on your paws as long as you can:

* **Switch lanes** to get around walls and runaway carts.
* **Jump** over low things.
* **Slide** under high things. A sign with a down arrow marks them.
* Bumping into something from the side just knocks you back into your lane. Running into it head-on ends the run.
* Every new world you reach gives a **250-point bonus**, and each passes through a bunny-eared arch.

![An arch into the next world](docs/screenshots/arch.jpg)

The first stretch is a gentle warm-up. After the first lap of all four worlds the rows get tighter.

## The four worlds

A new world starts every 600 m, each with its own sky, light, scenery and obstacles.

| World | Jump over | Slide under | Watch out for | Go around |
|---|---|---|---|---|
| **Clover Meadow** | Picket fences | Garden gates | Veggie carts | Hay bale stacks |
| **Maple Hollow** | Fallen logs | Low branches | Barrel wagons | Giant stumps |
| **Frostfall Peaks** | Snow barriers | Icicle beams | Runaway sleds | Ice walls |
| **Glowcap Caverns** | Crystal ridges | Hanging crystals | Mine carts | Crystal pillars |

## Carrots, power-ups and the shop

**Carrots** are worth 10 points each and go into your wallet. **Golden carrots** are worth 5 carrots.

| Power-up | Effect | Lasts |
|---|---|---|
| **Whisker Pull** | Nearby carrots fly to you | 9 s |
| **Burrow Bubble** | Absorbs one crash and knocks the obstacle away | 12 s |
| **Lucky Clover** | Double points | 10 s |
| **Bounce Paws** | Every jump is a super hop that clears carts and slide bars | 8 s |

![The Carrot Patch shop](docs/screenshots/shop.jpg)

Spend carrots in the **Carrot Patch** shop:

* **Upgrades:** five levels per power-up, +2 seconds each, from 60 to 500 carrots.
* **Outfits:** Clover (free), Dusk (80), Marmalade (180), Snowdrop (320) and Cocoa (500).

Your score is the distance you run plus carrot points. Leaving a run early (restart, main menu or closing the game)
still keeps its carrots and score.

## Controls

| Action | Keyboard | Mouse / touch |
|---|---|---|
| Switch lane | Left / Right arrows, A / D | Swipe left / right |
| Jump | Up arrow, W, Space | Swipe up or tap |
| Slide (in the air: dive, then slide) | Down arrow, S, Left Shift | Swipe down |
| Pause / resume | Esc or P | Pause menu buttons |
| Restart (paused or game over) | R, or Space on the game-over screen | Buttons |
| Carrot Patch shop (menu or game over) | C | Shop button |
| Back to the menu | Esc (game over, shop), Q (paused) | Buttons |
| Sound on / off | M | |
| Fullscreen / windowed | F or F11 | |
| Settings (title screen or paused) | O | Settings button |
| Demo mode (Pip plays automatically) | F2 | |
| Quit (title screen) | Q twice | Quit button |

**Gamepad** (Xbox layout): left stick to switch lane, jump and slide, A to jump or confirm, B to slide or go back,
X to restart, Y for the shop, Start to pause.


![Settings](docs/screenshots/settings.jpg)

Settings has separate music and sound volumes and a fullscreen toggle. Resuming from pause counts down 3, 2, 1.
Press **F2** to watch Pip play on autopilot. Demo runs are never saved.

## Under the hood

Everything is built by code when the game starts. There are no imported models, textures or audio files.

* Cartoon shading with soft two-tone light, ink outlines, rim light and shadows (custom URP shaders)
* Rounded meshes generated at run time
* A painted sky with sun, drifting clouds and cave stars
* A track that curves away into the distance, with close obstacles dissolving so they never block the view
* Bloom, colour grading, vignette and fog
* A track generator that always leaves a passable path, moving at most one lane between rows
* Synthesised sound effects and a looping chiptune track

## Saved data

Stored with Unity `PlayerPrefs` under the `BunnyDash3D.` prefix: high score, best distance, carrot wallet, total
carrots collected, number of runs, upgrade levels, owned and selected outfit, and the sound settings.

## Building from source

Requirements: **Unity 6000.3.24f1** with **Windows Build Support (Mono)**, installed through Unity Hub in the
default location (`C:\Program Files\Unity\Hub\Editor\6000.3.24f1`).

**One click:** close the project in the editor and run `Build-Windows.cmd` in the project root. It imports the
project, configures it, builds the scene and writes:

* `Build/Windows/BunnyDash.exe` (with `BunnyDash_Data`, `UnityPlayer.dll` and friends next to it)
* `Build/BunnyDash-Windows.zip`, ready to share

**From the editor:** open the project in Unity Hub, then use the **Bunny Dash** menu:

1. **Configure Project** creates the URP pipeline asset, post-processing profile and player settings.
2. **Build Game Scene** writes `Assets/BunnyDash/Scenes/BunnyDash.unity`.
3. **Build Windows EXE** builds `Build/Windows/BunnyDash.exe`.

`>> DO EVERYTHING` runs all three. **Open Game Scene** opens the scene so you can press Play.

**Command line:**

```
"C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe" -batchmode -buildTarget Win64 -projectPath D:\BunnyDash -executeMethod BunnyDash.EditorTools.BuildTool.Batch -logFile Build\unity.log -quit
```

### Player command-line options

| Option | Effect |
|---|---|
| `-autoplay` | Start a run straight away in demo mode and restart automatically after each crash |
| `-shop` | Open the Carrot Patch shop on start |
| `-capture <folder>` | Save a screenshot into the folder every few seconds |
| `-captureEvery <seconds>` | Screenshot interval (default 3) |
| `-quitAfter <seconds>` | Quit after this many seconds |

## Project layout

```
Assets/BunnyDash/
  Scripts/
    BunnyDashGame.cs      game flow: menu, run, crash, game over, shop, scoring
    Core/                 materials, shapes, power-ups, outfits, save data, camera, mood lighting, particles, demo autopilot
    Player/               Pip's model and animation, lane runner movement
    World/                themes, prop builders, track generator, track items
    UI/                   uGUI helpers and all screens
    Input/                keyboard, mouse, touch and gamepad input
    Audio/                synthesised sound effects and music
  Editor/                 Bunny Dash menu: project setup, scene builder, Windows build
  Resources/Shaders/      cartoon surface, glass and sky shaders
  Resources/PostFX.asset  post-processing profile (generated by the setup)
  Settings/               URP pipeline and renderer assets (generated by the setup)
  Scenes/BunnyDash.unity  the only scene
  Art/BunnyDash_Icon.png  application icon
Tools/Export-Windows.ps1  batch build script used by Build-Windows.cmd
```

## Tuning

* Speeds, scoring and bonuses: constants at the top of `Scripts/BunnyDashGame.cs`.
* Jump height, gravity and slide time: `Scripts/Player/BunnyRunner.cs`.
* Section length, colours, lighting and obstacle mix: `Scripts/World/Theme.cs`.
* Row spacing, carrot patterns and power-up frequency: `Scripts/World/TrackSpawner.cs`.
* Power-up durations and names: `Scripts/Core/PowerUps.cs`. Shop prices: `Scripts/Core/SaveData.cs` and `Scripts/Core/Outfits.cs`.

## Credits

Designed and developed by **Muhammad Musab Abdullah** ([@M-Musab-A-23](https://github.com/M-Musab-A-23)).

Made with [Unity](https://unity.com/) and the Universal Render Pipeline.
