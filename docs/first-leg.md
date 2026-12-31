# The first leg: what comes after the haul

A short playable stretch past the ship, for one captain or two. The owner asked for "the ship thing and a little bit more". The ship build must stay as good as it is without this: everything here sits behind `OpenSea.Enabled`, and off means exactly today's game.

## What you do

1. The haul screen gets one more choice, **Set sail**. It is there from the first second, counted or not, and whoever was saved, nobody included. Host only when playing together; the friend is taken along.
2. You are standing on the raft in open water, with what you saved, whoever you saved, and your friend. Morning, light wind. The ship is gone.
3. Things from the ship bob nearby: a cask, a crate and one thing you left behind. Paddle to them and pull them in.
4. A small green island is in plain sight. Paddle there, run onto the beach, step off and walk about in the ordinary third-person way.
5. Ashore: drink at the spring, pick fruit, gather driftwood. Carry on for as long as you like, then push off again.
6. It ends when you choose to stop (pause menu, back to the title). Nobody can die in this leg.

### More to do ashore (asked for by the owner), in this order

Each is finished and checked before the next is begun. A later one that isn't ready is left switched off; it never holds up the rest.

1. **Washed up from the ship.** Five to seven real things lie about the island, from what this run left behind first: some on the beach, some up the hill, one somewhere that takes finding. They are carried in the arms with the same hands as on the ship, and put on the raft the same way. Big ones make you slow, so two captains split up or make trips.
2. **One up, one down.** (Puzzle for two.) A dozen small cairns stand about on the flat ground, all alike from beside them. From the hilltop, and only from there, pale stones laid in the grass can be seen to draw long lines that cross at one cairn. One captain looks, the other stands where they are told and digs (hold Grab). The wrong cairn is only sand. The right one has a chest: one of the best things left behind, and food. Which cairn it is changes with the island. Alone it can be done by looking, remembering and running down.
3. **Lift each other.** (For two, asked for by the owner.) Not a puzzle but something two captains can always do ashore.
   - Stand by your friend with empty arms and hold Grab: they go up on your shoulders. You walk, slowly; they look about and reach. They come down when you let go, or whenever they press Jump, so nobody is ever held against their will.
   - From up there they can **pick what is out of reach**, such as coconuts high in a palm, and **jump up onto a ledge** too tall to jump from the ground.
   - From the top, hold Grab on the friend below to **pull them up** after you.
   - The island has coconut palms, and one flat-topped rock with something worth having on it, plainly in view from the path. Alone, a few coconuts lie fallen, and a crate or cask carried to the rock is enough to stand on.
   - It must look right on both PCs, never push anyone through the ground, and let go cleanly if either leaves, falls in, or gets on the raft.
4. **Hold the rope.** (Puzzle for two.) A heavy timber hatch lies over a stone store dug into the hillside, with a rope over a post some metres off. Hold Grab on the rope and lean: the hatch lifts, and stays up only while it is held. The other goes in, and can pass things out. Letting go lowers it slowly; it never drops on anyone, and someone shut in can always push it open from inside, just slowly. Alone, or to free both captains' hands, something big or heavy can be set on the rope's end to hold it. There is more inside than one pair of arms can take.
5. **The fire.** A ring of stones on high ground in view of the beach. Driftwood is carried to it a piece at a time and the pile grows. When it is big enough, hold Grab to light it: a tall blaze and smoke that can be seen from the raft. This is the island's goal, and more fun shared.
6. **Crabs.** Three come out of the sand for the cargo on the raft, one thing each, and carry it to their pile. A boot sends one off and it drops what it has; whatever reaches the pile can be fetched back. Nobody is hurt. They come only once the captains have had a good while ashore, and again now and then.

The two puzzles take their spirit from walking games made for friends: each captain sees or holds something the other can't, and they have to talk. The puzzles themselves are ours; none is taken from another game. They reward, and never block: the voyage goes on without them, and nobody alone is ever locked out.

Nothing explains any of it. The things are there to be seen and tried.

Left out on purpose, for later: sharks, storms, night, diving, the boar, raft damage, building, the recipe book, saving, the once-only finds. The rules for them exist; they are held off here, not deleted.

## How it feels

- Same captain, same camera, same buttons as on the ship. Move, jump, Grab. No aiming, no new modes to learn, no pop-ups, counters or explanations.
- **Paddling:** stand near an edge of the raft and hold Throw (left mouse, R2). With the oar in hand it works from anywhere aboard: the captain walks to the nearest edge. Whatever else was in the hands is laid with the cargo and is back in the hands afterwards; a mere tap with something in hand does nothing. Aboard at sea nothing is ever thrown without aiming first, and Grab only ever takes, at once. The captain kneels and paddles on that side, in a steady stroke. Paddling on the left turns her right. It must be possible for one captain to go straight without running from side to side: the stick or movement keys choose forward, turning or back while the button is held.
- **An oar** is about 20% faster than a bare hand. **Two captains** paddling the same way go about 45% faster than one, and straight if they sit on opposite sides. This is the best thing in it for two, so it has to be smooth.
- **Pulling in:** near something afloat, the ordinary Grab prompt. An oar reaches further, a rope further still.
- **Falling in** costs nothing but a wet captain: swim back and climb on, as at the ship. The raft can never be lost.
- Hunger and thirst move slowly and show in the body and as a small sign when they start to matter; what they do, falls and going down: `docs/gameplay.md`, section 7. Eating and drinking are the ordinary Grab on the cargo.
- The crew sit where they sat, and stay with the raft. Except Oda, who gets off and helps: see `docs/crew.md`, Oda ashore.

## Rules for the code

- `Voyage` stays the one truth, stepped by the host or the solo player. The guest never steps one.
- A new `RunState.Sea` comes after `Haul`. Nothing on the ship ticks, makes sound or collides in it. Restart and title work from it and put the ship back as it was.
- What the friend's PC needs is one plain struct, `LegState`, and what a captain asks for is one plain struct, `LegAsk`. Both live in `Assets/Scripts/Sea/Leg/LegState.cs`, know nothing of Unity objects, and are the only things that cross between the sea and the net:
  - `LegState`: seed, voyage time, raft place, speed, heading and turning, stores, needs, the pieces afloat, the island's spots used up.
  - `LegAsk`: paddle side and direction held, reach piece n, use island spot n, eat, drink, push off.
- Both captains' asks are added up by whoever steps the voyage. Two asks for one piece: the first gets it.
- Anything random comes from the shared seed, so island and finds are the same on both PCs without being sent.

## Models

In this order, same look as the ship's: `isle_palm`, `isle_palm_bent`, `isle_boulder`, `isle_bush`, `isle_fern`, `isle_fruit_bush`, `isle_spring`, `isle_driftwood`, `sea_cask`, `sea_crate`, `sea_plank`. No stand-in boxes may be left in view in this leg.

## Before it is switched on

- All existing checks still pass, with it on and off.
- Pretend captains, one and two, on a bad line: reach the pieces, land, use the spots, push off, go back to the title, start the ship again. Both PCs agree throughout.
- One captain can always reach the first island by paddling, in about two to four minutes, from any seed.
- An independent read of the code.
- Unity itself has only ever been seen on the owner's PC. Until it has run there, say so.
