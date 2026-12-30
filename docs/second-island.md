# The second island

A plan. Nothing of it is built.

## Today

There is nowhere to sail on to. Push off and the open water is empty; about 370 m out a current turns the raft round and brings her back. The game only ends from the pause menu. One captain can already paddle off without the other, as far as that current. The raft keeps her wear within a voyage, and nothing outside it is remembered.

## What it is: the ships' graveyard

A long bare spine of grey rock, thin as a wall in places, where other ships ran aground before ours. Four or five hulls lie along it: one on its side, one broken in two, one standing almost upright. From the raft it looks like a row of dead trees. Close to, they are masts.

| | First island | Second |
|---|---|---|
| Shape | Round, one hill, creek, jungle | Long and narrow, cut through by the sea in one place. You see the far end early, and can't get there |
| Mood | Warm, green, loud | Wind, low cloud, gulls that leave when you come. Inside the hulls it is still, and something creaks |
| What it gives | Water, food, firewood, a place to stay | What a raft is made of: sound boards, canvas, rope, iron. Little to eat, only what clings to the rocks |
| Its question | How do we live? | How do we get any further? |

- **The need:** a raft that is more than boards. The best thing here is a spar and canvas: a mast and a sail. After this island the sea gets smaller.
- **Reason to come prepared:** there is no spring. Whoever filled the cask can stay as long as they like. Whoever didn't finds one rain barrel, enough to get by and not to linger. A lantern pays as well: the hulls are dark inside.
- **What it says without a word:** in every wreck the place where the ship's bell hung is empty.
- **Danger:** the tide. It comes up once in a visit and fills the lower hulls; the wet line on the walls shows how high. There is always a way out upwards.

**A visit, 6 to 9 minutes:** land in the lee of the first hull and climb through her, because she lies across the way; the ridge; the gap; the upright ship beyond it, with the spar; and back with something long. A guess until pretend captains have walked it.

## Two things for two

1. **The spar.** Six metres long, up on the ridge. Two take an end each and have to agree at every bend. *Alone:* Oda takes the other end. Without her, roll it over the edge into the sea and tow it round with the raft: longer, and it works.
2. **The gap.** On the near side a yard still hangs from a wreck's tackle. One leans on the bars of the capstan, and it comes down across the gap as a bridge. Let go and it creeps back up. The first one over can drop a rope for the other. *Alone:* jam the capstan with something long and stout, or swim it at low water with empty hands.

This would take the place of "Hold the rope" in `first-leg.md`.

## What we have already

The ship's own parts (hull, deck, cabin, hold, mast) can be broken and turned over into other people's ships. Tested as sums, never seen in Unity: tide, wind and sail (`SeaClock`, `RaftNav`), an island remembered after leaving it (`IslandStay.Memory`), several islands drawn as they come near (`OpenSea`). New: the shape, the hulls, the spar, the capstan, and a grey light.

## Two captains on two islands

It can be done. Drawing is the easy part: each PC only draws land its own captain can see. The work is that **the host has to keep the other island going without standing on it.**

| Where | What takes one island for granted | For two |
|---|---|---|
| `LegPlan` | One seed gives one island, and the ground under the raft is only that island's | A list of islands, each with its own shape and spots |
| `LegState`, `Voyage` | One set of spots, cairns, crabs, crew and fire, beside the raft and the stores | Split: what belongs to the voyage, and what belongs to an island. One of the second for each |
| `LegSea` | Builds one island at the start and sets out its prompts, bushes, fire and crabs once. Some fifteen files ask it for "the island" | They ask for the island they stand on. The parts come and go with it |
| `LegShore`, `ShoreCrew`, `CrabRig`, `LegFire` | One walking map, one Oda ashore, one lot of crabs, one fire | One each, run by the host for whichever island has somebody on it |
| Being hurt, the cargo | Whoever is knocked out wakes on the raft; food and drink aboard are shared | Wake where you are if she is gone; the one ashore lives off what is ashore |
| The line (`SessionLeg`) | The whole state in one message | The voyage as now, and a small message for each island, sent when it changes |

**Cost.** For the PC, little: about half a second of sums for each island, spread over many frames, and the memory of one more. For us, splitting the state is the big piece. It touches nearly everything ashore and all two-player checks, so it comes before the second island has much on it, not after.

**Being found again.** Whoever stays lights a fire: smoke by day, a light by night, seen from the next island. Whoever sails can always come back, because the first island stays where it was.

## Order: each step leaves a game to play

1. **Sail on.** Past the first island another shape stands on the horizon. Both must be aboard; until then the current holds as today. Cargo, stores, wear and needs come along. For now it is one of the small islands we already have. *(medium)*
2. **Split the state** into voyage and islands. Nothing new to see; everything as before. *(large)*
3. **Go back.** The first island is as you left it: fruit picked, hut looted, cairn dug. *(small, after 2)*
4. **The graveyard itself:** ridge, hulls, light, boards and canvas, the rain barrel. Worth the trip already. *(large, mostly models)*
5. **The gap and the spar,** alone and with two. *(medium)*
6. **The mast on the raft.** Sailing, with the numbers tested before. *(medium)*
7. **Two islands at once.** The current lets go with one ashore. Smoke, waking ashore, the host running both. *(large)*

The boulder that hits the raft stays for a third or fourth island.

## For the owner to decide

1. A graveyard of ships as the second island: yes, or something else?
2. No fresh water there except one rain barrel. Good, or too hard?
3. Is a mast and sail the right prize?
4. Should wind and wet make you cold there, or does cold wait until nights are in?
5. If one captain sails off, should the other only be able to wait and be fetched, or be able to build a small raft and follow?
6. If the one ashore gets hurt while alone, do they simply come round after a while, or does the other have to come back for them?
