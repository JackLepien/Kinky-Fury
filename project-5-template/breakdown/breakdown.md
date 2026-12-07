# Project Breakdown

<!-- DRAFT. Everything below comes from brief.md, pitch.md, research.md, plan.md and handoff.md.
     Items in [BRACKETS] are things only the Developer can supply or confirm. Nothing has been invented to fill them.
     research.md, plan.md and handoff.md were themselves drafted by the Agent and not yet reviewed by the Developer, so check every claim. -->

[LOGO: no logo file exists in the repository yet. The pitch describes a coiled chain-whip line in electric cyan on dark purple/black.]

# Kinked Fury

Jack Lepien
AET 330T AI Explorations, Fall 2026
December 7, 2026

Repository: https://github.com/JackLepien/Kinky-Fury

[HERO IMAGE: add a screenshot of the project at its best]

## Overview

*Kinked Fury* is a 2D, room-based action platformer in the style of Castlevania's *Symphony of the Night* and *Aria of Sorrow*. Its central idea is a chain-whip that is not bound by real-world physics. The player draws a whip shape (right angles, spirals, loops) in a menu, saves it to one of three slots, and swings it in combat with a single button. It is aimed at hobbyist gamers, especially fans of Castlevania-style platformers. The idea comes from the whip combat in Netflix's *Castlevania* anime, where the hero bends his whip into whatever shape the moment needs. The Developer had the idea a few years ago and lacked the technical skill and time to build it; AI assistance made it feasible.

**Current state, stated plainly:** the whip system, player and one level are playable, and two of the three planned enemy types work. The linked map, ranged enemy, starting shapes, save data, game flow, audio and a public build are not finished (see Testing and results).

## Goals

**Experience goals (from the pitch):** players should feel smart for finding a creative, effective shape and excited to use it; they should notice how geometry changes play; and the mechanic should be tutorialized with a loadout of basic starting shapes.

**Technical goals (from the pitch):** let the player freely draw a whip with a hard length limit; derive stats from the shape; save a loadout of 2 to 3 shapes and execute one per button press with reliable collision; provide starting shapes that teach the trade-offs. The pitch's MVP was to defeat 2 to 3 enemy types (melee, flying, ranged) in a room, each beatable with at least two different shapes.

**How the goals changed after the pitch** (recorded in `research.md`):
- Damage no longer falls with whip length, and longer shapes do not have smaller hitboxes. Damage now depends only on where along the whip a hit lands (see Key decisions).
- "Taller shapes are more defensive": a defense value is computed from height, but nothing in combat uses it yet.
- A linked map of rooms became one long room.
- Starting shapes, tutorialization and loadout save data were not built.

## Starting point and tech stack

Started from scratch; no previous or open-source project code was reused (pitch).

- **Unity 6000.3.0f1 / C#, 2D, URP 17.3, Input System 1.16.** The Developer has about five years of Unity use, mostly 2D (pitch).
- **Windows desktop target** rather than WebGL, because of past WebGL resolution and resizing problems (pitch). [No build has been produced yet.]
- **Art:** the pitch planned mostly AI-generated art, with Photoshop and Aseprite for cleanup. In practice the player, enemy and level art come from itch.io packs; AI was used for the whip-throw animation frames only, plus one tile set that was rejected. [Name the AI tool(s) used; this is not recorded anywhere.]
- **Python tools** (Pillow, numpy, psd-tools, scipy) were used to prepare art; nothing from them ships in the game.
- **AI Agent:** [name the Agent(s) and how you used them; not recorded in the documents]. Session transcripts are saved in `transcripts/`.

## Design

**Art style.** Gothic pixel art in the vein of Castlevania, on a dark purple/black base with electric cyan as the accent (pitch). The whip is a chain-whip rather than leather. [Whether the final game actually uses the cyan accent is not recorded. The enemy palette has not been tinted to the scheme; that is an open decision.]

**Keeping the visuals consistent.** All art shares one pixel scale: 23 pixels per unit, Point filtering, no compression, and a pixel-perfect camera at a 640x360 reference. At 1080p that gives exactly 3 screen pixels per art pixel and a view of about 27.8 x 15.7 units. The player is about 43 px tall, roughly 2 units, matching the 2-unit collider. During development a bug was found where the player sheets were left at 30 pixels per unit because of a wrong meta key; it was fixed. One known exception remains: the wizard is imported at 40 pixels per unit (about 2.4 units tall) because at 23 he would be twice the player's height, so his pixels are about 1.7 times finer than everything else. [Nobody has seen him in the game yet.]

**Interaction design.** A/D move, W jumps (hold for height), Tab opens the whip drawing menu, J/K/L swing the shape in that slot. In the menu the player draws from an anchor ring, presses J/K/L to choose the slot to save into, and closes with Esc or Tab.

[SCREENSHOTS: drawing menu, a drawn shape and its whip in play, Level 1, the slime and eye. Add captions.]

## How the system works

The core loop is: draw a shape, save it to a slot, swing it in a level, damage enemies.

```mermaid
flowchart LR
    A[Drawn stroke] --> B[Stroke pipeline: resample, simplify, smooth]
    B --> C[WhipShape]
    C --> D[WhipStats: derived values]
    C --> E[WhipLoadout: 3 slots, memory only]
    E --> F[Whip playback]
    F --> G[Damage zones]
    G --> H[EnemyHealth]
    I[ContactDamage on enemies] --> J[PlayerHealth]
```
[Simplified from the file layout and `research.md`. Check the arrows against the code before publishing, and redraw or add a second diagram if you prefer.]

**Main parts (from `handoff.md`):**
- **Stroke pipeline** (`Scripts/Whip/Stroke/`): turns a freehand line into a smooth, collidable path. Steps are resampling, Ramer-Douglas-Peucker simplification and Catmull-Rom smoothing. There is a hard length cap.
- **Stats, loadout, playback, drawing menu** (`Scripts/Whip/`, `Menu/`): stats are derived from the shape; the loadout holds three shapes in memory; playback animates the swing, with sweep and retract easing.
- **Damage zones:** base damage 10; the first third of the whip (the root) deals half; the last 0.5 units (the tip) deal double, and only when the whip is fully extended; thickness is fixed at 0.25 radius; a target takes the highest zone it touches once per swing.
- **Player** (`Scripts/Controller/`): controller, jump rules, animation logic and animator, `PlayerHealth`, knockback.
- **Enemies** (`Scripts/Enemies/`, `Scripts/Animation/`): `EnemyPatrol`, `EnemyHealth`, `ContactDamage`, and a generic sprite clip player shared by all enemies. Enemies avoid colliding with the player and each other using runtime `Physics2D.IgnoreCollision` pairs rather than new physics layers, to avoid a project-settings change.
- **Level 1 is generated:** `Level1Builder.cs` builds the scene, so the level is changed by editing the builder, not the scene. Editor menu tools slice the art sheets and set up enemy prefabs.

**Keeping it lean.** New enemies are meant to reuse the shared sprite player, health, patrol and contact-damage components instead of special cases. [No simplification reviews have been done; `plan.md` lists candidates. If you run one before submitting, report what you removed here.]

## Process and key decisions

**Timeline (from the commit log, per `plan.md`).** Pitch and first commit by Nov 1. Nov 8-9: stroke pipeline, whip playback and test scene, easing and cleanup. Nov 9-30: no commits recorded. Nov 30: character controller, drawing menu, loadout, damage zones, camera, first character art and tests. Dec 6-7: Spearwoman art, whip-throw animation, Level 1, enemy sprites, slime and eye behaviour, player hurt and death. [If work happened Nov 9-30 that is not in the commits, say so in your own words.]

**Key decisions** (all from `research.md`; keep the three to five you want to tell):

1. **Stroke processing: "Simplify then Spline."** Several smoothing presets were compared in the editor and the Developer chose by feel. The other presets were removed. Extreme inputs (tight spiral, right-angle zigzag, jagged line, zero-length stroke, single point, stroke past the length cap) are covered by `StrokePipelineTests`.
2. **Damage by position, not by shape size.** The first damage model was replaced by damage zones on Nov 30. The cost of a long whip is now aiming (the tip is a fixed length), not reduced damage. This departs from the pitch.
3. **Replacing AI-generated player art.** The AI-generated player frames were irregular and inconsistent, which was the pitch's named "AI art consistency" risk. The Developer replaced them with the Spearwoman PSD frames. Two AI-made brick and archway images were also analysed (about 20,000 to 30,000 colours, over a million semi-transparent pixels, no consistent pixel grid, bricks about 5 times too large) and rejected and deleted.
4. **One room instead of a linked map.** The Developer chose a single large room, which cut room transitions and the map, the largest gap against the pitch.
5. **A whip-throw animation from AI, then edited.** A 6-frame AI output was measured (clean 8x pixel grid, 24 palette colours, no semi-transparency) and used after scripted edits: frame 1 redrawn, hips following the lean, trailing hair added.

**Redirecting or correcting an Agent:** [REQUIRED BY THE BRIEF, AND NOT DOCUMENTED. Write a moment you caught or corrected an Agent. The only correction in the records is the Agent correcting itself (it first said the whip-throw body did not move, then measured the lean and corrected that). Use that only if it is true to say so, or use a moment from your own memory or the transcripts.]

**Scope changes and cuts** (see also Goals): player, enemy and level art from itch.io packs rather than AI; one room instead of a map; damage model changed; ranged enemy behaviour, loadout save data, starting shapes and the Windows build not done.

## Testing and results

**Automated tests.** 18 test files (7 EditMode, 11 PlayMode). The last recorded full run was Nov 30, with 42 PlayMode tests passing; one order-dependent failure was found and fixed that day. **Everything written after Nov 30 has never been run**, including tests for hurt and death states, sprite clips, enemy patrol, enemy combat and player health. They were written without compiling Unity, so compile errors or wrong assumptions are possible. [Run them before submitting and report the real results here.]

**Hands-on checks by the Developer** (as recorded): the player idle and run import and Spearwoman animations "looked good"; Level 1 "works fine" after the first build and after the ceiling, walls and underground fix; the vines, shadows and back wall "looked good"; enemy knockback and the enemy pause "looked good". Enemy health, damage, knockback and hurt-time numbers are placeholders and have not been tuned.

**Peer review.** None is recorded. [If the Nov 30 peer review happened, add what people did and said (without names), what you changed and how you checked it. If it did not happen, say so.]

**Against the goals:**

| Goal | Status |
|---|---|
| Draw a freeform whip with a length limit | Done (Nov 8-9, tested with extreme inputs) |
| Derive stats from the shape | Partly. Stats are computed and damage zones are used; the defense stat is computed but unused |
| Loadout of 2-3 shapes, one per button press | Done in memory (3 slots, J/K/L); not saved to disk |
| Starting shapes that teach trade-offs | Not done; slots start empty |
| Melee enemy | Slime patrols, takes whip damage, hurts the player and dies [unverified in play since Dec 7] |
| Flying enemy | Eye does the same [unverified since Dec 7] |
| Ranged enemy | Art and animations only; no behaviour |
| Each enemy beatable with two different shapes | Not tested |
| Linked map, room transitions | Not built |
| Public Windows build | Not built; Build Settings list only `SampleScene` |
| Health display, game over, restart, win screen, audio | Not built (audio files are in the project but no code plays them) |
| Level 1 still uses test dummy boxes at the enemy spots | Real enemy prefabs not yet placed in the level |

**Stretch goals:** boss fight, larger map, traversal and puzzles were all not started.

## Reflection

[Write this yourself. The records do not say what you learned or would change. Facts you may want to build on: the pitch's two named risks (AI art consistency, the drawing pipeline) played out differently, with the pipeline validated first as planned and the art source changed; the Nov 9-30 gap and the one-day Nov 30 push; and the Dec 6-7 sessions where Unity could not be run, which left a large amount of unverified work.]

## Credits and sources

Licence status is stated as found. "Not recorded" means it must be checked against the source page before public release. `CREDITS.txt` lists authors but not which file is from whom.

| Item | Source | Licence |
|---|---|---|
| Whip sounds and music loop | Universfield via Pixabay | Not recorded |
| Player sprites (Spearwoman PSD and sheets cut from it) | Dreamir, itch.io | Not recorded |
| Whip-throw frames | AI image tool [tool not recorded], edited by script | Not recorded |
| Level art: dungeon tileset, backgrounds, HUD kit | Blueberry Assets, SastiPriyan, EmmaJaunt, itch.io | Not recorded; which author made which file is not recorded; whether any were AI-generated is not recorded |
| Wizard enemy | LuizMelo, itch.io | CC0 (per its `License.txt`) |
| Slime and flying eye | LuizMelo, itch.io | No licence file; confirm on the source page |
| Necromancer VFX (not yet used) | Frostwindz, itch.io | Not recorded |
| Unity 6000.3.0f1, URP, Input System, Test Framework, 2D packages, TextMeshPro | Unity Technologies | Unity licence |
| Python art tools: Pillow, numpy, psd-tools, scipy | PyPI | Open source (HPND, BSD, MIT) |
| AI Agent(s) | [name them] | [n/a or terms] |
