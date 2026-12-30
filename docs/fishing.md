# Fishing

A plan, not built yet. Every number is a first guess, to be changed after playing it.

## In short

You stand at the raft's edge, on the beach or on the rocks with a pole. You cast, a fish comes to look, it bites, you strike, and then you fight it until it is in your hands. There are no meters on the screen. You see and feel how it goes by the rod, the line, the sound and the rumble.

## One fish, step by step

| Step | What you do | How long |
|---|---|---|
| Cast | Hold Use to draw back, let go to cast. Longer goes further: 4 to 14 m | 1-2 s |
| Wait | The float bobs. Now and then a shape comes to look, and may leave again | 8-25 s |
| Nibble | The float twitches. Striking now scares the fish away | 1-4 s |
| Bite | The float goes under, with a sound and a rumble. Press Use | 0.7 s to do it |
| Fight | Hold Use to pull, let go to give line. Lean the rod left or right against its run | 6-60 s |
| Landed | The captain holds it up, then has it in the hands | 2 s |

- The water has to be at least 0.6 m deep where the float lands. On land the float just lies there, and you wind in.
- Use with no bite winds the line in. Jump, Drop or walking off also ends it.
- Same buttons as now: Use is R on the keyboard and Triangle or Y on the pad. Leaning is A and D, or the left stick.

## The fight

The fish runs for 1.5 to 4 s, then rests for 1 to 3 s. Give line while it runs and pull while it rests. Leaning against its run tires it twice as fast.

| | Too slack | Right | Too tight |
|---|---|---|---|
| Rod | Straight | Bent, nodding | Bent double, shaking |
| Line | Hangs | Straight | Straight, trembling |
| Sound | None | The reel clicks | Creaking, higher and higher |
| Pad | Still | Soft pulses | Strong shaking |
| If it lasts | After 2 s the hook shakes out | - | After 1 s the line parts |

You lose the fish, never the pole or the hooks.

## Three fish

| | Silver | Red snapper | Tunny |
|---|---|---|---|
| Where | Within 25 m of the shore | Deeper water, by rocks, under the raft | Open sea, deeper than 3 m |
| Shape in the water | Small, quick, three to five together | Broad, slow, alone | Long and dark, passes by fast |
| Pull | Short tugs | Dives straight down | Long, hard runs |
| Fight | 6-10 s | 15-25 s | 40-60 s |
| How often | Common | Now and then | Every second or third voyage |

The tunny tows the raft, at up to 0.8 m a second. Alone you can land it if you tire it right out. With two it is easier: one holds the rod, the other takes it at the edge with Grab, within 1.5 m, or from further off with the harpoon.

## Eating it

A fish is a thing like any other. You can carry it, stow it, drop it, or eat it with Use. For comparison, a hardtack biscuit gives 0.7 and a fruit about 0.2.

| | Raw | Cooked |
|---|---|---|
| Silver | 0.2 | 0.7 |
| Red snapper | 0.4 | 1.4, in two helpings |
| Tunny | 0.7, in two helpings | 2.8, in four helpings |

Cooking takes 8 s by the fire with the fish in hand. Fishing gives more than fruit, but costs time and attention.

## Where the pole comes from

My choice: you make it on the island from two things.

- **A long branch.** Two or three lie under the trees.
- **Hooks and line.** A new small thing among the ship's cargo, on deck, that fits in a pocket. If it is left behind, it always washes up on the first island.

So a good haul lets you fish as soon as you have a branch, and nobody is ever shut out of fishing. I would not put a finished pole on the ship: making the first one is a good reason to look round the island.

Another way, if fishing should also work on the first crossing: the oar with hooks and line makes a poor pole that only reaches 5 m.

With a pole in the hands, holding Use casts and does not raise the spyglass. Putting the pole down gives the glass back.

The new ship thing has to have a place on the ship and room when the raft is packed with everything aboard.

## The shark

The shark belongs to docs/shark.md. Fishing only needs two things from it, still to be agreed:

- A fish on the line within 15 m of the raft brings its next visit sooner.
- While it is at the raft, Use strikes at it, even with a pole in the hands. A line that is out is dropped and the fish gets away.

## One and two players

- Both see the same shapes in the same places. The host decides who gets the bite.
- The fight runs on the PC of whoever holds the rod, so a slow line never costs a fish.
- The friend sees the rod bend, the line and the float.
- The host makes the fish when it is landed, so there is never one too many.
- This adds about 6 bytes for each captain, numbers for up to eight fish, and a new protocol version. Both players then need the new build.

## What has to be made

Nobody has been asked yet.

| What | Who |
|---|---|
| Models: pole, long branch, hooks and line, float, three fish, each raw and cooked | Item and island artists |
| Moves: cast, wait, strike, pull and give line, hold up the catch | Animator |
| Sounds: cast, float landing, nibble, bite, reel, creaking line, line parting, fish flapping, sizzling | Sound |
| Pictures for the raft inventory: pole, branch, hooks and line, fish | Inventory |
| Bites, fight, line, rod bend, eating, cooking, two players | Me |
| How the shark reacts | Shark |

## Order of building

1. The beach and the silver fish only, with plain stand-in shapes. Then somebody plays it, and we go on only if it is fun.
2. The raft's edge, the red snapper, eating raw and cooking.
3. The tunny, towing, and landing it together.

It stays behind its own switch until each step is whole.

## Not known yet

- **Whether the fight feels good.** Only playing it can tell.
- **Whether the shapes can be seen through our water.** I would try this first, because the wait depends on it. If not, rings and shadows on the surface have to do.
- **Whether 0.7 s for the strike is fair.** It may need to be longer for new players.

## To decide

1. Is the pole made on the island, as above, or should one also be found on the ship?
2. Should the oar work as a poor pole on the first crossing?
3. Are three fish enough to begin with?
