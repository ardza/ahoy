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
| **Intuitive** | A new player grabs, carries and throws within 15 seconds with no instructions beyond button badges, on either device |
| **Fun** | The player chooses "again" three times in a row without being asked. Every loss feels like their own fault |
| **Immersive** | The tilt, sound, water and crew tell the time without looking at the clock. Nothing on screen that the world could show |
| **Well done** | Every action has anticipation, a sound, a reaction and a settle. Any paused frame looks deliberate |

## Rules for getting there

1. Fix feel before adding content. The raft phase is not joined on until the ship phase passes gate 2.
2. Fewer things, finished. Cut an item rather than ship it half made.
3. Each playtest ends in a short list ranked by how much it hurts, and the worst three are fixed first.
4. Report honestly: what was seen running, what was only checked on paper.

## No slop

The owner: "No cheesy AI slop for designs, systems or even dialogue." The test for anything we add: **could it belong to any other game?** If yes, change it or cut it.

- **Design:** no generic filigree, fake-gold gradients, random runes, scattered glowing particles or symmetrical ornament. Details have a reason: wear where hands go, a repair Oda made, a thing Pip carved. Things are slightly wrong the way handmade things are.
- **Systems:** no bars, levels, currencies, crafting menus, pop-up tips, achievement toasts or meters because games have them. Each system exists because it makes a decision interesting. If the player would not miss it, cut it.
- **Dialogue:** the rules in `story.md` section 6. Silence beats a quip.
- **Sound and music:** a small band in a real room, with mistakes. No epic trailer drums, choir or stock whooshes.
- **Words on screen:** plain and few. No exclamation marks in the interface, no jokes in menus.
