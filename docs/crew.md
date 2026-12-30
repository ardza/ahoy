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
