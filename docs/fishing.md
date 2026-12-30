# Fishing

Built for one and for two captains, behind `Fishing.AtStart` in `Player/Fishing.cs`, which is off: finding hooks and a branch, making the pole, cast, wait, bite, fight, a fish in the hands, and eating it raw. Not built: cooking, which needs the fire, and the tunny towing the raft or being landed together. The nine clips play once all of them are in `captain.fbx`; until then the arms are moved in code. Until there are models the pole, line, float and fish are plain shapes made in code. `Fishing.Bare` lets empty hands fish without a pole, for trying out the fight. Tests: `tools/tests/fish` for the rules, `PaddleTests fish` for the captain alone, `DuoTests fish 0 4` for two PCs, `NetTests` for the messages. Every number is a first guess, to be changed after playing it.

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
- From the raft the float stays where it fell until the line is taut, a metre further than the cast. Then it comes along as the raft drifts.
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
| How often | Common | Now and then | About four voyages in ten |

The tunny tows the raft, at up to 0.8 m a second. Alone you can land it if you tire it right out. With two it is easier: one holds the rod, the other takes it at the edge with Grab, within 1.5 m, or from further off with the harpoon.

## Eating it

A fish is a thing like any other. You can carry it, stow it, drop it, or eat it with Use. For comparison, a hardtack biscuit gives 0.7 and a fruit about 0.2.

| | Raw | Cooked |
|---|---|---|
| Silver | 0.2 | 0.7 |
| Red snapper | 0.4 | 1.4, in two helpings |
| Tunny | 0.7, in two helpings | 2.8, in four helpings |

The rule is the one in docs/island-life.md under "Raw or cooked": raw works at once and fills you a little, cooked fills you a lot more. Left on the fire too long it burns, and is worth no more than raw. Cooking takes about 8 s on the stones by the fire. Fishing gives more than fruit, but costs time and attention.

## Where the pole comes from

You make it on the island from two things.

- **A long branch.** Three lie under different trees, the nearest within about 12 m of the landing.
- **Hooks and line.** A new small thing among the ship's cargo, on deck, that fits in a pocket. If it is left behind, it always washes up on the first island, within about 5 m of the landing. The old hut at the cove may hold a rusty set too (docs/island-life.md).

There is no finished pole on the ship, and the oar doesn't serve as one: the pole should be worth making. So there is no fishing on the first crossing.

With a pole in the hands, holding Use casts and does not raise the spyglass. Putting the pole down gives the glass back.

The new ship thing has to have a place on the ship and room when the raft is packed with everything aboard.

## The shark

The shark belongs to docs/shark.md. Fishing needs two things from it, and both are built:

- A fish on the line within 15 m of the raft brings its next visit sooner, by one second for each second it fights. Never within 12 s, and never a visit that was not coming anyway.
- While it is at the raft, Use strikes at it, even with a pole in the hands. A line that is out is dropped and the fish gets away.

## One and two players

- Both see the same shapes in the same places. The host decides who gets the bite.
- The fight runs on the PC of whoever holds the rod, so a slow line never costs a fish.
- The friend sees the rod bend, the line and the float.
- The host makes the fish when it is landed, so there is never one too many.
- It adds 7 bytes to a captain's state, and only while a pole is in use. It came with protocol version 7, so both players need the new build.

## How it is kept and told

**Things.** The numbers after the driftwood and the old things are hooks and line, three branches, the pole and six fish: three silver, two snapper, one tunny (`ItemCatalog.Tackle`). There is room for 62 things (`World.MostThings`). The whole world goes in two messages, and the guest uses them only when both are there.

- When a kind has all its fish about already, the one that has lain longest on the ground goes. If they are all on the raft, the oldest becomes the raft's food. If they are all in hands, the new one does.
- What is left of a fish, and whether it is cooked, is in `LegState.Catch`. `Voyage.Cook(number)` is there for the fire to call.

**Asks from a captain**, each once and sent until it is heard (`SessionFish`, `FishBook`, `LegAngling`)

| Ask | Carries | The host then |
|---|---|---|
| Float is out | where on the chart, which cast | says which fish will bite, or none, and a seed |
| Line is in | which cast | frees the fish for others |
| Landed | which cast | makes the fish in that captain's hands, once for each cast |

There is a tunny on about four voyages in ten, on one hook at a time and landed once. A friend who leaves with a line out frees the fish.

**What the friend sees** (`FishSight`): the pole, how far it bends, the line, the float and the fish on it, drawn by the same `FishShow`.

## What has to be made

The artist and the animator have been asked. Both come to it after the shark.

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
