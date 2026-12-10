![Kinked Fury logo](Kinked%20Fury%20logo%402x.png)

# Kinked Fury

**Project Breakdown** · Jack Lepien · AET 330T AI Explorations, Fall 2026 · December 7, 2026

[Windows demo on itch.io](https://end-of-the-watch.itch.io/kinked-fury-demo) · [Source repository](https://github.com/JackLepien/Kinky-Fury)

![The player swings a tall cyan whip toward a flying eye in the dungeon](../../Kinked%20Fury%20Presentation/Screenshots/08-high-whip-swing.png)

*A steep curve brings the whip's tip up to a flying eye while the player stays on the dungeon floor.*

## Overview

*Kinked Fury* is a 2D action platformer for fans of Castlevania-style games, especially *Symphony of the Night* and *Aria of Sorrow*. The player draws a chain-whip path with the mouse, saves it to one of three slots, and swings it with a single key. Bends and loops give players control over where their whip reaches. The idea came from Netflix's *Castlevania*, where the hero bends his whip into whatever shape the moment needs. AI assistance made it feasible to build a playable version of an idea I had several years ago.

The Windows demo takes place in one long dungeon room with ground, flying, and ranged enemies. The exit restarts the room and carries the current whip loadout into the next run.

## Goals

The pitch aimed to make players feel clever for designing a shape that solves a combat problem. The technical goals were freehand drawing with a hard length cap, stats derived from shape, and a loadout of two or three shapes that swing on a single button press. The MVP called for two or three enemy types in one room, each beatable with at least two shapes. Starter shapes were intended to teach the trade-offs.

The demo delivers freehand drawing, three slots, and three enemy types. The final combat system rewards hitting with specific parts of the whip. The linked map, starter shapes, guided tutorial, and disk saves were cut from the demo.

## Starting point and tech stack

- **Unity 6000.3.0f1 and C#**, with URP 17.3, the Input System 1.16, and the Unity Test Framework. I started from scratch and had about five years of Unity experience, mostly in 2D.
- **Windows desktop** was the target because of prior WebGL resolution and resizing issues.
- **Art** came mainly from itch.io packs. Python tools including Pillow, NumPy, psd-tools, and SciPy were used to prepare art. AI-generated frames were adapted for the whip-throw animation.
- **AI assistance** came primarily from Claude Code (Sonnet 5.5 and Opus 5.5), with OpenAI Codex (GPT-6.2 Astra) used for finishing work. The [session transcripts](../transcripts/) record experiments, changes, and checks.

## Design

**Visual style.** Dark stonework, torchlight, and vines establish the gothic dungeon. The whip uses colored segments to show its damage zones. Most sprites use 23 pixels per unit and Point filtering, with a pixel-perfect camera at a 640 × 360 reference resolution. At 1080p this gives a 3× scale. The wizard uses 40 pixels per unit to fit the scene at its intended size.

**Controls.** A/D move, and holding W jumps higher. Tab opens the whip editor, where the player drags from the anchor ring, selects a slot with J/K/L, and clicks **Save to selected slot**. Tab or Esc closes the editor. In play, J/K/L swing the corresponding shapes.

![The whip editor shows an unsaved curve traced on a grid](../../Kinked%20Fury%20Presentation/Screenshots/03-whip-editor.png)

*The editor previews the draft on a grid and displays its length, height, and damage zones.*

![The whip editor shows the curve saved to slot K](../../Kinked%20Fury%20Presentation/Screenshots/04-whip-loadout.png)

*The saved curve occupies slot K. The three slots let the player keep shapes for different encounters.*

![The player swings a low whip toward a slime](../../Kinked%20Fury%20Presentation/Screenshots/06-whip-swing.png)

*A low, outward swing brings the tip down toward a ground target. The purple root, cyan body, and orange tip make the zones visible in play.*

![The player stands under the arch at the entrance to Level 1](../../Kinked%20Fury%20Presentation/Screenshots/01-dungeon-entry.png)

*Level 1 begins at a torchlit arch and continues through a single room with ledges at several heights.*

![A green slime patrols the dungeon floor](../../Kinked%20Fury%20Presentation/Screenshots/05-slime.png)

*The slime patrols at floor level, where a low whip path can reach it from a distance.*

![The player jumps with a flying eye overhead](../../Kinked%20Fury%20Presentation/Screenshots/07-flying-eye.png)

*The flying eye occupies the space above the ground patrol. The player can jump or draw a taller whip to reach it.*

![The wizard casts a red projectile from a raised ledge](../../Kinked%20Fury%20Presentation/Screenshots/10-wizard-projectile.png)

*The wizard attacks from a ledge. The whip's root can reflect an incoming projectile.*

![The player reaches the arched dungeon exit](../../Kinked%20Fury%20Presentation/Screenshots/11-dungeon-exit.png)

*The exit reloads Level 1 with the current loadout, so the player can try the room again with the same shapes.*

## How the system works

```text
Mouse stroke → length cap → simplify → smooth → whip shape
Whip shape + derived stats → three-slot loadout → swing playback
Swing playback → circle overlap checks → damage or reflection
Enemy contact or projectile → player health and hurt state
```

- **Drawing and playback.** The editor gathers points up to a length cap. Ramer–Douglas–Peucker simplification reduces hand jitter, then a Catmull–Rom spline smooths the retained points. The processed shape stores its derived stats. During playback, the whip extends from the hand, and evenly spaced circles check for hits along the visible path.
- **Damage and reflection.** The default root, body, and tip damage values are 5, 10, and 20. The root occupies the first third of the path and can reflect wizard projectiles. The tip occupies the last 0.5 units and deals damage once fully extended. The collision radius is 0.25 units. The system tracks damage already dealt to each enemy, so hitting a stronger zone later adds only the difference.
- **Player and enemies.** The player controller handles movement and jumping. Player health handles hurt and death. Enemies share sprite playback and health components. Slimes and eyes use the patrol and contact-damage components. The stationary wizard releases a projectile during its cast animation.
- **Level and audio.** `Level1Builder.cs` generates the room, places the enemy prefabs and exit, and calls the audio setup. The scene plays a looping music track. Whip sounds distinguish regular swings, root and tip hits, and projectile reflections.

## Process and key decisions

**Timeline.** The pitch and first commit were in early November. The Nov 8–9 work proved the stroke pipeline and whip playback. The next recorded implementation work, on Nov 30, added the controller, drawing menu, loadout, damage zones, and camera. Dec 6–7 added the final player sprites and whip animation, built the dungeon, placed enemies, and wired the wizard, exit, and audio.

1. **Choose the stroke pipeline by feel.** I compared smoothing presets in the editor and kept “Simplify then Spline.” The stroke tests cover tight spirals, corners, jitter, degenerate inputs, and the length cap.
2. **Put damage on the whip path.** The original pitch tied damage and hitbox size to length. The final design uses fixed hitbox thickness and rewards placing the tip on target. A fixed tip occupies a smaller fraction of a longer whip. Shape height still produces a defense stat in the code, which combat currently leaves unused.
3. **Use asset packs for the main sprites.** Early generated sprites had an inconsistent pixel grid and uneven detail across frames. Dreamir's Spearwoman provided a consistent base. The six-frame generated whip throw had a clean grid, so I kept it and refined the opening pose, hip movement, and hair with a script.
4. **Build one room that uses different heights.** A single room gave the slime, flying eye, and wizard distinct positions while keeping the demo focused on experimenting with whip paths.

**Redirecting the Agent.** On Nov 30, I tried a tip that occupied 5% of the whip. The Agent pointed out that the tip grew with the whip under that rule, weakening the intended aiming trade-off. I directed it to restore a fixed length and reduce the original 1-unit tip to 0.5 units. The Agent updated the damage-zone tests to check the revised boundaries. [Damage rework transcript](../transcripts/2026-11-30_06-10_damage-rework-hunter-sprite-and-camera-session.md)

## Testing and results

**Automated tests.** The Nov 30 session recorded 42 passing PlayMode tests after fixing an order-dependent input fixture issue. A fresh batch run produced no result because this installation did not provide Unity's headless editor entitlement. The 42 passes apply to the Nov 30 snapshot.

**Hands-on checks.** Session notes record checks of the player animations, Level 1 layout, and enemy knockback and pause. The presentation captures show the editor and loadout, several swings, the three enemy encounters, and the dungeon exit. Peer feedback was not recorded in the project materials.

| Goal | Demo result |
|---|---|
| Draw a freeform whip within a length cap | Implemented, with stroke-processing tests for edge cases |
| Carry two or three shapes and swing each on demand | Three J/K/L slots, preserved when the exit reloads the room |
| Derive gameplay behavior from shape | Geometry determines reach and damage-zone placement. The derived defense value remains unused |
| Provide starter shapes, a tutorial, and persistent saves | Slots start empty, and the loadout lives in memory |
| Include melee, flying, and ranged enemies | Slime, flying eye, and projectile-casting wizard are placed in Level 1 |
| Beat every enemy with at least two shapes | This criterion has no recorded playtest |
| Publish a playable build | The Windows demo is listed on itch.io |
| Build a linked map and expanded encounters | The demo consists of one long room. The boss, extra traversal, and puzzles were stretch goals |

## Reflection

Comparing stroke pipelines in the editor let me make a concrete decision about how much of a player's original gesture to preserve. The same approach helped with combat. Trying a percentage-based tip exposed a trade-off that was easier to see in a specific example, and the fixed 0.5-unit tip gave long whips a clearer precision cost.

The art experiments also gave me a useful standard for judging generated frames. The consistent base sprites came from an asset pack. I used the generated whip throw after checking that its frames shared a clean pixel grid and editing it to match the player. For a future pass, I'd test two different shapes against each enemy and use those results to choose the first shapes a player sees.

## Credits and sources

| Item | Source | Licence or status |
|---|---|---|
| Whip sounds and music loop | [Universfield via Pixabay](https://unil.ink/universfield) | Exact asset terms unconfirmed |
| Player sprites | [Spearwoman by Dreamir](https://dreamir.itch.io/spearwoman) | Use and modification allowed in free and commercial games. Redistribution or resale of the asset pack is prohibited |
| Whip-throw frames | AI-generated frames, edited with a project script | Exact tool and terms unconfirmed |
| Dungeon art, backgrounds, and HUD assets | [Blueberry Assets](https://blueberry-assets.itch.io/), [SastiPriyan](https://sastipriyan.itch.io/), and [EmmaJaunt](https://emmajaunt.itch.io/) | The project credits list creators. Pack-by-pack terms are unconfirmed |
| Wizard | [EVil Wizard 2 by LuizMelo](https://luizmelo.itch.io/evil-wizard-2) | CC0, per the included licence |
| Flying eye | [Monsters Creatures Fantasy by LuizMelo](https://luizmelo.itch.io/monsters-creatures-fantasy) | CC0 |
| Slime | [Monsters Creatures Fantasy 2 by LuizMelo](https://luizmelo.itch.io/monsters-creatures-fantasy-2) | CC0 |
| Wizard projectile effect | [Pixel Art VFX – Necromancer by Frostwindz](https://frostwindz.itch.io/pixel-art-spell-animations-necromancer) | Exact asset terms unconfirmed |
| Engine and runtime packages | Unity Technologies | Unity licence terms |
| Art preparation tools | Pillow, NumPy, psd-tools, SciPy | Open source |
| AI coding tools | Claude Code and OpenAI Codex | Respective service terms |
