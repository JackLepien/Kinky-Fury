# Specification

> EDITING DIRECTIVE: DEVELOPER AND AGENT EDIT THIS FILE COLLABORATIVELY. THE DEVELOPER MUST REVIEW AND APPROVE ITS CONTENT.

Purpose: Keep a concise, testable description of what the project should do now and how the system is structured to do it.

## Working agreement

Developer: Approve the intended behavior and the system's structure, test directly, understand each part well enough to explain it in your own words, and update this file whenever either changes.

Agent: Read the project documents and inspect the project. Turn the Developer's decisions into acceptance checks without inventing product choices or freezing details that still need testing. Propose structures suited to the project's scope, with their trade-offs, in plain language. Keep the architecture consistent with the actual project and point out where they have drifted apart. Do not restructure the project without the Developer's approval.

When you begin this step, start a fresh chat so its transcript stays clean. For example:

`Read the project documents, inspect the project, and help me specify what the next version should do.`

## Intended experience

Last updated 2026-12-07. Drafted by the Agent from the pitch and the code; **the Developer has not yet reviewed or approved it.**

A hobbyist fan of Castlevania-style platformers walks through a gothic room, draws a whip shape in a pause menu, and swings it in real time at enemies. The whip is an "unrealistic" chain-whip: it follows the drawn shape with right angles and spirals. The player should feel smart for finding a shape that works and notice that where along the whip a hit lands changes the damage. They fight three kinds of enemy (a melee slime, a flying eye and a ranged dark wizard), take hits with a visible reaction and reach an exit door.

Where the built game falls short of the pitch is stated in each section below and collected in `handoff.md`.

## Behavior and acceptance checks

Status column: **Auto** = an automated test exists (and its last known result); **Dev** = the Developer has reported it works by playing; **Unverified** = written but not run or watched; **Not built**. The Agent could not run Unity in the Dec 6-7 sessions (the Nov 30 session could), so only the Developer can mark a row verified. The last recorded full test run is Nov 30 (42 PlayMode tests passing); every test written since is **unrun**.

### Whip (the core mechanic)

| ID | Behavior | Counts as working when | Status |
|---|---|---|---|
| W1 | Draw a freeform shape in the pause menu (Tab opens it; Esc or Tab closes) | The stroke must start on the anchor ring at the hand, one grid cell equals one world unit, and the line cannot pass 12 units. A drawing under 30% of that is rejected. | Auto (Nov 30) and Dev |
| W2 | The stroke is cleaned up before use | Resample, then simplify, then spline give a smooth line that matches the drawing, including for the extreme inputs (tight spiral, zigzag, jagged line, zero-length stroke, single point, over-length stroke). | Auto (Nov 30) |
| W3 | Save to a 3-slot loadout | J/K/L choose the slot the menu edits; a finished drawing saves into it; slots can be cleared or deleted. | Auto (Nov 30). In memory only; see W9. |
| W4 | Swing a slot outside the menu | Pressing J, K or L selects that slot and swings it (an empty slot does nothing; F and the right mouse button only swing in the prototype whip scene with no loadout). The whip extends along the shape at 50 units per second, holds 0.12 s, retracts in 0.1 s, and mirrors with the player's facing. | Auto (Nov 30) and Dev |
| W5 | Damage by position along the whip | The first third deals half the base damage (10), the middle deals the base, the last 0.5 units deal double and only when the whip is fully out. One swing hurts a target at most as much as the highest zone it touched. | Auto (Nov 30) |
| W6 | Whip throw animation | The 6-frame arm throw plays in step with the whip's phases on the ground; the hand follows the fist; in the air the jump, rise and fall frames keep playing. | Unverified (tests written, not run) |
| W7 | Defense from height | A taller shape reduces damage taken or blocks. | **Not built.** The stat is computed (0 to 1, full at 6 units) but unused. |
| W8 | Starting shapes that teach the trade-offs | The player starts with basic shapes in the loadout. | **Not built.** The slots start empty. |
| W9 | Loadout survives quitting the game | Saved shapes load on the next launch. | **Not built.** |

### Player

| ID | Behavior | Counts as working when | Status |
|---|---|---|---|
| P1 | Movement | A/D at 7 units per second; W jumps up to 2.75 units (hold for full height, tap for a hop); short grace times for jumping just after leaving a ledge and just before landing; no sticking to walls. | Auto (Nov 30) and Dev |
| P2 | Camera | Follows with a dead zone and easing, stays inside the level bounds, pixel-perfect at 640x360. | Auto (Nov 30) and Dev |
| P3 | Animation | Idle, run, jump, rise, fall, landing, whip, hurt and death frames play for the right state; the sprite flips with the facing. | Auto for the logic; the art in motion is Dev for the older states and Unverified for hurt and death |
| P4 | Health, hurt and death | A hit costs health and shows the hurt pose for 0.75 s, during which further hits are ignored; dying plays the fall animation, holds the last frame, and stops movement and the whip; the player can be revived. | Unverified (tests written, not run) |
| P5 | Knockback | A hit that costs health flings the player away from the enemy (5 sideways, 3 up) and takes away steering and jumping for 0.3 s. | Unverified |
| P6 | Game over and restart | Dying leads to a restart or a game-over screen. | **Not built.** A dead player just lies there. |
| P7 | Health display | The player can see their health. | **Not built.** |

### Enemies

| ID | Behavior | Counts as working when | Status |
|---|---|---|---|
| E1 | Slime (melee) | Walks left and right, turns at walls, solid objects and platform edges, passes through the player and other enemies; 50 health; 15 contact damage. | Unverified (tests written, not run) |
| E2 | Flying eye | Flies left and right at a fixed height, turns at walls and solid objects; 30 health; 10 contact damage. | Unverified |
| E3 | Taking whip damage | The whip hurts an enemy through its body collider; a non-fatal hit plays the hurt animation while the enemy stands still. | Unverified |
| E4 | Death | The enemy cannot be hit or hurt anything once dead; the slime plays its death animation in place; the eye falls to the ground as it dies; the body is removed 1.5 s after the animation. | Unverified |
| E5 | Touching the player | The player takes the contact damage, is pushed away, and the enemy pauses 0.6 s before resuming. | Unverified |
| E6 | Ranged enemy (dark wizard) | Keeps its distance and fires projectiles the player must avoid or block. | **Not built.** Sprites and animations are imported and a visual-only prefab exists. |
| E7 | Enemy attack animations | Slime and eye play their attack animations when attacking. | **Not built.** The clips are imported but unused; damage is touch-only. |
| E8 | Each enemy type can be beaten with at least two different shapes | The MVP success test in the pitch. | Not tested; needs the enemies placed in a level and play-tested. |

### Level and flow

| ID | Behavior | Counts as working when | Status |
|---|---|---|---|
| L1 | Level 1 | One generated room, about 108 units wide, with a ceiling, brick end walls, a darkened brick back wall, pillar panels and torches, vine garlands, a staircase of ledges 1.8 units apart, and a gold exit door. | Dev ("works fine") |
| L2 | Enemies in Level 1 | The enemy spots hold the real enemies. | **Not done.** They are still stationary test dummies. |
| L3 | Exit | Touching the door ends the level. | Partly: the door shows "LEVEL COMPLETE" and nothing follows. |
| L4 | Linked map and room transitions | Several rooms joined by doors. | **Not built.** |
| L5 | Build and release | A Windows build runs outside the editor and is publicly usable. | **Not built.** Build Settings list only `SampleScene`; no build has been made. |
| L6 | Audio | Whip sound effects and music play. | **Not built.** The files are in the project but no code plays them. |

## Architecture

### Overview

Unity 6000.3.0f1, 2D, URP, Input System, a pixel-perfect camera. Gameplay code is in one runtime assembly (`Assets/Scripts`, `KinkedFury.Runtime`). Editor-only tools that build assets and scenes are in `Assets/Editor`. Reusable rules are plain C# classes with unit tests; MonoBehaviours are thin shells around them.

```
 Input (Keyboard, Mouse)
        |
        v
 PlayerController --velocity--> Rigidbody2D (physics)           WhipDrawingMenu (Tab)
   |   ^ Knockback()                  ^                               |  draws
   |   |                              |                               v
   |   +-- ContactDamage (enemy) -----+                        Stroke pipeline
   |         |  TakeDamage()                                    (resample > simplify > spline)
   v         v                                                         |
 PlayerAnimator <-- IPlayerMotion, ISwingPose, IPlayerStatus           v
   ^                  ^              ^              ^            WhipShape + WhipStats
   |                  |              |              |                  |  saved to
   |            PlayerController  WhipAttack   PlayerHealth            v
   |                                  ^                           WhipLoadout (3 slots)
   |                                  |  swings the selected slot       |
   |                                  +---------------------------------+
   |                                  |
   |                       overlap circles along the whip
   |                                  v
 SpriteClipPlayer <-- Play/Face -- EnemyPatrol / EnemyHealth (IDamageable.TakeHit)
 (clips from a SpriteClipSet)            ^
                                         |
                              Slime and Eye prefabs (Wizard: visual only)
```

### Data and state

| State | Lives in | Notes |
|---|---|---|
| The three saved whip shapes and which is selected | `WhipLoadout`, held by `WhipLoadoutHolder` | Memory only; lost when the game closes. |
| Whip tuning (max length, damage, zones, speeds) | Inspector values on `WhipDrawingTester` and `WhipAttack`; a drawn shape keeps a snapshot of its stats | Changing tuning later never alters a saved whip. |
| Player health, hurt timer, dead flag | `PlayerHealth` | The animator and controller read it through `IPlayerStatus`. |
| Player movement state | `PlayerController` (and its Rigidbody2D) | Exposed to the animator through `IPlayerMotion`. |
| Which animation is showing | `PlayerAnimationLogic` (player); `SpriteClipPlayer` (enemies) | The animator and clip player only display what the logic says. |
| Enemy health, direction, pause | `EnemyHealth`, `EnemyPatrol` | Per enemy instance. |
| Enemy and player animations, health numbers | Prefabs (`Assets/Prefabs/Enemies`), clip assets (`Assets/Data/Enemies`), generated by the menu items | Re-running the menus rebuilds clip assets but never overwrites an existing prefab. |
| Level 1 | `Assets/Scenes/Level1.unity` | **Generated** by `Level1Builder`; change the builder, not the scene, or the next rebuild undoes the change. |

### Interaction loop

1. Input is read every frame (`Update`); physics-affecting changes are applied in `FixedUpdate`.
2. Tab pauses time (`Time.timeScale` 0) and opens the drawing menu; saving a shape writes into `WhipLoadout`.
3. A swing key tells `WhipAttack` to play the selected shape: it extends, holds, retracts, and each frame tests overlap circles along the visible line for anything with `IDamageable`.
4. `EnemyHealth.TakeHit` lowers health, then either plays the hurt clip (the enemy stands still until it ends) or dies.
5. An enemy's `ContactDamage` trigger calls `PlayerHealth.TakeDamage`. If the hit lands, the player is knocked back and the enemy pauses.
6. The player and enemy animators read state each frame and show the right frames.

### Visual and content rules

- Gothic pixel art on a dark purple and black base. The pitch's accent is electric cyan (the whip body and the player's blue); the enemies are green and brown, and have not been tinted to the palette.
- **One pixel size:** 23 pixels per unit for the player, tileset and slime and eye. The pixel-perfect camera is 640x360, so at 1080p each art pixel is exactly 3 screen pixels. The dark wizard is at 40 pixels per unit and breaks this rule on purpose (see `research.md` decision 10).
- Point filtering, no compression and no mipmaps on every sprite sheet. Check the Game view is a fixed 1920x1080 before judging blur.
- Sort order: back wall -5, shadows -4, pillar panels -3, torches and vines -2, solid level pieces -1, the player 0, enemies 1, the whip 5.
- Pivots: feet at the bottom for walkers (the player is 3 px above the cell bottom), the centre for the flier, top centre for the ground and ledges so their top surface sits at the placed position.
- Art that must be tiled is cut as seamless pieces (the brick tile is a 64x32 interior region, not the framed block).

### Structure rules

- **Logic apart from scene:** rules that can be tested without a scene are plain C# (`JumpLogic`, `PlayerAnimationLogic`, `SpriteClipTimeline`, `CameraFollowMath`, the stroke processors, `WhipLoadout`, the stat rules) with EditMode tests. Behaviours that need physics and time have PlayMode tests.
- **Animations are sprite arrays plus plain logic**, not Animator assets. Enemy clips live in a `SpriteClipSet` asset; `SpriteClipPlayer` plays them.
- **Editor tools build the assets and scenes, and are safe to re-run.** `Slice ...` menus overwrite sprite slicing in code (edits made in the Sprite Editor are lost), `Create or Update Level 1` rebuilds the level, and the enemy menu rebuilds clips but leaves existing prefabs alone.
- **Contacts without layers:** `Physics2D.IgnoreCollision` pairs keep enemies from colliding with the player and each other, so no physics layers (a project setting) are used.
- **Interfaces at the seams:** `IPlayerMotion`, `ISwingPose` and `IPlayerStatus` let the animator read the player without depending on the controller; `IDamageable` lets the whip hurt anything.
- New gameplay code goes in the matching `Scripts/` folder (`Controller`, `Whip`, `Enemies`, `Animation`, `Camera`, `Level`); new editor tools in `Editor`; tests mirror them in `Tests/EditMode` and `Tests/PlayMode`.

### Decisions and changes

| Decision | Alternatives | Why |
|---|---|---|
| Stroke chain "Simplify then Spline" | Resample only; spline only; other presets | Developer compared them by feel. The others were removed. |
| Whip damage by zone along the line | Damage falling with length (the pitch's idea) | Simpler to read and tune; the cost of a long whip is aiming. Changes the pitch (see `research.md`). |
| Player animation by plain logic and sprite arrays | Unity Animator controllers | Testable without a scene; no asset wiring. |
| One shared pixel size (23 pixels per unit) | Mixed densities | Crisp, consistent pixels with the pixel-perfect camera. The wizard is the one exception. |
| `Physics2D.IgnoreCollision` instead of physics layers | A "Player" and an "Enemy" layer and a collision matrix | Layers are a project setting, which needs the Developer's approval. |
| One generated Level 1 room | Hand-built scene; a linked map | The builder rebuilds cleanly after art changes. The pitch's linked map is not built. |
| `PlayerHealth` added to drive the hurt and death animations | Wait until enemy attacks exist | The animations needed a trigger. Nothing else uses it yet except enemy contact. |
| Enemy prefabs are created once and then left alone | Rebuild them on every run | Later additions (behaviour, tuning) must survive re-running the menu. |
