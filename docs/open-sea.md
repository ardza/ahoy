# The open sea

What happens after the leap. Built as rules and tested in simulation; **nobody has seen it running in Unity yet**, and it is switched off in the first playable. Pictures (drawn outside Unity): `art/previews/open_sea_map.jpg`, `art/previews/islands.jpg`.

## A first hour

You are on twelve boards with whatever you threw. The first thing the game shows you is how to paddle. Ahead, bobbing apart, are a cask, a crate and something of yours that floated off. You paddle alongside and pull them in.

Beyond them a piece of the ship is still above water: your own cabin, broken off with the stern. What sank is in there. You can hold your breath long enough for a thing or two at a time, and every armful you stir up makes it harder to see the way out. Off to the other side is a small green hill with a beach. You will not easily do both before the squall, so you choose.

Behind the reef the water goes flat. You drag the raft up the sand so the tide cannot take it, drink from the spring, pick fruit, and pull planks out of the driftwood. By the time you leave, the first shark has found you. It bumps the raft once before it comes; an oar in its face at the right moment sends it off.

The first night is short and cold. The first storm comes on the second or third day, with a warning. Its waves come in threes, and the third is the big one. Point the bow at them. Tie things down, or watch them slide.

After that the sea starts to answer. A whale is lying still, wound in a whaler's line. A black ship stands upright with nothing growing on it. One night there is a lantern where no lantern should be. And after about half an hour there are hills: an island big enough to need a night, with high ground where a fire could be seen from a long way off.

How heavy you are changes all of it. A light raft is quick and skips over reefs, but storms throw it about. A heavy one shrugs off sharks and waves, but it is slow, it needs the gap in the reef, and the sea washes over the deck and spoils food. You never lose anything just for carrying too much.

If you save nothing at all, you can still make it. It is much harder.

---

## Finds

Basic way: anyone would try it on sight, and it always works. Better ways are never told; the clue is something you can see or hear. `FindBook.cs` holds a shorter version, with the small islands and the wrecks grouped.

| Find | From afar | Why go | Why not | Basic way | Better ways | Clue | Best item |
|---|---|---|---|---|---|---|---|
| Things from your ship | Dark dots, a scrap of your sail | Water, food, planks, something you left behind | Swimming brings the shark; planks are weight | Paddle alongside and reach, or swim | Lasso, hauling on the slack of the swell | The line creaks and goes taut | Rope |
| Your cabin | The stern, leaning | Up to four things that sank | One breath; she settles each dive, gone after seven | Swim in, feel about, come out | Follow a rope out; bring a lantern | Silt closes behind you; silver light on the ceiling | Rope |
| Chair ship | A mast hung with chairs | Planks, block and tackle, one of yours | Floating chairs slow you | The same | The same | Chair legs through the hatch | Rope |
| Hen boat | A broad low hull | A live hen, a net | The hen is deep inside | The same | Breathe where the hen is | Clucking under water | Rope |
| Candle ship | A tall stern | Flint, lamp oil, a chandelier | Pitch dark | The same | The flint by the door lights the cabin | Candles bobbing on the ceiling | Flint |
| Cave spring island | A thimble | Fresh water, fruit | Reef and tide | Land and walk in | Gap in the reef; high tide; ride light | No white water in the gap; wet line on the rocks | Oar |
| Crab beach | A claw | Timber, and the crabs' pile of your things | They carry cargo off to the pile | Boot them back | Flip them with an oar; a fire slows them; take it back from the pile | Tracks from raft to pile | Oar |
| Hut | Two humps | Fishing hooks, food, one of yours | A boar lives there | Dodge three charges | Lead him out with food or the captain's portrait; go at night | He charges any face he sees | Portrait |
| Lookout | A stone stack | See everything for a kilometre | A long climb, raft out of sight | Walk up | Haul the raft up first | The path winds in plain view | Spyglass |
| Large island | Hills | Water, food, ship's timber, a beacon | Takes a night | The path from the beach | Cove way; spring way; open the sea cave | Ship's ribs; greener near water; air through the stones | Hammer |
| Whale (once) | A breath in the same place | Free her: a tow to land and a friend. Or take the casks | She rolls if hurt; sharks wait | Cut, or take the casks | Cut only as she breathes out; tie on first | Her skin twitches when she holds her breath | Rope |
| Saint Orla (once) | A clean black hull | Doc's old surgery | Forcing the door hurts | Shoulder it (27 s) | Hammer on the beat (10 s); oar (29 s); keg (8 s, breaks the glass) | Nail points on your side; gap at the hinge | Hammer |
| Other raft (once, night) | A lantern | The most useful thing you left | Leave your raft in the dark | Step across as they touch | Tie them together | They knock every six seconds | Rope |
| Fog (once) | A white wall, a bell | Deeper into the story | You go in circles | Go in, or round | Ring your own Bell | It hums when the other sounds | The Bell |

"Once" finds come back one more time, about a day later, if you passed them by. Everything you left on the ship is out there somewhere. What was never aboard comes from somebody else's ship.

## Light and heavy

Only the existing sizes count: pocket 0, small 1, big 2, heavy 4, plus 1 for every four spare planks or six pieces of driftwood, and 1 for each crew member. **Ride** is that total against the raft: 1.0 means ten load on twelve boards. More boards, or a barrel roped underneath, lower it. Between about 0.6 and 1.1 nothing much is felt.

| Measured | 0.3 light | 1.0 even | 1.6 laden | 2.2 deep |
|---|---|---|---|---|
| Paddling with an oar, m/s | 1.06 | 0.96 | 0.89 | 0.82 |
| Sail in a breeze, m/s | 2.01 | 1.77 | 1.62 | 1.51 |
| Seconds to turn 90 degrees | 7.6 | 10.2 | 14.7 | 19.3 |
| Pushed sideways by a squall, m/s | 0.61 | 0.41 | 0.32 | 0.25 |
| Boards hit by a storm wave | 0.78 | 0.64 | 0.49 | 0.39 |
| Knocked off course by it, deg/s | 29 | 10 | 5 | 2 |
| Waves that wash the deck | 0% | 0% | 52% | 90% |
| Shark bites that take a whole board | 100% | 100% | 48% | 22% |
| Share of the day the reef can be crossed | 61% | 53% | 46% | 39% |

Loose things slide in storms and when a shark hits. With a rope aboard they can be tied down, and then they stay until a bad storm works the knots loose. Things that go over drift, and may be met again.

## Main numbers

All in `SeaTuning.cs`.

| What | Value |
|---|---|
| Day | 10 min, night 2 min 15 s of it |
| Tide | One a day, 0.6 m either way, highest early in the night |
| Water, food, warmth run out in | 5 min, 8 min, 3 min 20 s of real cold |
| Collapse | Two needs desperate together, or the worst injury, for 20 s |
| First shark | After about 7 min; on day one it only cracks a board |
| Storm | 75 s, three waves every 25 s, 45 s warning; none on day one, always one by day three, then stronger each day |
| Chart | One place in each 430 m square, 15% left empty; look-alikes never next door |
| First large island | About 1,050 m, laid where a raft left alone would drift |
| Quiet | After 160 s with nothing new, something drifts past |

## What the simulation says

Pretend players with four habits (drifter, careful, bold, planner) and adjustable skill. **They know the rules and never get lost or bored, so real first runs will be much shorter.** Use these to compare, not to predict.

- Something new every 100 s on average; the longest empty water in a typical hour is 160 s, the longest seen 194 s. That is a little busier than the two to three minutes asked for, because sights bunch up.
- A drifter who never steers lives 39 min (middle of 16 runs). Steering players mostly outlast an hour and reach the large island after 25-28 min.
- Saving more matters most to the less skilled. Alive at 90 min, low skill: nothing saved 18%, three things 68%, seven 81%, eleven 87%.
- Same useful things, different dead weight, one hour: light travels 1,875 m and visits 12.9 finds but takes 21 board hits; heavy travels 1,393 m, visits 11.0 and takes 14. None dominates; 97-100% alive.
- What ends voyages: storms 41, sharks 27, reef 3, cold, hunger or thirst 5, boar 1.
- 200 seeds with **nothing saved**: the first beacon could be lit on every one (82% at the first try).
- A light raft fills up as you find things, so its drawbacks fade by the second day unless the player throws things over.

## How it joins the ship

1. Set `OpenSea.Enabled = true`, then call `OpenSea.Begin(seed, haul, left, crew, raft)` when the captain is aboard. `haul` and `left` are item ids. Nothing runs otherwise.
2. The raft's owner implements `ISeaRaft.Place`. World x and z are the chart's own.
3. Input fills `OpenSea.Hands`. Strokes and strikes are true for one step only.
4. Store the text from `SaveReady` after each dawn; `OpenSea.Continue(text, raft)` picks it up, and returns null if it cannot be read.
5. UI reads `Voyage.Body.Hunger / Thirst / Cold` (Fine, Worn, Desperate) for a small icon, `Hull.NeedsMending` for the outline of a missing board, `IslandStay.BeaconWood` against `BeaconNeeds` for the beacon's outline, and `Lessons.Showing` for the one hint to show.
6. Combining: `voyage.Make(ids)` does it and returns the recipe; pass that to `notebook.Made`. Keep `notebook.Save()` with the player's settings, not the voyage, so it survives a sinking.
7. Sound and voice listen to `Voyage.Cued`. These are ids only; no lines have been written.

## Models needed

Stand-in boxes are used until these exist. Palms, boulder and fern set the look of every island, so they come first.

- **Plants and rocks:** `isle_palm`, `isle_palm_bent`, `isle_boulder`, `isle_bush`, `isle_fern`, `isle_fruit_bush`, `isle_cave_vines`
- **Places:** `isle_hut` (can be walked into, 4 x 3.4 m), `isle_jetty`, `isle_spring`, `isle_beacon`, `isle_rockfall`, `isle_wreck_ribs`, `isle_driftwood`, `isle_crab_pile`, `isle_crab_holes`
- **At sea:** `sea_cask`, `sea_crate`, `sea_plank`, `sea_wreck_widow`, `sea_wreck_chairs`, `sea_wreck_hens`, `sea_wreck_candles` (each with a cabin to swim into), `sea_saint_orla`, `sea_whale`
- **Alive, with movement:** shark, crab, boar, hen
- **Items never aboard:** salt pork, hen, flint, shovel, tackle, hatch boards, net, hooks, pistol, oilskin, Saint Orla cap, chandelier, anchor, stool, leeches (`item_<id>`)

## Running the checks

From `tools/tests/sea`: `BaseOut=/tmp/ahoy-sea dotnet run -c Release -- all`. One part at a time: `logic`, `islands`, `voyages 16`, `winnable 200`. Pictures: `-- map <folder> <seeds>` then `tools/sea/map.py`; `-- export <folder> <seed>` then `tools/sea/shoot.js` and `tools/sea/sheet.py`.
