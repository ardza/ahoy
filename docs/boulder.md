# The boulder

Put off on purpose: for a third or fourth island, not the first. Nothing of it is built. These are notes, so the thinking isn't lost.

## The owner's idea

> I want the raft to have durability... an island that you pull up on the raft, and on the top there's a big rock that you and your friend could push. And just thinking you're gonna push it down the hill, and when it keeps rolling down the hill, it ends up hitting your ship.

> And then you're stuck on the island, and you have to build a new raft, and you lost all your supplies. Unless there's a couple maybe that keep washing along the shore for the next few days that you can scavenge.

It is funny through timing and weight, not through words: slow, then far too fast, a few seconds of knowing what will happen, then the crash. Nobody is hurt.

## Four steps, each playable by itself

| | Step | What `Sea/` already has | What is missing |
|---|---|---|---|
| 1 | Raft damage that can be seen and mended | `RaftHull`: twelve boards that crack and go, `NeedsMending`, `Mend`. `Voyage.Jobs`: mending with or without the hammer, Oda twice as fast. `Voyage.Ground`: knocks from reef and surf | In the leg nothing causes damage and nothing shows it. The raft is one model; it needs separate boards, whole and cracked. A field in `LegState`, a held job in `LegAsk`. Things by a gap sliding off (`Raft.GiveUp`, `LetLoose`) |
| 2 | The boulder and the wreck | `IslandShape.Height` and `Normal`, enough to roll a ball on. `LegShore.BeachBy` finds places to bring things ashore | The island itself: its own ground, with a gully that bends to the landing. The roll, the push for one or two, the crash |
| 3 | A new raft from what the island has | Driftwood as things to carry, `Stores.Boards` and `Wood` | Everything else: a place on the beach where it grows piece by piece, lashing, launching |
| 4 | Days passing, and things washing up over them | `SeaClock` (ten-minute day, tide, sun height), `Weather`, `SeaBody` (thirst, hunger, warmth), `Leavings` (what was lost and where it turns up), `VoyageSave` | The leg holds all of it off. Night to look at, shelter and fire ashore, a morning beach worth walking |

Before step 2 there has to be a voyage from one island to the next: the leg knows only one.

## Rules to keep

- Step 2 never ships without step 3.
- Ordinary damage can always be mended with bare hands and driftwood. After the boulder there is always a way off the island, and nothing the captains do can take it away.
- She is hit every time she lies at the landing, because of how the ground runs, never by visible steering. If she isn't there, the boulder goes into the sea. Once in a game.
- Four to six seconds between seeing it coming and the crash. The prompt says only "Push".
- With two, the host decides, and both see the same roll and the same wreck.
- Not all of the cargo comes back, but enough to live on and to build with. The Doc's bag, the hammer and the spyglass are likelier than the rest.
- A new raft grows by hand, a piece at a time, and faster with two. No crafting menu.

## To check outside Unity, over 300 islands

It reaches her every time in the time given; never stops halfway; never goes through the ground. The raft can always be mended or built. Nothing is lost or doubled.

An idea for later, not asked for: the same boulder could be sent somewhere else, to break something open.
