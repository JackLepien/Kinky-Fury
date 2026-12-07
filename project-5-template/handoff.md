# Handoff: everything left to do

*Kinked Fury*, a 2D room-based action platformer with a player-drawn chain-whip. Written 2026-12-07 for the Developer and for any Agent that picks the project up. It states what exists, how to run it, and, mainly, **everything that is not done**, in priority order. Companion documents: `spec.md` (what it should do and how it is built), `plan.md` (map, checkpoints, test record), `research.md` (decisions, scope changes, sources).

## 1. Snapshot

- **Branch:** `main`, pushed to GitHub (`JackLepien/Kinky-Fury`). Last code commit `9a653d7` (Dec 7).
- **Engine:** Unity 6000.3.0f1, URP 17.3, Input System 1.16, 2D packages. Windows desktop target.
- **Playable:** Level 1 (one long room) with the player, the whip drawing menu, a 3-slot loadout, a slime and an eye that patrol, take whip damage, hurt the player and die. The wizard has art and animations only.
- **Not verified:** the Agent could not run Unity in the Dec 6-7 sessions (the Nov 30 session could and ran the tests). Everything written since Nov 30, including tests, has not been run. Treat "written" as different from "working" throughout.

## 2. How to run it

Open `Kinked Fury/` in Unity Hub with 6000.3.0f1. Do not run Unity in batch mode while the editor has the project open.

Menu items (**Kinked Fury** menu), in this order after pulling new work:

1. **Slice Dungeon Tileset**: cuts the level tileset (also run by the level builder).
2. **Slice Player Sprite Sheets**: cuts the idle, run, air, whip, hurt and death sheets.
3. **Set Up Enemy Sprites**: cuts the enemy sheets, writes the clip assets, creates the Slime, Eye and Wizard prefabs if missing, then sets up movement, health and hitboxes. Re-running never overwrites a prefab that exists.
4. **Create or Update Level 1**: rebuilds `Assets/Scenes/Level1.unity` from `Level1Builder.cs`. The level is generated, so change the builder, not the scene.
5. Window > General > Test Runner > EditMode and PlayMode > Run All.

Controls: A/D move, W jump (hold for height), **Tab** opens the whip drawing menu (draw from the anchor ring; J/K/L pick the slot to save into; Esc or Tab closes), **J/K/L** swing that slot's shape. Game view: keep it at a fixed 1920x1080 (a Free Aspect Game view looks blurry).

Test the enemies in the player's Inspector: **PlayerHealth** has right-click test buttons (take 25 damage, die, revive).

## 3. What is done (short)

Whip pipeline (draw, smooth, derive stats, loadout, playback, damage zones), player controller, camera, all player animations (idle, run, jump, rise, fall, landing, whip throw, hurt, death), Level 1 art and layout, enemy sprite import and the generic clip player, slime and eye behaviour (patrol, health, hurt, death, contact damage, knockback and pause), `PlayerHealth`. Details and status of each are in `spec.md`.

## 4. Everything left to do

### A. Required by the brief for the Dec 7 snapshot

| Item | Detail |
|---|---|
| `breakdown/breakdown.pdf` | `breakdown/breakdown.md` is still the empty template. The **Developer writes it** in their own voice (the Agent may help organise and draft diagrams); needs a logo, hero image, screenshots, at least one architecture diagram, three to five key decisions including a moment the Developer corrected an Agent, testing and results, credits. Export to PDF and check every page. About 4 to 8 pages. |
| `debrief.md` | The brief says to add the provided `debrief.md` and complete it. **No `debrief.md` is in the repository.** Get the provided file from the course materials. |
| Logo and visual branding | The brief requires a catchy title, a logo and visual branding. The title is chosen; **no logo file exists in the repository.** The pitch describes a coiled chain-whip line in electric cyan on dark purple and black. |
| A public, usable build | "Publicly usable online or in person." Build a Windows standalone, then run it outside the editor. Build Settings currently list only `SampleScene`: add `Level1` (and any menu or end scene). **Changing Build Settings or project settings needs the Developer's approval.** Decide how it will be shared (a download link or in person). |
| Final snapshot steps | Save any unsaved transcripts, regenerate `commit-log.txt`, commit and push, then on GitHub choose the branch, Code, Download ZIP, and submit it. The "Push Everything" command in `Kinked Fury/AGENTS.md` does the first three. |
| Documents reviewed | `spec.md`, `plan.md` and `research.md` were drafted by the Agent on Dec 7 and **have not been reviewed or approved by the Developer**. Correct them, especially the test record in `plan.md`. |
| Sources and licences | See section 6. Several are not recorded. The brief asks the Developer to verify sources and usage terms and credit everything. |
| Peer-review evidence | The brief's Nov 30 peer review is not recorded anywhere. If it happened, record what people did and said (non-identifying) in `plan.md`, the revisions, and how they were checked. |
| Simplification reviews | Due at the end of Phases 3, 4 and 5; none recorded. Candidates are listed in `plan.md`. |

`pitch.md` must not be edited after the Studio director approves it, so it was left alone; deviations from it are recorded in `research.md` under scope changes.

### B. Gameplay still missing against the pitch's MVP

The pitch's MVP is: draw a shape, save it, and defeat 2 to 3 enemy types (melee, flying, ranged) in a room, each beatable with at least two different shapes.

1. **Put the real enemies in Level 1.** `Level1Builder.BuildWhipChallenges` still builds `TestDummy` boxes at the melee spot (33, 1.5), the flying spot (47, 5.5) and the ranged spot (77, 5.1), plus a ground target at (65.5, 1.5). Instantiate the Slime and Eye prefabs there (the builder can place prefabs), and decide what the ledge cluster is now for after the Tall wall was removed.
2. **Ranged enemy (dark wizard) behaviour.** The `Wizard` prefab only plays idle. Needs: patrol or hold position, keeping distance, a projectile (attack1 and attack2 clips exist; the `Art/VFX/Necro_VFX` frames could be the projectile), health, hurt, death, contact damage, and an entry in `EnemyPatrol`'s ignore rule. Decide how the player can avoid or block the projectile.
3. **Enemy attacks.** The slime and eye attack clips (slime 19 frames, eye 8) are imported and unused; damage is touch only. Decide whether they attack at all or only touch.
4. **Defense.** The pitch says taller shapes are more defensive. `WhipStats.Defense` (0 to 1, full at 6 units of height) is computed but nothing uses it, and the player has no block. Decide what defense does (block a projectile, reduce contact damage, a shield while swinging) and build it, or cut it.
5. **Starting shapes and tutorialization.** The three slots start empty. Needs a set of basic shapes that show the trade-offs, and a short way to learn them. `WhipLoadout` and the drawing menu exist; no starting content does.
6. **Loadout save data.** `WhipLoadout` is memory only (its own comment says disk saving is a later step). Needs serialization of `WhipShape` points and the selected slot to disk, loaded on start.
7. **Each enemy beatable with two different shapes.** Not tested; needs play-testing once 1 and 2 are done. Tune health and damage (placeholders: slime 50 health and 15 contact damage; eye 30 and 10; player 100; whip base damage 10, tip 20, root 5).
8. **Game flow.** No health display (the `Art/UI/Gothic Pixel HUD UI Kit.png` sheet is unsliced and unused), no game over or restart after death (a dead player just lies there; `PlayerHealth.Revive` exists), no loading of the next level or a win screen at the exit (`LevelExit` only shows "LEVEL COMPLETE"), no title or pause screen beyond the drawing menu.
9. **Audio.** `Assets/Sounds/FX` (three whip sounds) and `Assets/Sounds/Music` (one loop) are in the project, but no code plays any audio. Hook up whip swings, hits, hurt and death, and the music.
10. **Linked map and room transitions.** Not built. The pitch's map of linked rooms is the largest gap. Either build at least two rooms with a door between them, or cut it formally (record the cut in `research.md`, and change the exit to an end screen).
11. **Polish.** Balance, bug fixing, an enemy hit flash (the sheets already contain white frames), enemy death effects, the player's whip hit feedback.

### C. Verification debt (nothing here has been run)

- Run the menus and tests in section 2 and record the results in `plan.md`. Expect some compile errors or failing tests, since all of the following were written without running Unity: `SpriteClip*` (3 scripts, 2 test files), `EnemyPatrol`, `EnemyHealth`, `ContactDamage`, `PlayerHealth`, the Knockback code in `PlayerController`, the hurt and death states in `PlayerAnimationLogic` and `PlayerAnimator`, the editor tools `EnemySpriteSheets`, `EnemyMovementSetup` and the changes to `PlayerSpriteSheets`, `Level1Builder` and `ControllerTestSceneMenu`.
- Watch in Play mode: the player hurt and death animation, the knockback, the slime turning at walls and platform edges, the eye's fall and landing, enemy pause after a hit, the vines, the back wall shading.
- Assumptions to check by eye: enemy art faces right (flip `ArtFacesRight` in `EnemySpriteSheets.cs` per enemy if not); the wizard at 40 pixels per unit looks right next to the rest; the eye's death collider (offset 0, -0.9) lands the corpse on the floor; the slime's collider (1.8 x 0.75) and the eye's (1.4 x 1.0) match the art; hurt time (0.75 s), knockback (5, 3, 0.3 s) and enemy pause (0.6 s) feel right.
- `Level1.unity` was generated before the player health and new frames existed. Re-run **Create or Update Level 1** so the player gets the hurt and death frames and a `PlayerHealth` component. The same applies to `ControllerTest.unity` through **Create or Update Controller Test Scene**.

### D. Decisions only the Developer can make

1. Linked map: build it, or cut it? (Largest scope question.)
2. Defense: what does it do, or is it cut?
3. How do the slime and eye attack, or do they only touch?
4. Does the wizard keep the 40 pixels per unit exception, or is his art redrawn or rescaled?
5. Stretch goals (boss, larger map, traversal, puzzles): the Agent recommends cutting all four.
6. How the game is shared publicly (link or in person), and whether to add a title screen.
7. Whether the enemy palette should be tinted to the dark purple and cyan scheme.

### E. Stretch goals (all unstarted, in the pitch's priority order)

Boss fight, larger map, traversal mechanics, puzzles.

## 5. Where things are

| What | Where |
|---|---|
| Project documents, transcripts, `commit-log.txt`, `CREDITS.txt` | `project-5-template/` |
| Unity project | `Kinked Fury/` |
| Whip: stroke processors, stats, loadout, playback, drawing menu | `Assets/Scripts/Whip/` (and `Stroke/`, `Menu/`) |
| Player: controller, jump rules, animation logic and animator, health, interfaces | `Assets/Scripts/Controller/` |
| Enemies: patrol, health, contact damage | `Assets/Scripts/Enemies/` |
| Sprite clip playback (enemies) | `Assets/Scripts/Animation/` |
| Camera, level exit and torch flipbook | `Assets/Scripts/Camera/`, `Assets/Scripts/Level/` |
| Editor tools (slicing, level builder, enemy setup, test-scene menus) | `Assets/Editor/` |
| Tests | `Assets/Tests/EditMode/`, `Assets/Tests/PlayMode/` |
| Scenes | `Assets/Scenes/` (`Level1` is generated; `ControllerTest` is the test scene; `SampleScene` is the only one in Build Settings) |
| Enemy prefabs and clip assets | `Assets/Prefabs/Enemies/`, `Assets/Data/Enemies/` |
| Art | `Assets/Art/` (`Player`, `Enemies`, `Environment`, `BG`, `UI`, `VFX`) and `ArtSource/` (outside `Assets`) |
| Art tooling | `Tools/export_player_sheets.py` (re-cuts player sheets from the PSD; pass sheet names to cut only some), `Tools/build_whip_throw_sheet.py` |

## 6. Credits and licences still to settle

`CREDITS.txt` lists authors but not which file is from whom. Full table in `research.md`. To do:

- Confirm the licence terms for: the Pixabay audio, the Dreamir PSD, the Blueberry Assets, SastiPriyan and EmmaJaunt art, the LuizMelo slime and flying eye (the wizard pack is CC0), and the Frostwindz VFX.
- Record which AI image tool produced the whip-throw frames and whether its terms allow public release (the pitch requires this), and whether any level art or the HUD kit was AI-generated.
- Add credits for any item that is still missing.

## 7. Working notes for the next Agent

- Read `Kinked Fury/AGENTS.md` and `project-5-template/AGENTS.md` first. The Developer wants to be addressed as "My Lord" or "Master", with no groveling or apologizing. Never commit or push without approval; "Push Everything" means update the log, save a transcript, commit all changes, and push. Ask before major changes, project-settings changes (including layers and Build Settings) and deleting files. Keep answers brief.
- The shell tool rejects long here-documents (it fails with "unexpected EOF"); write files with the file tools, or write a script file and run it.
- `Slice` menus overwrite slicing in code, so Sprite Editor changes are lost; change the tables in `DungeonTileset.cs`, `PlayerSpriteSheets.cs` or `EnemySpriteSheets.cs` instead. Unity writes the `.meta` files; keep each asset with its `.meta`.
- A shared rule is better than a special case: new enemies should reuse `SpriteClipPlayer`, `EnemyHealth`, `EnemyPatrol` (or a new behaviour beside it) and `ContactDamage`, and be added to the collision-ignore rule.
- The Agent may not be able to run Unity (the Dec 6-7 sessions could not). Ask the Developer to run things and report, and say plainly which checks are unrun.
