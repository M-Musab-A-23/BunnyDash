# Bunny Dash

A bright, low-poly 3D endless lane runner made in Unity. You play **Pip**, a round cream-coloured bunny with
lavender ear tips and a striped scarf. Hop, slide and dodge down a three-lane track through four themed worlds,
collect carrots, and spend them in the Carrot Patch shop.

Everything in the game is built by code when it starts: the bunny, every obstacle and prop, the scenery, the UI
and all the sound effects and music. There are no imported models, textures or audio files.

## How to play

Pip runs forward automatically and keeps getting faster. Stay alive as long as you can:

* **Switch lanes** to get around walls, hay bales, stumps and runaway carts.
* **Jump** over low things: fences, logs, snow drifts and crystal ridges.
* **Slide** under high things: gates, branches, icicle beams and hanging crystals. A slide sign with a down arrow
  marks them.
* Bumping into something from the side just knocks you back into your lane. Running into it head-on ends the run.
* **Carrots** are worth 10 points each and go into your carrot wallet. **Golden carrots** are rare and worth 5 carrots.
* Every themed section you reach gives a 250-point bonus.

Your score is the distance you run plus carrot points, doubled while Lucky Clover is active. The high score,
best distance and carrot wallet are saved between sessions.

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

## Features

* **Three-lane runner** with lane switching, jumping, sliding and a mid-air dive.
* **Four obstacle types**, each with its own look in every section:
  low barriers to jump, high bars to slide under, runaway carts that roll towards you, and lane-blocking walls.
* **Speed that keeps rising**, from 11 m/s up to 34 m/s, with tighter obstacle rows on later laps.
* **Four themed sections** that cycle every 600 m, each with its own sky, fog, light, scenery and obstacle mix:
  * **Clover Meadow**: picket fences, striped garden gates, veggie carts and hay bales among round trees and windmills.
  * **Maple Hollow**: fallen logs, low branches, barrel wagons and giant stumps under autumn maples.
  * **Frostfall Peaks**: snow drifts, icicle beams, sleds and ice walls between pines, snow bunnies and mountains.
  * **Glowcap Caverns**: crystal ridges, hanging crystals, mine carts and crystal pillars lit by glowing mushrooms.
* **Fair track generator**: every row keeps a passable path that never jumps more than one lane, carts never roll
  down that path, and each section starts with a short breather under a bunny-eared arch.
* **Carrots and golden carrots** in lines and arcs that show the way over and under obstacles.
* **Four bunny power-ups**:
  * **Whisker Pull**: nearby carrots fly to you.
  * **Burrow Bubble**: a bubble that absorbs one crash and knocks the obstacle away.
  * **Lucky Clover**: double points.
  * **Bounce Paws**: every jump becomes a super hop with a flip, high enough to clear carts and slide bars.
* **Carrot Patch shop**: spend carrots on
  * power-up upgrades (5 levels each, +2 seconds per level, 60 to 500 carrots), and
  * five outfits for Pip: Clover (free), Dusk, Marmalade, Snowdrop and Cocoa.
* **Title menu, HUD (score, carrots, distance, active power-ups with timers, section name), pause menu,
  game-over screen** with the reason for the crash, restart, and a saved high score.
* **Settings** for music volume, sound volume and fullscreen. Resuming counts down 3, 2, 1.
* **A gentle start**: a long run-up, and no walls or carts in the first 220 m.
* Leaving a run early (restart, main menu or closing the game) still keeps its carrots and score. Demo runs are not saved.
* Cartoon shading with ink outlines, rounded models, a painted sky with clouds and stars, and a track that curves
  away into the distance.
* Synthesised sound effects and a looping chiptune track. Bloom, soft shadows and fog with URP.

## Saved data

Stored with Unity `PlayerPrefs` under the `BunnyDash3D.` prefix: high score, best distance, carrot wallet, total
carrots collected, number of runs, upgrade levels, owned and selected outfit, and the sound settings.

## Building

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
