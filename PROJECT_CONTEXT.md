# Bunny Dash: project context

Started as a small 2D pixel-art runner inside the VAR labs Unity project (`D:\My Unity Labs Scenes\Assets\BunnyDash`).
Split out into this standalone project and rebuilt as a 3D three-lane endless runner. The labs project was not changed.

## Status (Dec 2026)
- Unity 6000.3.24f1, URP 17.3, legacy Input Manager, Mono, DirectX 11, linear colour. Same setup as `D:\DeadEye`.
- Build: `Build/Windows/BunnyDash.exe`, zip at `Build/BunnyDash-Windows.zip` (via `Build-Windows.cmd`).
- Everything is procedural: shapes, materials (made at run time from the shaders in `Resources/Shaders`), UI, audio.

## Layout
- `Assets/BunnyDash/Scripts`:
  - `BunnyDashGame.cs`: state machine (Menu, Shop, Playing, Paused, Resuming, Crashed, GameOver), scoring, collisions.
  - `Core`: MaterialBank, Shapes, PowerUps, Outfits, SaveData, CameraRig, Mood (sky/fog/sun blends), Bits, Autopilot.
  - `Player`: BunnyModel (Pip), BunnyRunner (lanes, jump, slide).
  - `World`: Theme (4 sections), PropFactory, TrackSpawner (row generator with a guaranteed path), TrackItem.
  - `UI`: UIKit, GameUI. `Input`: BunnyInput. `Audio`: BunnyAudio.
- `Assets/BunnyDash/Editor`: the `Bunny Dash` menu. `BuildTool.Batch` = configure + build scene + build exe.

## Design notes
- Collectible and currency: carrots (golden carrots = 5). Power-ups: Whisker Pull, Burrow Bubble, Lucky Clover, Bounce Paws.
- World moves forward in +Z; everything is shifted back by 1000 m when the bunny passes z = 1000 (floating origin).
- Collisions are simple boxes (no physics engine). Side bumps bounce the bunny back into its lane.

- `Resources/Shaders/Common.hlsl` holds the track curve and the dither fade that keeps passed or very close
  obstacles from covering the camera. Ground and far scenery use flat materials (no outline, no fade).

## Ideas
- Missions/daily goals, more outfits, a skinned bunny model, WebGL build.
