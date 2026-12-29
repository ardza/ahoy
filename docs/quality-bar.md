# Quality bar

The owner's words: "I want it to be a great game... very fun, smooth, intuitive, immersive, and well done." Working is not the same as done. A section is done when it passes every line that applies to it.

## Gate 1: before it reaches the owner (checked here)

- Compiles with zero errors; logic tests pass; no leftover stand-ins, placeholder text or debug views in the normal path.
- **Reviewed by someone who did not build it**, hunting for bugs, soft-locks, places the player can get stuck, and restarts that leave anything behind.
- **Sections agree with each other:** sizes, sound names, animation names, timings and who plays what, checked by reading both sides.
- **Art is looked at, not just exported:** each model seen from the game camera's distance and close up, beside `art/target/`. Anything that looks cheap goes back.
- No per-frame garbage in normal play, and a stated frame budget for 60 fps at 1080p on a mid-range PC.

## Gate 2: played in Unity (only the owner's PC can show this)

| Quality | Pass when |
|---|---|
| **Smooth** | Holds 60 fps through the mast fall. Input answers on the next frame. No camera jitter, clipping, popping or foot sliding. Restart under 1 s |
| **Intuitive** | A new player grabs, carries and throws within 15 seconds from the short opening and button hints alone, on either device. Nobody has to look anything up |
| **Fun** | The player chooses "again" three times in a row without being asked. Every loss feels like their own fault |
| **Immersive** | The tilt, sound, water and crew tell the time without looking at the clock. The screen stays uncluttered |
| **Well done** | Every action has anticipation, a sound, a reaction and a settle. Any paused frame looks deliberate |

## Rules for getting there

1. Fix feel before adding content. The raft phase is not joined on until the ship phase passes gate 2.
2. Fewer things, finished. Cut an item rather than ship it half made.
3. Each playtest ends in a short list ranked by how much it hurts, and the worst three are fixed first.
4. Report honestly: what was seen running, what was only checked on paper.

## No slop, and easy to pick up

The owner: "No cheesy AI slop for designs, systems or even dialogue." Also: features that exist in other games are fine, but this is not a copy of any of them, and players should not need hours to work out how to play.

- **Borrow freely:** familiar controls, familiar systems, how good games do water, chests, barrels, sailing and survival. If players already know how something works, that is a plus.
- **Never copy:** other games' or films' characters, famous designs, logos, music, or their actual art files. Everything we ship is made by us or openly licensed.
- **Design:** nothing generic for its own sake: no fake-gold swirls, random runes or scattered glowing bits. Wear and repairs have a reason.
- **Systems:** use what helps the player. Simple, readable help is welcome when it earns its place: a small icon when hunger or thirst gets low, a clear outline where a piece can be built. Skip clutter: rows of permanent bars, menus inside menus, levels and currencies.
- **Dialogue:** the rules in `story.md` section 6.
- **Sound and music:** a small band in a real room. No trailer drums, choir or stock whooshes.
- **Words on screen:** plain, short and few.

### Teaching the player

1. **First run starts gently.** Before the clock, the captain is on deck and is shown three things by doing them: move, grab something, throw it to the raft. About 20-30 seconds, skippable, never shown again unless asked for. Then the ship is hit and the sixty seconds start.
2. **One short hint, once, when it first matters:** the button and two or three words ("Hold to aim", "Grab the rail"). It goes once the player has done it. If they struggle, it comes back.
3. **Teach the controls, not the game.** Hints cover buttons only. The more you play, the more you learn: which items are worth it, combinations, crew secrets, what the Bell does, the clever way into a wreck and the best routes are all left to discover. A held item shows its name, not advice. The world gives fair clues, and the basic way to do anything is easy to see, so nobody is stuck, just not told everything.
4. **Controls page** in the pause menu, for both devices. Hints can be switched off or reset.
5. **The first raft day teaches one job at a time,** with room to breathe before the first real threat.
