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

- **Oda**, ashore: moves heavy things with you (agreed, being built). On the raft, proposed: mends twice as fast.
- **Doc**: healing (agreed in outline). With his bag he may bring someone back; that waits until there are ways to get hurt.
- **Pip**, proposed: climbs palms and rocks, sees islands and weather sooner.

**Recipes they already know.** Two each. While they are with you, theirs are in the recipe book. Made once, a recipe is yours for good, with or without them. Which ones, proposed:

| Who | Knows |
|---|---|
| Oda | Float under the raft (barrel, rope); tarred patch (tar, sailcloth) |
| Doc | Stew (pot, fish, limes); rain catcher (sailcloth, barrel) |
| Pip | Mast light (chandelier, rope); blanket sail (blanket, oar) |

The shark lure, the glowing trap and the fire harpoon belong to nobody: they are for players to find out.
