# Plan

> EDITING DIRECTIVE: DEVELOPER AND AGENT EDIT THIS FILE COLLABORATIVELY. THE DEVELOPER MUST REVIEW AND APPROVE ITS CONTENT.

Purpose: Track the five-week map, the next build checkpoints, testing, and simplification reviews.

## Working agreement

Developer: Choose priorities, plan only the next few checkpoints in detail, test results directly, and keep the map current.

Agent: Read the project documents and inspect the project. Where practical, keep each checkpoint small enough to run and judge. Do not expand scope or mark the Developer's verification complete.

When you begin this step, start a fresh chat so its transcript stays clean. For example:

`Read the project documents, inspect the project, and help me complete the next checkpoint.`

## Five-week map

Last updated 2026-12-07 (the day of the final snapshot). Drafted by the Agent from the commit log; **the Developer has not yet reviewed it.** Dates are from the commits.

| Phase | Pitch plan | What actually happened | State |
|---|---|---|---|
| 1. Oct 26 - Nov 2 | Ideate and pitch | Pitch written; initial commit Nov 1. | Done |
| 2. Nov 2 - 9 | Whip prototype (the riskiest function) | Stroke pipeline, whip playback and test scene (Nov 8); sweep and retract easing and preset cleanup (Nov 9). | Done. The drawing-to-whip pipeline was validated first, as planned. |
| 3. Nov 9 - 16 | Revise, expand, build, test | No commits between Nov 9 and Nov 30. | Gap: no recorded work. |
| 4. Nov 16 - 30 | Revise, expand, build, test; end with a version for peer review | Nov 30 (all in one day): character controller, drawing menu, loadout, damage zones, camera, first character art, tests. | The mechanics were built; **no peer-review version is recorded.** |
| 5. Nov 30 - Dec 7 | Finish and showcase | Dec 6-7: Spearwoman art, whip-throw animation, Level 1, three enemies' sprites, two enemy behaviours, player hurt and death. | Art and enemies advanced; polish, release and documents not done. |

Against the pitch's own map:

| Pitch week | Planned | Delivered |
|---|---|---|
| Weeks 1-2: whip prototype | Drawing, length limit, playback, stats, single-button attack, extreme-drawing tests, early art | All done. Early AI art was tested and replaced (see `research.md`). |
| Week 3: combat and enemies | Movement, loadout, starting shapes, three enemy types with animations and AI | Movement and loadout done. **Starting shapes not done.** Slime and eye have animations, patrol, health and contact damage; the wizard has animations only. |
| Week 4: map and rooms | Linked map, room transitions, save data, tilesets and backgrounds, tutorialization | Tileset and backgrounds used in one room. **Linked map, transitions, save data and tutorialization not done.** |
| Week 5: polish and release | Balance, bugs, playtesting, art cleanup, public Windows build | **Not started.** |

The pitch's scope rule (cut stretch goals first) applies: the four stretch goals are cut in practice. Whether to cut the linked map as well is the main open decision (see `handoff.md`).

## Checkpoints

The next results, in the suggested order. Each is small enough to run and judge, and is tested against the acceptance checks in `spec.md`. Test each, including what already worked, before moving on, and commit working checkpoints. The full backlog is in `handoff.md`.

| # | Result | How to test it | Spec checks |
|---|---|---|---|
| 1 | Everything written since Nov 30 is run once in Unity: slice and set-up menus, then all EditMode and PlayMode tests | Run **Slice Dungeon Tileset**, **Slice Player Sprite Sheets**, **Set Up Enemy Sprites**, **Create or Update Level 1**, then Window > General > Test Runner > Run All in both tabs. Record failures here. | All **Unverified** rows |
| 2 | Real enemies in Level 1 in place of the test dummies | Play the level: a slime and an eye patrol, the whip hurts them, they die, touching them hurts and pushes the player | E1 to E5, L2 |
| 3 | The dark wizard's behaviour and projectile | The wizard keeps its distance and fires; the projectile hurts and is avoidable; each enemy type can be beaten with two different shapes | E6, E8 |
| 4 | Starting shapes in the loadout and a short tutorial of the trade-offs | A new player has shapes in all three slots and learns what height, length and tip do | W8 |
| 5 | Game flow: health display, game over and restart, exit to a win screen | Die and restart; reach the door and see the end | P6, P7, L3 |
| 6 | Windows build and audio | Build, run outside the editor, hear the whip and music | L5, L6 |

## Testing and evidence

What has been tested, and what has not. The Developer should correct this record.

**Automated tests** (18 test files: 7 EditMode, 11 PlayMode):
- Last recorded full run: Nov 30, 42 PlayMode tests passing (`transcripts/2026-11-30_17-42_...`). One order-dependent test failure was found and fixed that day.
- **Written since and never run**, to the Agent's knowledge: whip-pose tests in `PlayerAnimationLogicTests` and `PlayerAnimatorTests`; hurt and death tests in the same files; `SpriteClipTimelineTests`; `SpriteClipPlayerTests`; `EnemyPatrolTests`; `EnemyCombatTests`; `PlayerHealthTests`. They were written without compiling or running Unity, so compile errors and wrong assumptions in them are possible.

**Hands-on checks reported by the Developer** (interpretation separate from what was said):
- Said "Looks good" to the player sprite import (idle and run) and the Spearwoman animations.
- Said Level 1 "works fine" after the first build and "this all works so far" after the ceiling, walls and underground fix.
- Said "looks good" to the vines, shadows and back wall.
- Said "looks good" to enemy knockback and the enemy pause. (This is from the Developer's reply before the push, so it counts as a hands-on check; the numbers themselves have not been tuned.)

**Peer testing:** none recorded. The pitch called for a version ready for peer review on Nov 30; nothing in the repository records one. If peer testing happened, add what people did and said here, without names, then the revisions made and how they were checked.

**Known unchecked assumptions:** the enemy art all faces right; the wizard at 40 pixels per unit looks acceptable; the flier's landing collider puts its corpse on the floor; enemy health and damage numbers are playable.

## Simplification reviews

Not yet done for Phases 3, 4 or 5. They are due at the end of each phase, and the project is now at the end of Phase 5. The Agent should run one, the Developer should decide what to change, and the result goes in this section.

Candidates the Agent has noticed (not decisions):

- `ControllerTestSceneMenu` and `WhipTestSetupMenu` both set up test scenes; the whip test scene may be obsolete now that `Level1` exists.
- `TestDummy` is still used for the enemy spots in `Level1Builder`; it will be replaceable once real enemies are placed.
- `pillars_b` is still sliced from the tileset but unused.
- The `Wizard` prefab and `wizard_clips` exist but nothing uses them yet.
- `EnemyPatrol` only recognises the player and other `EnemyPatrol` objects when ignoring collisions; a general rule (a marker component or a shared interface) will be needed before more enemy types are added.
- `EnemyMovementSetup` now also sets up health and hitboxes, and its name no longer describes it.
- The wizard uses a different pixel scale from everything else, which is a standing exception to the visual rules.
- `Defense` is computed from shape height but unused.
- The player's `Hand` offsets, the whip frame offsets and the enemy collider sizes were measured by hand from the art; they will need re-measuring if the art changes.
