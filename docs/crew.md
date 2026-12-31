# Oda and Doc

Pip works and the owner likes him: he runs to the raft by himself once told. Oda and Doc join him, each saved in a different way.
This overrides older notes on fetching crew. `docs/quality-bar.md` applies in full.

## The choice

- The raft takes **four people**, captains included. Time is the only limit: everyone you find on the ship can be saved.
- Alone, all three crew are on the ship. Playing together, only **two** are, and which one is away changes from run to run.
- You can save any number of them, or nobody. Never forced, never scolded.
- A place is taken the moment someone sets off, not when they arrive. If they are lost on the way it is free again.
- Each one saved scores one, like Pip.
- Nobody dies on screen. When their room fills, whoever is left is simply hidden by water and dark, and gone from then on.

## Where and how

| | Oda | Doc | Pip (as now) |
|---|---|---|---|
| Place | Store, at the pump: x 2.66..3.4, z -5.1..-3.8 | Captain's quarters, by the examination table: x 2.84..3.8, z -11.45..-9.2 | Up the mast |
| Doing | Pumping, steadily, faster as the water rises | Packing instruments into a roll, slowly, tidily | Clinging |
| To save | Hold Grab 1.2 s: the captain takes the handle for two strokes and she lets go | Hold Grab 0.9 s: a hand on his shoulder, turned to the door | Stand below, catch |
| Then | Runs, 5.2 m/s, up the aft stairs to the raft | Walks briskly, 3.3 m/s, out of the door to the raft: fetch him early | Runs |
| Catch | Deepest: the store is swimming depth at 0:46 | Slow, and the cabin door jams at 0:35 | Falls with the mast at 0:42 |
| Cannot be saved after | Water over her chest | Water over his chest | as now |

- They find their own way round open hatches, the loose cannon, the fallen mast and rolling barrels. A barrel that hits one sits them down for a moment.
- If the door jams with Doc inside, he waits behind it and comes on when it opens. Nobody ever gets stuck for good, walks through a wall or slides on their feet.
- They cope with stairs, tilt, wading and swimming the last stretch if they must, and jump to the raft as Pip does. Anyone already on their way at zero gets to finish, as Pip does now.
- With the captain gone and nobody to help, Doc has the jammed door open himself after 7 seconds.
- If the captain leaves without someone who has set off, that person still arrives if the time allows.
- On the raft each has their own seat; four people never overlap each other or the cargo.
- Not in the practice.

## Look

Same family as the captain and Pip: big simple shapes, painted, clear from thirty metres. See `art/target/crew.jpg` for the target.
Oda: broad, solid, sleeves rolled, tools on her, unhurried. Doc: tall, thin, stooped, elderly, neat coat, small spectacles.
No jokes about her size or his age.

Models `Characters/oda` and `Characters/doc`, with textures as Pip's. Clips, 30 fps, in place:

| | Clips |
|---|---|
| Oda | `work` (pumping, loop, both hands on the handle, which follows them: `PumpHandle.cs`), `turn` (lets go and wipes hands, 0.6 s, no loop), `run`, `leap`, `sit`, `cheer`, `down` (sat down hard then up, 1.2 s, no loop), `swim`, `refuse` (short head shake and a nod towards the raft, 1.5 s) |
| Doc | `work` (packing at a table 0.9 m high, loop), `turn`, `run` (a stiff hurried walk that fits 3.3 m/s), `leap`, `sit`, `cheer` (small), `down`, `swim`, `refuse` |

The clip that starts a leap has its take-off at 0.6 s like Pip's.

## Lines

Trigger names are `<trigger>`; speaker folder `oda` or `doc`. Lines show as subtitles until recorded.

| Trigger | Speaker | Lines |
|---|---|---|
| `oda_found` (captain within 5 m, once) | Oda | "Captain. Here. Take the handle." |
| `oda_go` | Oda | "It'll hold a minute. Go." / "Good. I'm away." |
| `doc_found` (within 5 m, once) | Doc | "Captain. One moment, I'm nearly packed." / "My bag's below, by the beds. If you're passing." |
| `doc_go` | Doc | "Yes. Yes, all right. I'm going." |
| `rescued` | Oda | "Who tied this?" |
| `rescued` | Doc | "Is anybody hurt? Let me see." |

## What they bring after the ship

Asked for by the owner. Each is good at something ashore and on the raft, and has one item that makes them better. Nobody is required: without them it is slower or takes another way.

- **Oda**, ashore: moves heavy things with you (built, see Oda ashore). On the raft, proposed: mends twice as fast.
- **Doc**: healing (agreed in outline). With his bag he may bring someone back; that waits until there are ways to get hurt.
- **Pip**, proposed: climbs palms and rocks, sees islands and weather sooner.

**Recipes they already know.** Two each. While they are with you, theirs are in the recipe book. Made once, a recipe is yours for good, with or without them. Which ones, proposed:

| Who | Knows |
|---|---|
| Oda | Float under the raft (barrel, rope); tarred patch (tar, sailcloth) |
| Doc | Stew (pot, fish, limes); rain catcher (sailcloth, barrel) |
| Pip | Mast light (chandelier, rope); blanket sail (blanket, oar) |

The shark lure, the glowing trap and the fire harpoon belong to nobody: they are for players to find out.

## Oda ashore

The switch is `LegMore.Crew` in `OpenSea`, for one captain and for two. The code is in `Assets/Scripts/Sea/Ashore`.

- When the raft lies still on the sand she steps off and sits beside it, trying the lashings. Further than about 15 m from the raft she comes along, loosely, and starts out early when a captain comes near something heavy.
- A captain takes hold of a heavy thing with the ordinary Grab, and she takes the other end. Together they go at three quarters of a run instead of less than half. The thing stays in the captain's hands all the time, so nothing about who has it changes. If there is no room for her she lets go, goes round, and takes it again.
- If somebody stands and waits with it and she gets no nearer for eight seconds, she shrugs, puts her hands on her hips and stays like that. As soon as they move two metres, or there is room, she tries again.
- With two captains, whoever took hold first gets her until it's down.
- Pushing off, or paddling while the raft is aground, calls her. She answers at once and runs, and the raft waits for her, nine seconds at most. If she is further away than that she swims after it.
- Holding something and standing beside her, Grab says "Hand to Oda". Everything else worth having in reach comes first. She takes three small things or one big one, never a heavy one: those stay for the two of you. To have it back: Grab again with a free hand.
- She waits three and a half seconds for more, or goes at once when her arms are full. She walks to the raft, puts the things down one by one, packed as everything else is, and comes back to whoever gave them to her. With a big thing she is slower than two carrying together.
- If there is no way to the raft she stands there with it, shrugs, and tries again every five seconds. Called back meanwhile, she brings it: it is on the raft when she sits down.
- What she carries is the thing itself, on both PCs, and `Lashed` in the world as a crab's loot is: in nobody's hands and out of everyone's reach. The host decides about every hand-over. `LegMate` has the numbers.
- Nobody needs her: without her everything can still be carried, only more slowly.

For whoever builds Pip or Doc ashore: a class beside `OdaAshore` with its own `Busy`, one line in `ShoreCrew`, and their lines. Stepping off, coming along, the way round things, getting back aboard, showing them and the other PC are there already.

Clips: `take` (0.4 s, both arms out and in to the chest; plays once, and its end is standing with full arms), `carry` (walking forward with something in her arms, a loop made for 3.2 m/s, `CrewBody.CarrySpeed`). `haul` (walking backwards with the far end, a loop made for 2.2 m/s; `CrewGrip` puts her hands to the thing itself) and `giveup` (plays once and holds).

## Dancing after the escape

The switch is `AtStart` in `Assets/Scripts/Ship/CrewDance.cs`.

- On the page with Again and Set sail, whoever was saved gets up, turns to be seen and does one of the two dances. Each picks for themselves, by the run's numbers, so both PCs show the same without anything being sent.
- The first begins 1.6 s after the page opens, the next 0.8 s later, always on a beat. The dances were made at 120 and 87.5 beats a minute. If all do the same one it goes at its own pace; if not, both go at 102, so that everybody is in time.
- They look for room by their seat, clear of cargo, captains and one another (`DanceRules.Places`). On a full raft they all dance smaller, so that more of them fit. Whoever still has no room, or no clip, cheers as before. The page's camera looks a little higher meanwhile, so that no head is behind the number.
- If a captain went down with the ship, nobody dances or cheers. They sit.
- Set sail and Again end it at once, behind the dark between the two.

Clips: `emote_jig` and `emote_smooth` in each of the three models, loops, starting on a beat. If the number of beats changes, change `Beats` and `Tempo` in `DanceRules`.

## Captains' clips: a leak, reviving a friend, waking alone, making

All in `captain.fbx`, 30 frames a second, all for the whole body (the `Full` layer: face, hat and legs are in them). Made in `tools/art/characters/revive.py`. After building the captain again, run `keepold.py old.fbx new.fbx out.fbx`: the coat in `ride` and `slide` comes out differently on another processor, and this keeps every clip that was there as it was. "L" is the one lying down, "F" the friend.

| Clip | Who | Frames | Seconds | Loop | What, and when |
|---|---|---|---|---|---|
| `pee_start` | F | 18 | 0.6 | no | From `idle`: feet apart, hands in front. Stream may start at 16 |
| `pee` | F | 120 | 4.0 | yes | Looks up at 30 to 58, glances right at 72, left at 92. May be left at any frame |
| `pee_end` | F | 36 | 1.2 | no | Stream stops at 4. Shakes at 8, 12 and 16, shrugs at 25, ends in `idle` |
| `collapse` | L | 36 | 1.2 | no | From `idle`: knees give at 5, sits down hard at 16, back lands at 25, head at 27. The hat leaves his head at 17, lands at 26 and rolls to its place. Ends on frame 0 of `knocked_out` |
| `collapse_hard` | L | 30 | 1.0 | no | After `fall`, a fall from high up. Frame 0 is the moment the boots touch: folds up by 4, on his back at 9, one bounce at 12, lies still from 22. The hat flies off at once and lands at 15. Ends on frame 0 of `knocked_out` |
| `knocked_out` | L | 120 | 4.0 | yes | On his back, one breath in 4 s, hat beside him. Not called `down`, because the crew have a `down` that plays once |
| `wake_wet` | L | 78 | 2.6 | no | Splutters and turns away to 27, sees who it is at 38, wipes his face 49 to 60, hand up at 70 |
| `shake_slap` | F | 150 | 5.0 | no | Steps up, kneels astride, shakes 34 to 58, slaps at 71 and 82, back on her spot at 114 |
| `wake_dry` | L | 150 | 5.0 | no | Together with `shake_slap`, same frame. Eyes open at 103, rubs his cheek 115 to 131, hand up at 143 |
| `pull_up` | F | 96 | 3.2 | no | Hat picked up at 9, hands meet at 25, hat handed over at 61, ends in `idle` |
| `pulled_up` | L | 96 | 3.2 | no | Together with `pull_up`, same frame. On his feet at 46, takes the hat at 61, on his head at 80, ends in `idle` |
| `wake_alone` | L | 168 | 5.6 | no | Rolls over to 29, coughs at 32, 38 and 46, feels about from 53, has the hat at 75, stands at 114, hat on at 133, ends in `idle` |
| `make` | any | 96 | 3.2 | yes | Standing, both hands at something in front of the belly, drawn tight at 5 |
| `make_low` | any | 96 | 3.2 | yes | The same on both knees, hands about 0.2 m up and 0.5 m ahead |

**Holding and breaking off**

- With a drink: `pee_start`, `pee` for as long as wanted, and from there `wake_wet` for L. `pee_end` starts at frame 24 of `wake_wet`, so the stream stops at 28.
- Without: `shake_slap` and `wake_dry` start together.
- The button is held until L holds up his hand: frame 70 of `wake_wet`, 143 of `wake_dry`. Let go before that and it is off: F fades to `idle`, L to `knocked_out`.
- After it `wake_wet` or `wake_dry` plays to its end and `pulled_up` with `pull_up` follows by itself. If F is still in `pee_end`, start the pull when L's clip ends and fade over.
- From frame 56 of the pull (hands apart, L on his own feet) either of them may move and end it. Fade to the ordinary clip over about 0.2 s; the hat goes back onto L's head in that fade.

**Where the two stand.** Everything is measured from L's own transform. It is the spot where he will stand again, and he doesn't move from it in any of these clips. He lies *behind* it: hips 0.42 m, head 0.9 m back, feet at the spot.

- F stands on L's forward line, 0.36 m in front of him, and faces him (turned 180 degrees), no sideways offset. Bring her there before the clip starts.
- The clips are in place, so the code must move F along that line. The feet and hands only fit with these distances (metres in front of L; straight lines between them are close enough):

`pull_up`, by frame:

| 0 to 8 | 12 | 16 | 20 | 24 to 32 | 36 | 40 | 44 | 48 | 52 | 56 | 60 | 64 | 68 | 72 to 96 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 0.36 | 0.37 | 0.45 | 0.55 | 0.60 | 0.61 | 0.65 | 0.71 | 0.79 | 0.85 | 0.91 | 0.98 | 1.07 | 1.16 | 1.20 |

`shake_slap`, by frame (minus is behind his spot, over him):

| 0 to 5 | 10 | 15 | 20 | 25 to 90 | 95 | 100 | 105 | 110 to 150 |
|---|---|---|---|---|---|---|---|---|
| 0.36 | 0.25 | 0.01 | -0.22 | -0.33 | -0.23 | -0.01 | 0.22 | 0.36 |

- The hands: F's left takes L's right, frames 25 to 48. F's right hands the hat to L's left.
- They need flat, free ground from 1.2 m behind the spot to 1.7 m in front, and about 1.2 m on L's left for the hat. On two PCs, run both clips from the same start time.

**The hat** is the `hat` bone of L's own model in every one of these clips, on the ground and in F's hand too: no second hat, nothing to attach or hide. It lies 0.74 m to L's left and 0.20 m in front of his spot. That is why the distances above matter: F's hand goes to where L's hat bone is. F's own hat stays on her head.

**The stream** starts 0.58 m up and 0.29 m in front of F, between her hands, going forwards and a little up. In the preview it is in the air for 0.3 s and ends on L's face; nothing of it is in the model.

**Going down.** `collapse` and `collapse_hard` end on exactly the pose `knocked_out` begins with, cloth, hair and hat included, so `knocked_out` can start on the next frame with no fade. Fade into `collapse` over about 0.15 s from whatever he was doing; into `collapse_hard` over no more than 0.05 s, on the frame he touches the ground. He falls backwards and stays on his spot, so he needs 1.2 m of ground behind him. Neither may be stopped halfway.

**The right eyelids.** Until now nobody's right eye quite shut, the captain's, Pip's, Oda's or Doc's: the lids turned about the wrong axis. Put right in every clip of all four; in the clips that were there before, only the keys of `lid_up_R` and `lid_lo_R` are new. Before (above) and after: `art/previews/captain_eyelid.png`, `crew_eyelid.png`.

Previews, rendered from the rig on a plain background: `art/previews/revive_pee.mp4`, `wake_alone.mp4`, `make.mp4`, `revive_slap.mp4`, `collapse.mp4`. The right eye before (above) and after: `art/previews/captain_eyelid.png`.

## Pip, sad on the raft

In `pip.fbx`, whole body, 30 frames a second, made in `tools/art/characters/sad.py`. For when his pillow is in a leak. Sitting on the same spot as `sit`; no sound or words in them.

| Clip | Frames | Seconds | Loop | What, and when |
|---|---|---|---|---|
| `sad_start` | 24 | 0.8 | no | From `sit`, frame 0: pulls his knees up and puts his arms round them |
| `sad` | 120 | 4.0 | yes | Looks back over his right shoulder and down at the leak from 30 to 70, sniffs once at 84 to 90. For a sniffing sound: 84 |
| `sad_end` | 24 | 0.8 | no | Lets go of his knees, ends on `sit`, frame 0 |
| `sad_left_start`, `sad_left`, `sad_left_end` | 24, 120, 24 | 0.8, 4.0, 0.8 | as above | The mirror image, same frames, but over his left shoulder and not turned so far. The hands are crossed the other way, so don't mix the two sets |

- Which one to play, and how far his eyes are then off the leak sideways. Measured in the front, back and captain's place (`RaftRules.CrewSeat` 0, 1 and 2) for the four places of `RaftState.LeakAt`:

| Seat | (0.50, 0.72) | (0.78, -0.71) | (-0.95, -0.71) | (-0.95, 0.72) |
|---|---|---|---|---|
| 0 | `sad`, 6 degrees | `sad`, 88 | `sad`, 45 | `sad`, 10 |
| 1 | `sad_left`, 3 | `sad`, 31 | `sad`, 3 | `sad_left`, 23 |
| 2 | `sad_left`, 17 | `sad`, 50 | `sad`, 18 | `sad`, 19 |

- From seat 0 the leak at (0.78, -0.71) is beside him on his right, and neither clip looks there.
- Leave `sad` at its end or near its beginning (frames 96 to 120 or 0 to 14), when he looks ahead. At any other frame fade over 0.3 s.
- `sad_start` and `sad_left_start` begin in the pose of `sit`, frame 0, but his hair is up to 2 cm off: fade over 0.15 s.

Previews: `art/previews/pip_sad.mp4` and `pip_sad_left.mp4`, with a plain white shape for the pillow.
