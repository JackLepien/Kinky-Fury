# Research

> EDITING DIRECTIVE: DEVELOPER AND AGENT EDIT THIS FILE COLLABORATIVELY. THE DEVELOPER MUST REVIEW AND APPROVE ITS CONTENT.

Purpose: Keep the evidence, decisions, and current scope that guide the build.

## Working agreement

Developer: Direct the inquiry toward what the next decision needs, judge sources and options, make the consequential decisions, and keep this file current.

Agent: Read the project documents and inspect the project. Help investigate, compare options, and test assumptions quickly. Verify sources directly.

When you begin this step, start a fresh chat so its transcript stays clean. For example:

`Read the project documents and help me research what I need for the next build decision.`

## Inquiry and decisions

Last updated 2026-12-07 (drafted by the Agent from the commit log, the session transcripts and measurements taken in them; **the Developer has not yet reviewed it**). Each row says what kind of support the decision has. "Measured" means the Agent checked the file or code directly; "Developer's call" means the Developer chose by feel or preference, which is a legitimate basis but is not independent evidence; "Assumption" means nothing has confirmed it yet. The full reasoning is in `transcripts/`.

| # | Question | What was done | Evidence | Decision |
|---|---|---|---|---|
| 1 | How should a freehand line become a smooth, collidable whip? | Built a swappable stroke pipeline (resample, Ramer-Douglas-Peucker simplify, Catmull-Rom smooth) and compared presets in the editor (Nov 8-9). | Developer's call, by feel; extreme-input tests (tight spiral, right-angle zigzag, jagged line, zero-length stroke, single point, stroke past the length cap) in `StrokePipelineTests`. | "Simplify then Spline". The other presets were removed; the processors stay as tested building blocks. |
| 2 | How should a shape's geometry set damage? | Replaced the first damage model with damage zones (Nov 30). | Measured in code and covered by `WhipDamageZoneTests` and `WhipDamageInPlayTests`: base damage 10; the first third of the whip deals half (root); the last 0.5 units deal double (tip) and only once the whip is fully extended; thickness is fixed (0.25 radius); a target takes the highest zone it touches once per swing. | Damage depends only on where along the whip a hit lands. The cost of a long whip is aiming, since the tip is a fixed length. **Deviation from the pitch:** the pitch said damage falls as length grows and longer shapes have smaller hitboxes; the built model does not do that. |
| 3 | Does shape height still give defense? | Height maps to a 0-1 defense stat (full at 6 units). | Measured: the stat is computed but nothing in combat uses it. | Open. The pitch's "taller shapes are more defensive" is not delivered yet (see `handoff.md`). |
| 4 | What pixel scale should all art share? | Measured the player sheets and the dungeon tileset. | Measured: the player is about 43 px tall, which at 23 pixels per unit is about 2 units, matching the 2-unit collider. The tileset shares the 23-unit scale. A 640x360 pixel-perfect reference at 1080p gives exactly 3 screen pixels per art pixel and a view of about 27.8 x 15.7 units. | 23 pixels per unit everywhere, Point filtering, no compression, pixel-perfect camera at 640x360. During the session a bug was found where the player sheets had been left at 30 pixels per unit (wrong meta key); it was fixed. |
| 5 | Is the AI-generated player art good enough? | Compared it with a hand-made sprite sheet (PSD). | Developer's call: the AI-generated frames were irregular and inconsistent (the "AI art consistency" risk named in the pitch). | Replaced with the Spearwoman PSD frames: idle, run, jump/rise/fall/landing, hurt and death. The pitch's risk happened and was handled by switching source. |
| 6 | Can AI make the whip-throw animation? | Wrote a prompt for another AI tool, then checked its 6-frame output. | Measured: a clean 8x pixel grid, 24 palette colours, no semi-transparency, feet on one row in every frame. The Agent first overstated that the body did not move, then measured the lean and corrected itself. | Used, after scripted edits (`Tools/build_whip_throw_sheet.py`): redrew frame 1, made the hips follow the lean, added trailing hair. The AI tool used is **not recorded**; add it under sources. |
| 7 | Do the ChatGPT-generated brick and archway images fit the game? | Analysed the two PNGs against the project tileset. | Measured: about 20,000 to 30,000 colours, over a million semi-transparent pixels, no consistent pixel grid, bricks about 5 times larger than ours, warmer palette. | Rejected and deleted by the Developer. AI output without a real pixel grid cannot be used with Point filtering. |
| 8 | What should Level 1 be? | Developer chose one large room; the Agent measured the tileset pieces and derived the layout. | Measured: the staircase of ledges is 1.8 units apart, inside the 2.75-unit jump; the floor is about 108 units wide. Developer ran the builder and reported it works. | One generated room (`Level1Builder`) with platforms, whip-shape targets, enemy spots and an exit. **Deviation from the pitch:** a linked map of rooms is not built. |
| 9 | How should enemies be kept from colliding with the player and each other without a new physics layer? | Used `Physics2D.IgnoreCollision` pairs at runtime instead of layers. | Design choice to avoid a project-settings change (the project rules require asking first); covered by `EnemyPatrolTests`. | Keep it; the rule only knows the player and `EnemyPatrol`, so new enemy types (the wizard) must be added to it. |
| 10 | Is the wizard's art the right size? | Measured the frames. | Measured: the wizard is 94 px tall in a 250 px frame; at 23 pixels per unit he would be about 4 units tall, twice the player. | Set to 40 pixels per unit (about 2.4 units tall). This makes his pixels about 1.7 times finer than everything else. **Assumption:** this looks acceptable; nobody has seen it in the game. |
| 11 | How hard should enemies be to kill? | Set health against the whip's base damage. | Assumption: with base damage 10, the slime (50 health) takes 5 middle-of-the-whip hits and the eye (30) takes 3. Contact damage is 15 and 10 against 100 player health. These are placeholders. | Tune after play-testing. |

Open assumptions that nothing has checked: all enemy art faces right (confirmed only for the wizard's attack effect); the eye's flat landing collider offset (0, -0.9) puts the corpse on the floor; the 0.75-second hurt time and knockback (5 sideways, 3 up, 0.3 s lock) feel right.

## Scope

### Stretch goals

In priority order, from the approved pitch. None has been started, and none is likely before the Dec 7 deadline; the recommendation is to formally cut all four.

1. Boss fight: not started.
2. Larger map: not started (even the basic linked map of rooms is not built).
3. Traversal mechanics (whip for movement): not started.
4. Puzzles (whip for spatial problems): not started.

### Scope changes

The pitch is approved and is not edited; deviations are recorded here.

| Change | Why | Effect |
|---|---|---|
| Player, enemy and level art come from itch.io packs instead of mostly AI-generated images | AI-generated player art was inconsistent (decision 5), and the packs share a pixel scale | AI is used for the whip-throw animation only (and one rejected tile set). The pitch's AI art risk was real. |
| One long room instead of a linked map of rooms | Developer's choice during level design | Room transitions and the map are not built; this is the largest gap against the pitch (see `handoff.md`). |
| Damage model changed to zones (decision 2) | Developer's iteration on the whip feel | "Longer shapes have smaller hitboxes" and "damage falls with length" are not in the game. |
| Ranged enemy: art and animations imported, behaviour not built | Time | The MVP's third enemy type is not playable. |
| Loadout save data and starting shapes: not built | Time | The loadout lives in memory only; the player starts with empty slots, so the tutorialization goal is not met. |
| Windows build: not yet made | Not reached | The Build Settings list only `SampleScene`. |

## Sources and credits

External code, libraries, assets and data. Licence status is stated as found: "not recorded" means nothing in the repository or the notes records it, and it must be checked against the source page before release. `CREDITS.txt` lists the authors but not which file comes from whom.

| Item | Source | Licence or terms | Status |
|---|---|---|---|
| Whip sound effects (`Assets/Sounds/FX`) and music loop (`Assets/Sounds/Music`) | Universfield via Pixabay, https://unil.ink/universfield | Not recorded (Pixabay's content licence to be confirmed) | Credited in `CREDITS.txt`. Not yet used in the game (no audio code). |
| Player sprites (`Art/Player/Spearwoman-Sheet_NOSPEAR.psd` and the sheets cut from it) | Dreamir via itch.io, https://itch.io/profile/dreamir | Not recorded | Credited. The Developer's edits (the whip-throw frames and the cut sheets) are derivative. |
| Whip-throw frames (`ArtSource/spearwoman_whip_throw_8x_transparent.png`) | Generated by an AI image tool, then edited by script | AI tool and its terms not recorded | **Gap.** Record the tool and confirm its terms permit public release (the pitch requires this). |
| Level art: dungeon tileset, backgrounds, HUD kit (`Art/Environment`, `Art/BG`, `Art/UI`) | Blueberry Assets, SastiPriyan and EmmaJaunt via itch.io | Not recorded | Credited by author only. Which file is from which author, and which, if any, were AI-generated, is not recorded. Several file names (for example "Moonlit Gothic Ruins in the Mist", "Gothic Pixel HUD UI Kit") should be checked. |
| Enemy sprites (`Art/Enemies`) | LuizMelo via itch.io, https://luizmelo.itch.io/ | The Evil Wizard 2 pack is CC0 (its `License.txt`). The slime and flying eye folders have no licence file. | Credited. Confirm the slime and eye terms on the source page. |
| Necromancer VFX (`Art/VFX`) | Frostwindz via itch.io, https://frostwindz.itch.io/ | Not recorded | Credited. Not used yet. |
| Unity 6000.3.0f1, URP 17.3, Input System 1.16, Test Framework 1.6, 2D packages, TextMeshPro | Unity Technologies | Unity licence for the editor and packages | Standard. The Unity AI Assistant package was added on Nov 30 but is an editor tool only. |
| Python tools (`Kinked Fury/Tools`): Pillow, numpy, psd-tools, scipy | PyPI | Open source (HPND, BSD, MIT) | Used only to prepare art; nothing from them ships in the game. |
