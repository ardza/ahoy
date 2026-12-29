# Bigger ship: layout v2

Owner: "More stuff and bigger ship. There should be stuff below deck and on deck. You get more time to get the stuff on top as the boat is sinking and filling with water."

Ship space as before (+Z bow, +X starboard, +Y up). The midship is 4 m longer and there are three rooms below deck instead of one. **Everything not listed keeps its old numbers** (width, heights, galley, bow, gangway, fore hatch, hold stairs, raft, player start).

| Thing | Old | New |
|---|---|---|
| DeckAft (cabin front) | -5 | **-9** |
| SternAft | -13 | **-17** |
| Stern stairs bottom / top z | -1.2 / -5 | **-5.2 / -9** |
| Cabin spots, windows, furniture, quarterdeck, wheel | | shift **-4** in z |
| Mast base z | -2 | **-3** |
| PipPerch z / PipCatchSpot z | -1.55 / -0.6 | **-2.55 / -1.6** |
| HoldAft | -4.5 | **-3.6** (bulkhead with a 1.5 m wide, 2.1 m high opening at x 0) |
| **Store** (new, tools and powder) | | z -8.5 to -3.6, half width 3.4, floor -2.8 |
| **Aft hatch** (new) | | x -2.9 to -1.3, z -7.6 to -4.6 |
| **Aft stairs** (new) | | top (-2.1, 0, -7.6), bottom (-2.1, -2.8, -4.9). They do not break at 0:45 |
| **Berth** (new, where the crew sleep) | | z 6.7 to 11.0, half width 3.0 aft tapering to 1.8 fore, floor -2.8; 1.5 m opening at x 0 in the bulkhead at z 6.5 to 6.7 |
| Bell | (0, -2.8, -3.4) | in the Store: **(1.6, -2.8, -7.4)** |

New models: `ship_berth` (hammocks, sea chests, Oda's workbench corner, each person's things), `ship_store` (tool racks, powder shelf, pump), `ship_stairs_aft`. All have the ship origin.

## Water

The bow goes down, so water arrives **low and forward first, high and aft last**. That is the player's real clock:

| Place | Starts flooding | About when it is not worth going |
|---|---|---|
| Berth | 0:05 | 0:30 |
| Hold | 0:08 | 0:38 |
| Store | 0:14 | 0:44 |
| Galley | 0:36 | 0:52 |
| Main deck, port side first | 0:40 | 0:58 |
| Cabin | 0:50 | end |
| Quarterdeck | never in the sixty seconds | |

Wading slows, swimming slows more, and small things begin to float. Nobody is trapped: there are two ways up, and swimming to a hatch always works while there is air.

## What is where: 26 things, all aboard every run

Best things low, so going below early is a gamble worth taking. Things on top can wait.

| Place | Items |
|---|---|
| Berth | concertina, blanket, hats, docbag |
| Hold | lantern, sailcloth, barrel, saw |
| Store | hammer, keg, tar, bell |
| Galley | water, hardtack, limes, pot, rum, spoon |
| Deck | rope, oar, harpoon |
| Mast | pillow, spyglass |
| Cabin and quarterdeck | portrait, cutlass, candlestick |

New ids beyond the 22: `blanket` (S), `rum` (S), `tar` (tar bucket, S), `barrel` (empty barrel, B). Places shuffle within a zone, and about a quarter of the items may swap to a neighbouring zone so runs differ.

Haul targets out of 26: newcomer 5-8, strong player 11-14, perfect machine play never everything.

## Above deck: a real ship, not just a deck

Owner: "There should be a captain's quarters on the deck. Make sure it's more than just the deck of a boat."

Every place must be recognisable at a glance through its door, and have its own light, colour and sound.

| Place | What makes it that place |
|---|---|
| **Captain's quarters** (the cabin, z -17 to -9) | The grandest room aboard: wide stern windows with the sea rising behind the glass, a big desk with charts sliding off it, an unmade box bed, a portrait of its owner, a wardrobe with too many coats, a locked-looking chest, a swinging lamp, a rug. It belongs to someone who wants to look like a great captain. In one corner, a bill of sale for timber |
| **Galley** (under the foredeck) | Stove still lit, pans swinging and falling, one long table, herbs and onions hanging, Biscuit's perch |
| **Quarterdeck** (upper deck, aft) | The wheel turning by itself, stern lantern, signal flags, a rail to look over: the best view of the raft and the bow going under |
| **Foredeck** (over the galley) | Anchor and chain, ship's bell, the bowsprit, first place the sea takes |
| **Main deck** | Cannon, lashed cargo, ship's boat cradle (empty: the boat is long gone), pump, rigging to the rails |
| **Mast** | Crow's nest with signs of someone who naps there |
