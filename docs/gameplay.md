# Ahoy: Gameplay Design

Every number here is a **starting value for tuning**. Where this touches plot, `story.md` wins.

**Three rules**

1. **Hands, not menus.** If something matters, the captain physically does it. No event cards or story to read. The one book is the captain's notebook of things you have already made (section 3). Help and hints are fine; reading instead of playing is not.
2. **What you threw is what you have.** Items on the raft are real objects. They slide, get stolen and get used.
3. **Nothing is a key.** Every item has a worse substitute, so any haul can be survived. (The Bell is needed for some endings, but it is always aboard.)

## 1. Core loop

**Direction from the owner:** survival first. Grab what you can off the ship in 60 seconds, then live off it on a raft at sea, coming across islands and wreckage and going after what is there. The feel is "60 Seconds!" meets "Stranded Deep". Everything below that sentence is a proposal to tune.

**Grab** (60 s) -> **Drift** (the raft is home) -> **Find** (islands, wrecks, other things in the water) -> **Improve** the raft with what you find -> **Go further** -> and when it goes wrong, **Again**.

- **The raft is home and it moves.** Everything you saved is physically on it. It grows board by board from what you find.
- **The sea is open and shuffled.** Islands and wrecks sit in different places each run. You see something on the horizon and decide whether it is worth the water and the risk.
- **What you grabbed opens doors.** Each find can be approached several ways, and the best ways need things from the ship. There is always a worse way without them.
- **Survival is the point; the story is found on the way.** The endings are places you can reach, never a timer.

| Run time | What the player is doing |
|---|---|
| 0:00-0:20 | Prelude, first run only |
| 60 seconds | **Ship:** grab, throw, rescue, jump |
| First day (~10 min) | Sort the deck, first fish, first shark, first wreck, first small island |
| Following days (~10 min each, night included) | Choose a heading, live, explore, improve, survive the night |
| Any time | Sinking, starving or drowning brings the toll, then the deck at 60 |

A first run may last ten minutes; a good one an hour or more. The game saves at each dawn, so a long run can be put down.
## 2. Ship phase

### Movement

- Run 5.5 m/s, sprint 7 m/s. No stamina bar: the clock is the limit.
- Deck tilt grows from 5 to 35 degrees. Uphill is slow; downhill becomes a slide the player can steer.
- **Brace** grabs the nearest rail when a wave hits. Unbraced, the captain stumbles for 1 s and drops what they hold.

### Carrying

No inventory screen. The captain has two hands and a coat with three pockets.

| Size | Hands | Speed | Limits | Cargo load |
|---|---|---|---|---|
| **P** Pocket | Tucked in the coat; carry three | 100% | Grabbed on the run | 0 |
| **S** Small | One; carry two | 100% | None | 1 |
| **B** Big | Two | 70% | No ladders; use the cargo ramp | 2 |
| **H** Heavy | Two | 45% | As big, no jumping; slides with the tilt | 4 |

- **Four people fit on the raft** (the owner's change, see `crew.md`). An older idea, kept for reference: with three aboard, a fourth dips it under and the last aboard slides off.
- **Time is the limit, never space** (owner's rule). The raft always has room for whatever reaches it: nothing is refused and nothing falls off for being too much.
- **Weight is a trade-off** (owner's rule). Every item has a weight you can feel when carrying it, and the total changes how the raft behaves. Neither end is simply better:

| | Light raft | Heavy raft |
|---|---|---|
| Speed and turning | Quick, nimble; can chase drifting finds and dodge | Slow to start, turn and stop; you plan ahead |
| Swell and storms | Thrown about; crew stumble, loose things slide | Steady; ploughs through |
| Waves over the deck | Rides high and dry | Sits low; fires go out, food gets wet |
| Sharks and bumps | One hit spins and tilts it | Barely moves |
| Wind and current | Pushed around, but uses a light breeze | Holds its line, but needs a real wind |
| Landing on islands | Skims over the reef, easy to drag up the beach | Needs the gap in the reef or high tide; stays put once beached |

  Shown by the raft itself: how low it sits, how it moves, how it sounds. No number on screen. The player can change it at any time: throw things over, burn or use them up, tow something floating, or build the raft bigger. Middle weights are forgiving; only the extremes are felt strongly, and no haul is ever unwinnable.
- **Nobody can save everything.** Even a perfect run leaves things behind. A good first run lands 5-8 things, an expert 11-15 of the 26 aboard. If a route is ever found that saves it all, add distance or items, not a cargo limit.

### Throwing

- The raft starts right below the port rail (4 m drop) and drifts 9 m out by the end. Heavy items must go over before about 0:25, big ones by 0:40; after that, crew aboard must hook them in.
- Hold aim to see the arc, then throw. Small items fly 12 m, big 6 m; heavy are shoved off the rail (2 m).
- A bad throw floats for 10 s and can be hooked during the leap. Metal sinks.
- Crew already aboard **catch** near misses. Early rescues pay off.

### Zones

| Zone | Round trip | Feel | Risk |
|---|---|---|---|
| Main deck | 3-6 s | Quick, exposed | Sliding cargo, falling mast |
| Mast | 3-5 s | Pip and his things | Sways wider every roll; gone at 0:42 |
| Galley | 5-8 s | Most food | Loose stove spreads fire |
| Stern: captain's quarters | 7-11 s | Valuables and daft treasure | Door jams at 0:35 |
| Hold | 6-9 s | Sailcloth, barrel, lantern | Water from 0:12, fore stairs break at 0:45 |
| Berth, forward of the hold | 7-11 s | Where the crew sleep; Doc's bag | First to flood: water from 0:07, swimming by 0:30 |
| Store, aft of the hold | 7-10 s | Oda's tools, powder, the Bell | Water from 0:16; its own stairs, which hold |

Times are from the port rail and back with one small thing, for a strong player and a newcomer, worked out from the layout rather than measured on people. A good first run lands 5-8 things; an expert lands 11-15.

### Rescues and trust

Crew run to the raft alone once fetched. Learning a crew member's secret on the island is the real upgrade: they set off on sight.

| Crew | First fetch (6-10 s) | If left last run | Secret known (about 2 s) |
|---|---|---|---|
| Oda, at the pumps below | Take the pump handle for two strokes so she can let go | Already has the raft half untied: no fetch, but it drifts sooner | Drops the pump when she sees you |
| Pip, up the mast | Stand below; catch him | Won't let go until you climb to him (+4 s) | Slides down at your whistle |
| Doc, in the surgery | He packs slowly; take the bag and steer him out | "Ah. You again." Same speed | Meets you at the door |
| Biscuit, new place each run | Grab him; he rides the shoulder | Waiting on the island, furious | Same |

**The Bell** is always in the store: heavy, washtub-sized, lashed down, and 8-11 s from there to the rail. It has to go over before about 0:25, while the raft is close enough to shove it to. Shoved **mouth down** it needs the raft under it; tipped **mouth up** it floats and can be towed. Saving it and all three crew takes a near-perfect route with strangers, a good one with trust.

### Hazards on the clock

The world tells the time: bell strikes, water height, music and tilt.

| Elapsed | Event |
|---|---|
| 0:07 | The berth starts flooding, then the hold and the store |
| 0:12 | First big roll; barrels slide across the deck |
| 0:20 | Lamps go out below; the lantern matters |
| 0:28 | Cannon breaks loose; smashes a shortcut or blocks a stair |
| 0:35 | Cabin door jams; a charge or cutlass opens it |
| 0:42 | **Mast falls.** Its shadow warns for 2 s. Blocks the deck, but bridges towards the raft |
| 0:45 | Fore stairs break; climb the net under them, or use the aft stairs |
| 0:52 | Raft rope frays; stern lifts, everything slides forward |
| 1:00 | The deck goes under |

**At zero:** anyone on deck is thrown clear and can swim to the raft, losing what they carry. A captain still below goes under, the camera looks away, and the Bell tolls. The exception is ending 3 (section 6).

### Why attempt two is different

- Loot moves (section 3), and crew remember in small ways.
- One of four sinking variants is chosen: port list, starboard list, bow-first, or fire below.

## 3. Loot

There are **40 items plus the Bell**: 32 useful, 8 junk. Each junk piece hides one good trick. A star marks the 12 for the first playable.

| Item | Zone, size | On the raft you... | On the island you... |
|---|---|---|---|
| **Food and water** | | | |
| Water cask ★ | Galley, B | Ladle out drinks; plug it if holed | Refill at the spring; roll it at a boar |
| Hardtack tin ★ | Galley, S | Hand it round; crumble as bait | Lay trails into snares |
| Net of limes ★ | Galley, P | Squeeze into mouths to perk crew up | Rub on stings |
| Salt pork leg | Galley, S | Tow it to lead a shark away | Roast it; swing it as a club |
| Rum jug | Galley, S | Pour on wounds; pass round in the cold | Splash to make fire flare |
| Hen in a coop | Galley, B | Keep her dry; collect an egg | Tether her as a night alarm |
| **Tools** | | | |
| Hammer and nails ★ | Hold, S | Nail boards for good in 3 hits | Build at full speed |
| Saw | Hold, S | Cut flotsam into boards | Fell small trees, cut planks |
| Cooking pot | Galley, S | Bail | Cook; boil seawater |
| Lantern ★ | Hold, S | Hang it to see waves and draw fish | Explore caves, hold back night threats |
| Spyglass | Mast, P | Raise it to spot land and squalls | Find routes and distant sails |
| Flint and steel | Galley, P | Relight a wet lantern | Strike a fire in two tries |
| Shovel | Hold, S | Scoop water; whack sharks | Dig caches and tide channels |
| Block and tackle | Hold, B | Winch swimmers and cargo aboard | Haul the raft or beacon fuel |
| **Building** | | | |
| Rope coil ★ | Deck, S | Lash cargo; throw to a swimmer | Climb cliffs, tie snares |
| Hatch boards | Deck, B | Replace lost raft boards | Bridges, barricades, hull |
| Sailcloth ★ | Hold, B | Rig as sail or shade | Pitch a tent |
| Empty barrel | Hold, B | Straddle it to reach flotsam | Float goods across the lagoon |
| Tar bucket | Hold, S | Stops leaks and cracks; five to a bucket (docs/raft.md) | Make torches; seal the hull |
| **Fishing and defence** | | | |
| Oar ★ | Deck, B | Paddle; shove off sharks | Lever boulders; flip crabs |
| Harpoon | Deck, B | Spear and reel big fish | Pin crabs; hold off a boar |
| Casting net | Deck, S | Throw over shoals, haul in | Bag crabs |
| Hooks and line | Deck, P | Fish by feel | Rig a tripwire |
| Cutlass | Stern, S | Cut tangled lines; slash at sharks | Hack shortcuts; parry |
| Signal pistol, 2 shots | Stern, S | Burst over sharks to scatter them | Light the beacon from cover |
| Powder keg ★ | Hold, H | Light it, shove it over, duck | Blast the blocked cave |
| **Comfort and morale** | | | |
| Doc's bag | Stern, S | Bandage by hand | Treat stings and fever |
| Wool blanket | Stern, S | Wrap a shivering crew member | Smother fires; bed down |
| Concertina | Deck, S | Pump a tune; crew work to the beat | Settle frightened crew at night |
| Oilskin coat | Deck, S | Wear it; hold it open to shelter someone | Shield the fire from rain |
| **Story objects** | | | |
| Pip's pillow ★ | Mast, S | Plugs a leak for about three and a half minutes, and Pip minds; return it and Pip talks | Share the night watch in comfort |
| *Saint Orla* cap | Stern, P | Scoop water; hold it near Doc | Strain muddy water |
| **Drowned Bell** ★ | Hold, H | Ring for seconds of flat calm; the next storm is worse | See section 6 |
| **Junk** | | | |
| Silver candlestick | Stern, S | Jam in the mast top: takes a lightning strike | Flash sunlight at a sail |
| Portrait of Wren ★ | Stern, B | Nail it down: a perfect board | Prop it up: the boar charges it |
| Chandelier | Stern, B | Swinging, it shows the next roll early | Hang it: crabs hate the jangle |
| Anchor | Deck, H | Drop it to stop drifting side-on | Pin the raft against the tide |
| Piano stool | Stern, S | Spin the seat to reel line fast | Sit on it to shove down a snare |
| Jar of leeches | Stern, P | The best bait aboard | Draw venom |
| Spoon | Galley, P | Glint it to call Biscuit back | Tap it to lure crabs |
| Stack of four hats | Stern, S | Throw one; the shark takes the hat | Plant them as decoy sentries |

**Poor substitutes** always exist: driftwood for boards, hands for bailing, rain-soaked sleeves for water, vines for rope, a splintered board for an oar or spear, a fire for medicine. They cost time, never the run. The hammer and pot that Oda's and Doc's story beats need also lie in the island wreck.

### Combinations

No recipes. Hold one thing against another; if they fit, the hands show it.

| Put together | You get |
|---|---|
| Sailcloth + barrel | Rain catcher |
| Barrel + rope | Float lashed under the raft: +2 cargo load |
| Salt pork + rope | Towed shark lure |
| Lantern + net | Glowing trap that fills while you work |
| Harpoon + rum + flame | Fire harpoon, one glorious throw |
| Chandelier + rope | Mast light covering the whole raft |
| Tar + sailcloth | Waterproof patch that holds, over the two worst places within reach |
| Blanket + oar | Emergency sail |
| Pot + fish + limes | Stew that restores everyone at once |

**How it is built** (0.99, `Sea/Making/`, behind "Making things by hand" under Ahoy > Try). One table, `Crafts.All`, holds everything that can be made. One part is in somebody's hands; the others are in the other hand or a pocket, lie within a step, are stowed on the raft they stand on, or are in the friend's hands. The hands turn towards what fits, and holding Use makes it. Beside the button stands only "Hold" until they have made that thing once; after that, its name. Use held with empty hands at something rigged on the raft takes it down into its two parts.

- On the raft: rain catcher (short showers fill it), float (she carries two loads more), sail (sailcloth or blanket on an oar; it pulls with the wind behind and costs the oar while it stands), shark lure (any fish on a rope; the shark takes it instead of the raft and stays away longer), tarred patch.
- Anywhere: rope from two vines (45 seconds later they hang somewhere again, though never beside a captain), spear from a branch and a blade, torch from a branch and a strip of cloth. The torch is lit from a flame, burns five minutes, and goes out in the water.
- Not built, because their parts or their use aren't in the first leg: glowing trap, fire harpoon, mast light.

### The captain's notebook

Owner's request: once you have made something, you never have to remember how.

- **Fills itself, only with what you have already made.** The first time a combination works, a quick sketch goes in: the two things, and what they became. No blank slots, no count of what is left, no hints about undiscovered ones.
- **Kept between runs.** Wren remembers every sinking, so the notebook survives when the raft does not.
- **Pictures first.** One page per thing made, drawn in the captain's hand: item + item = result, with names underneath. Readable at a glance.
- **Quick to use.** One button opens it in the captain's hands on the raft or an island; the world carries on. Things you have both parts for right now are marked. It is a reminder, not a crafting menu: you still make it with your hands.
- **A small moment when something new goes in:** pencil scratch and the page corner showing for a second. No pop-up.
- Not available during the sixty seconds.

### What spawns, and where

- **27 things per run, the Bell among them:** 22 useful, 5 junk, spread so every zone but the mast has at least four things worth carrying.
- Always present: rope, one water source or catcher, one way to patch, one way to repel sharks, two foods.
- Each item has a 70% chance of its home zone, 20% of the next zone, 10% of an odd spot (a hen on the stairs). The Bell, pillow, cap and Doc's bag stay put.
- An item missing for three runs is guaranteed next time.

### Reading value at a glance

- **Shape first:** every item needs a clear silhouette at 10 m and is about 15% oversized.
- **Stowage paint:** bands on ship's stores, by colour *and* pattern: blue stripe for food and water, yellow check for tools and building, red chevron for danger and defence. Comfort and story objects have no paint.
- **Weight shows in the body:** Wren reaches one hand, two hands, or sets their feet.
- **Glitter lies:** the shiniest things are usually junk.
- Within 2 m, the item you would grab gets a thin rim light. No floating names, stars or rarity colours.

## 4. Raft phase

The raft is **12 physical boards** (4 x 3) with a mast socket and steering oar. Boards crack, then float away. Below 4 boards the raft founders and the Bell tolls. Standing weight tips it.

Never more than two urgent jobs at once. Quiet spells run about 20 s, or up to 40 s when crew have quiet talk to share.

| Job | What the hands do | What makes it interesting |
|---|---|---|
| Steer | Hold the steering oar, push left and right, haul or ease the sail rope | Climb swells at an angle; hit one side-on and cargo slides |
| Paddle | Alternate left and right strokes | Two strokes one side turns; rhythm gives speed |
| Patch | Hold the plank flat, hammer between waves | A wave mid-swing knocks it loose |
| Fish | Cast, feel the tug, pull against the direction of the run | A big fish drags the raft and attracts sharks |
| Collect flotsam | Hook or lasso it, reel hand over hand, lean back | Crates, barrels and planks |
| Repel sharks | Watch the fin, face the attacked edge, shove or stab as it lunges | Lunge tell is 0.8 s. Success throws it off; failure costs a board |
| Drink and feed | Tip the ladle; hand food to a crew member | It spills if you tip it during a swell |
| Rescue overboard | Throw rope, reel, grab a hand | Sharks turn to the splash |

### What you come across

Something appears on the horizon every two or three minutes: a shape, birds, smoke, a glint. Steering to it is the choice. Nothing is announced by text.

| Find | What is there | Best with | Without it |
|---|---|---|---|
| Drifting barrels and planks | Food, water, boards | Rope: lasso from the raft | Swim for it, with sharks about |
| Half-sunk wreck | A cabin to dive: tools, sailcloth, a chest | Lantern to see, rope to find the way back | Short dives by feel |
| Jammed wreck door or chest | The good things | Powder keg, or hammer and nails to prise it | Leave it and mark the spot |
| Small island | Fruit, water, wood, one danger | Oar to land through the surf | Drift in and lose a board |
| Large island | Several places to explore, a night to survive | A lantern and a crew member | Go in daylight only |
| Whale carcass | Oil and a lot of sharks | Something to throw as bait | Paddle past quietly |
| Someone else's raft | Empty, and set out like yours | Look closely | It is gone at dawn |
| Fog bank with a bell in it | The way deeper into the story | The Drowned Bell | You go round in circles |

**Rule for every find:** at least two ways in, one reason to go, one reason not to, and one item from the ship that makes the player glad they grabbed it.

**Storm (75 s).** Waves come in sets of three, the last one biggest. Steer into them, brace at the crest, and between sets dash to re-lash cargo, bail and patch.

**Crew are hands, not menus.** Look at a job and whistle: the nearest crew member goes and does it. Hold to call them back.

| Crew | Great at | Trouble |
|---|---|---|
| Oda | Patches twice as fast; hauls heavy things | Hides a cracked board until it is urgent |
| Pip | Climbs the mast, calls storms and sails | Volunteers for anything, leans too far, cannot swim |
| Doc | Treats wounds, steers steadily | Freezes when a shark lunges |
| Biscuit | Shouts which side the shark is on | Steals food; sometimes lies, with a tell-tale cackle |

Leaving someone behind removes their skill, and something of theirs washes ashore. Sailing alone, the captain can lash the oar for 10 s, and sharks attack less often.

**With the Bell aboard:** storms are worse and lantern lights gather under the boards. It hums as waves swing it, so lash it or have someone hold it. Ringing it by hand is not the toll. **Towed mouth up**, it takes no cargo load and makes no sound, but it capsizes if the line snaps tight: ease over crests, keep the raft ahead, and have its passenger bail.

## 5. Camera

**Third person throughout, for now** (owner's choice, mock-up F). The owner has not seen survival played yet, so the camera is built to be switchable, with a first-person mode kept working behind a debug key. Decide for good on the grey-box raft.

- The camera takes the raft's rise and fall but only about 25% of its roll. Adjustable field of view and camera shake.
- It pulls in close for fine work (hammering, fishing) and out when something is on the horizon.
- Every attack from behind has a sound, a crew shout and a bumping board, starting 1.5 s before it lands.

## 6. Islands

Several islands per run, met in a different order each time. Small ones (about 40 m) are a five-minute stop with one idea each: a spring in a cave, a crab beach, a hut someone left in a hurry, a lookout rock that shows what lies ahead. Large ones (about 150 m) have **three routes**, shuffled contents and are worth a night. The raft stays where it is beached and can be lost to the tide, so come back for it.

The large island below is the pattern. Any large island can host a beacon, and the raft can be relaunched from every one.

**Day (3:30).** Run, climb, swim and dig.

- **Wreck cove:** timber and tools; a tide that rises towards night.
- **Jungle and spring:** water, fruit, snares; wild boar that charge in straight lines.
- **Bluff and sea cave:** the best view and old pirate cache; needs climbing or blasting.

**Building:** carry a piece, set it on a faint outline, hammer or tie it. Five pieces only: fire, barricade, snare, shelter, platform. No crafting screen: hold a fish over the fire and it cooks.

**Night (2:15).** Fire is the heart of camp: feed it, because its light is the safe area.

| Threat | Behaviour | Answer |
|---|---|---|
| Giant crabs | Come in threes, steal cargo rather than kill | Kick, net, flip with an oar |
| Boar | Charges barricades | Sidestep it into a snare |
| The lights (if the Bell was taken) | Lantern glows ride the rising tide up the channels towards the Bell; fires dim and ropes loosen near them. Only ever light under water | Dam or divert channels, relight fires, ring for a moment's calm |

Without the Bell, a rain squall attacks the fire instead. Crew secrets are played here too: hammer while Oda talks, sit the night watch with Pip.

### Ways off and the five endings

The island has two projects, **beacon** and **raft**. No prompt ever offers a choice.

| Ending | What must be true | What the player does |
|---|---|---|
| **1. Picked Up** (unresolved) | Reached the island | Haul fuel up the bluff, build the beacon, keep it lit through a storm, paddle out through the surf to the sail |
| **2. Captain of Nothing** (unresolved) | Has the Bell, left all three crew | Same beacon and paddle, with the Bell aboard; then ten seconds of control on the stranger's sinking ship |
| **3. The Captain Stays** (resolved) | All three crew on the raft, Wren not | Cut the mooring line from the deck side, swim down to the hold, grip the clapper about 20 s (hold or toggle) while the ship goes under. Letting go tolls |
| **4. Let It Go** (resolved) | Bell and two crew on the island | Patch, launch and paddle the raft to deep water where the lights gather; roll the Bell over; cut its rope before it drags the raft down |
| **5. Upside Down** (resolved, true) | Oda, Doc and Wren on the raft, Pip in the Bell, Biscuit collected | Tip the Bell off the rail mouth up, tow it through the storm without a capsize, then all four carry it up the beach |

- The raft's own mooring line serves as the tow rope if no coil was saved.
- With no lit beacon and no Bell, the current turns a refloated raft back.
- Failing one project leaves the other open. If the captain collapses, the Bell tolls.
- **Open questions for the story:** what ending follows the beacon with the Bell *and* crew aboard, or sinking the Bell with fewer than two crew? Until answered, the first plays as ending 1.
- **The First Night** reuses the island: no crew, no threats, three hats in the surf, and one rope that responds.

## 7. Reading the body, not the bars

Hunger empties over about 21 minutes, thirst over 14; from the start of a voyage thirst is first felt after about five. Three stages each: fine, worn, desperate. All numbers are in `BodyRules` (`Sea/Leg/BodyState.cs`), the rules in `BodyMind.cs`. Try switch: "nohurt".

| State | Third person | First person (if ever used) | Felt in play |
|---|---|---|---|
| Thirst | Cracked lips, cough | Dry swallow, rasping breath, heat shimmer | Shorter sprint; later, aim sways |
| Hunger | Hand to stomach, slumped shoulders | Stomach growl, hands tremble at rest | Weaker throw; slower hauling |
| Injury | Limp, held arm, bandage | Torn, stained sleeve; uneven step sound; bandaged hand | Slower move |
| Cold | Shivering, dripping coat | Pale shaking fingers, visible breath, wet cuffs | Shaky aim until warmed |
| Critical | Colour drains, sound dulls | The same, plus heartbeat and narrowing view | 20 s to get food, water or help |

Either one alone weakens but brings nobody down. Crew show the same signs and reach for supplies. Supplies are visible too: the cask's water level shows between its staves.

### Falls, going down, getting up

| Fall, from the highest point to where they land | On rock, wood or grass | On sand |
|---|---|---|
| under 3.2 m | nothing | nothing |
| from 3.2 m | a hard landing, the knees give | from 4.4 m |
| from 5 m | a limp, an arm held | from 6.2 m |
| from 8 m | down | from 9.2 m |

Each metre of water takes 4 m off a fall; 0.95 m deep takes all of it. The leap off the ship never hurts.

- **Hurt again while limping is down.** So is being parched and starved together for 20 seconds. A shark's bite is a limp; a crab's pinch only counts when there are three within about a minute. A limp takes four minutes, two when well fed, one with rum as well, half a minute bandaged from Doc's bag.
- **Down:** they lie there for as long as they like and can look round. Nothing hurts them there, and the sea carries them in.
- **The friend beside them chooses by the button:** Use held, and they are shaken and slapped; the leak's button held, and they get it on the face. Either takes 5 s and does the same good. With Doc's bag, Use is smelling salts: 3 s, and hardly a limp after. Letting go stops it. Pressed on the way there and held, it begins as soon as they are beside them. Doc on the raft does it by himself. Nothing is lost.
- **By oneself:** hold Grab after 4 s. Weak for four minutes, two when well fed, and two times in three something has been at what lay near: tide, gulls, crabs, wild pig, monkey, rats, wind, or it rolled into the pool. One thing, never one the raft can't do without. Food may be eaten; the rest lies up to 14 m off, and marks lead there.
- **The end:** both down at once, or alone and down again before being over the last time.
- **A leak:** its own button, always, except parched. Longer after much drinking. Puts out a fire of one or two logs. `BodyRules.ParchedIsDry = false` takes the exception away.
- Cold has its place in the same rules and is off until there are nights.

**Help on screen:** first-time hints (button plus two or three words, gone once learned) and a small icon when hunger, thirst or cold becomes a problem, on by default. See `quality-bar.md`.

**Otherwise the HUD is:** a small aim dot when aiming, one button icon near usable things, a soft edge marker for an overboard crew member, and an optional pocket-watch clock on the ship. Settings cover the watch, body-state icons, subtitles, colour-blind patterns and camera shake.

## 8. Controls

Everything can be remapped. Icons switch instantly to the last device used.

| Action | Keyboard / mouse | DualSense |
|---|---|---|
| Move / swim | WASD | Left stick |
| Camera | Mouse | Right stick |
| Sprint | Left Shift | L3 (toggle) |
| Jump, vault, climb | Space | Cross |
| Pick up, use, rescue (hold for long jobs) | E | Square |
| Drop, let go, leave a station | Q | Circle |
| Swap active hand / hold to open coat | Mouse wheel / hold middle mouse | Triangle / hold Triangle |
| Aim (throw, spear, net, pistol) | Right mouse | L2 |
| Throw, strike, use held item | Left mouse | R2 |
| Brace; duck when no rail is near | Left Ctrl | L1 |
| Whistle at a job / hold to call all | F | R1 |
| Steering oar | A / D | Left stick left / right |
| Haul or ease sail (at oar) | W / S | R2 / L2 |
| Paddle left / right | Left / right mouse | L2 / R2 |
| Hold plank / hammer | Hold right / tap left mouse | Hold L2 / tap R2 |
| Fish: pull / reel | Move mouse / hold left mouse | Right stick / hold R2 |
| Look at own hands (first person) | T | D-pad left |
| Take a leak; held beside a friend who lies there, on their face | P | D-pad left |
| Change view, if both ship | V | D-pad up |
| Skip a seen moment | Hold Space | Hold Cross |
| Hint for what you face | H | D-pad down |
| Pause | Esc | Options |

Pad aim gets gentle target magnetism. Taps can become holds, and holds can become toggles.

### Optional DualSense extras

Each has a sound or picture equivalent, and the game must play fully as a plain gamepad on USB and Bluetooth.

- **Haptics:** a side-weighted creak before a roll, fish nibbles.
- **Lightbar:** sea blue, amber by fire, sick green when the Bell stirs.
- **Adaptive triggers:** R2 stiffens for heavy throws and fighting fish; L2 fights back when bracing.

PC support varies. Triggers and fine haptics will probably need a plug-in or Steam's controller support, and may be USB-only. Test on real hardware before promising any of it.

## 9. Voice

The owner may record lines. The 60 lines in `story.md` (twelve per character) are the first script.

| Priority | Trigger | Cooldown |
|---|---|---|
| 1 | Shark, crew overboard, Biscuit's direction call | 8 s per trigger |
| 2 | Countdown marks, storm arriving | Once per mark or storm |
| 3 | Rescued, abandoned, near an ending | Once per person per run |
| 4 | Picking up junk, story object near its owner | 15 s; one on the ship per 10 s |
| 5 | Hunger, quiet talk | 45 s |

- One speaker at a time. A higher priority interrupts at a word break; a lower one is dropped, not queued.
- No line repeats until that pool is used up. Danger sounds always win, and no bark is the only warning.
- Ship lines run under 2 s. Always subtitled.
- **Recording:** same quiet room and microphone distance, uncompressed WAV, three takes per line, one file per line (`pip_storm_01`). Try rough takes in the game before polishing.
- First batch: Wren, Pip and Biscuit's countdown, junk, rescued and abandoned lines, 18 in all.

## 10. Scope and milestones

### Milestone 1: first playable, ship phase only

- One ship with every zone in `ship-v2.md`, simply dressed; full 60 s clock, tilt, flooding and mast fall
- Movement, carry, throw, brace; the 27 things listed in `ship-v2.md`, the Bell among them, with shuffled places
- One rescue (Pip: the catch is the best test of feel), Biscuit as audio only
- Third person only, both control schemes, quick restart, one sinking variant
- Ends on the raft with a **haul shot**: camera orbits what you saved

**Pass test:** five newcomers each choose to play three times in a row, and none asks which button throws. If not, fix it first.

### Later milestones

| Milestone | Adds | Pass test |
|---|---|---|
| **2. Raft** | Open sea with drifting finds and one wreck to dive. Boards, steering, patching, fishing, one shark, storm, all crew, 24 items, 5 combinations, ending 3 | Two different hauls feel different within a minute |
| **3. Islands** | Two small islands and one large, day and night, crabs and lights, crew secrets, beacon, endings 1 and 5, all 40 items | Players choose to sail on after the first island, with no text explanation |
| **4. Whole game** | Endings 2 and 4, The First Night, sinking variants, story scenes, polish, accessibility, DualSense extras | New players finish a run and start another |

### Cut in this order

1. Adaptive triggers, detailed haptics
2. Boar, then the rarest item tricks (cut the item, never leave it as a prop)
3. Sinking variants beyond two
4. The playable stranger's ship in ending 2 (keep the beat, shorten it)
5. Free placement (use fixed spots)
6. First-person mode

**Never cut:** the 60 seconds, throwing, items that carry over, real-time survival.

### Honest risks

| Risk | Why it matters | Plan |
|---|---|---|
| **Three games in one** | Ship, raft and island each need their own mechanics, art and tuning. The likeliest way to fail | Same carry, throw and strike verbs everywhere |
| Animated-film look | Characters, water and faces cost most | Few characters, one lighting style; test early |
| Forty items | Each needs a model, two uses and hand animation | Reuse a few grips: swing, pour, throw, tie, wear. Add in batches |
| Open sea can be dull | Long empty stretches kill pace | Something on the horizon every 2-3 minutes; test on the grey-box raft first |
| Physics on a tilting ship | Jitter feels unfair | Fake it: animated ship, scripted slides for large cargo |
| Raft on waves | Characters slipping, camera sickness | Simple calculated waves, characters parented to the raft |

**If only one part can be excellent, it must be the ship.** One great phase is a releasable small game; three average ones are not.
