# Splitting the state: the cut list

Step 2 of `second-island.md`. Nothing of it is begun: the map and the crafting still change these files. Nothing new is seen afterwards. The game must play the same after every step below, and each step is a commit of its own.

## What belongs where

| Of the voyage, one | Of an island, one each |
|---|---|
| Seed, Time, the raft (`At` .. `Ride`, `Oar`, strokes), `Drift` | `Spots`, and how picked fruit grows again (`picked`) |
| Food, water, stores, helpings (`Cask` .. `Jug`, `Catch`) | `Cairns`, `dug`, `InChest`, `RopeBy`, `RopeThing`, `Hatch` |
| `Pieces` afloat | `Crabs` |
| `Wear`, `Raft`, `Rigs`, `Made` | The fire: `FireLit`, `FireWood`, `Laid`, `At`, `On`, `Far`, `Pot`, `Grows`, and its clocks |
| `Shark` | What of `LegMore` is there: cairns and crabs |
| Food as things: `Shell`, `Black`, `StewIn`, `Stew`, `StewFar`, `Rich` (now in `FireState`) | What has been laid out: beach, hut, cave, nooks, driftwood |
| The crew: who they are, and **which island each is on** | The walking map |

Two choices to make first: things lying about need the number of their island in the world's list, or the host can't put them to sleep there; and a raft becomes a thing of its own (`At` .. `Raft`), because later there can be two of them, lashed together or apart.

## Order

| # | What | Files | Checked by |
|---|---|---|---|
| 1 | `IsleState` inside `LegState`, the old names still answering. Food out of `FireState` | `Sea/Leg/LegState.cs`, `Sea/FireState.cs` | everything compiles, all suites |
| 2 | `RaftNow` inside `LegState`, the same way | `Sea/Leg/LegState.cs`, `Sea/Leg/RaftState.cs`, `Sea/RaftRigs.cs` | SeaTests leg, raft |
| 3 | `IslePlan` (find, shape, spots, cairns, ground, rocks) out of `LegPlan`, which keeps a list of them | `Sea/Leg/LegState.cs`, `Sea/Leg/LegCairns.cs`, `Sea/Leg/LegShore.cs` | SeaTests leg, cairns, finds, onward |
| 4 | What `Voyage` remembers of an island into one object; `Do` and the fire take the island | `Sea/VoyageLeg.cs`, `Sea/VoyageFire.cs`, `Sea/VoyageMaking.cs`, `Sea/VoyageOnward.cs` | SeaTests leg, fire, onward |
| 5 | `LegIsle` out of `LegSea`: view, walking map, prompts, what is laid out. `Settle` and `SailOn` are already the seam | `Sea/Leg/LegSea.cs`, new `Sea/Leg/LegIsle.cs` | DuoTests sea, onward |
| 6 | These take a `LegIsle` instead of `LegSea`, one file a commit: | `LegHut`, `LegCave`, `LegNooks`, `LegFruit`, `LegGrowth`, `LegMeadow`; then `LegFire` with `Shown/FireShow`; `CrabRig` with `LegCrabs` | DuoTests growth, finds, digs, fire, crabs |
| 7 | These stay with the sea and ask for the island nearest to whatever they look at | `LegAngling`, `SharkRig`, `Making/LegMaking`, `Making/Patch`, `Shown/RigShow`, `Items/ItemBody.cs` | DuoTests fish, shark, mend |
| 8 | The crew ashore: one walking map each island, each of the crew on one of them | `Ashore/ShoreRig.cs`, `Ashore/ShoreCrew.cs`, `Ashore/ShoreGround.cs` | AshoreTests, DuoTests ashore, hand, lift |
| 9 | The line: `Msg.Leg` keeps the voyage. A new `Msg.Isle` at the end of the list, one island at a time, sent when it changes and once a second. A higher `Messages.Version` | `Net/Logic/SessionLeg.cs`, `Net/Logic/FireWire.cs`, `Net/Logic/Messages.cs`, `Net/Duo.cs` | NetTests, all of DuoTests |
| 10 | The two bits in the seed go; the state says which islands are awake | `Sea/Leg/LegState.cs`, `Sea/VoyageOnward.cs` | SeaTests onward, DuoTests onward |

Outside the sea only these ask for an island: `Ship/RunDirector.cs` (which way they look at the start) and what goes through `LegSea.Current` in `Player/`, `UI/` and `Net/DuoRig.cs`. After step 5 those keep working as they are.

## Watch out for

- **Who changes these files now:** the crafting (`LegState`, `VoyageLeg`, `VoyageMaking`, `LegSea`, `LegMaking`, `SessionLeg`) and the map (`LegSea`, `UI`). Steps 1 to 5 only once both are in.
- **`LegState` is copied by hand** (`CopyFrom`): an array that is forgotten there is shared between two PCs' worth of state, and shows up only for two.
- **The guest guesses ahead** (`LegAhead`) with the raft and the strokes. It must not touch an island's part.
- **Numbers of things** run through the whole voyage: driftwood and vines are laid again on the next island with the same numbers. With two islands awake each needs its own.
- **Size:** `Msg.Leg` shrinks. An island's message is about 100 bytes; the limit is 1,100.

Go back to the first island (step 3 of the plan) needs 1 to 5 and 10. Two islands at once needs all of it.
