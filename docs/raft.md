# The raft wears, and can be mended

On only together with making things by hand (`LegMore.Making`). Nothing about it is ever written on the screen: it is seen, heard and felt.

## What goes wrong
| What | Looks like | Comes from | Does |
|---|---|---|---|
| Lashing, six of them | frays, then two loose ends | time afloat; a hard knock | loosens the logs beside it; she lists and rows slower |
| Log, twelve places | scratched, cracked, a piece out | shark, rocks, a parted lashing | opens a leak at that corner; she lies lower |
| Leak, four | weeps, then wells up | a cracked or missing log | fills her |

## The logs grow old
Seconds afloat until a log is grey, dark and soft, and mossy: about 420, 840 and 1260, some sooner than others; after 1700 it gets no worse. On a raft of nothing but the oldest logs things go three times as often (`RaftMind.Tired`). A log that is dark or older, or has a leak open beside it, can be changed on the sand: stand aboard with driftwood and hold Use, five seconds, half that with Oda. What was broken on the old log goes with it, and so do the leaks beside it. A raft whose logs have all been changed is as good as new.

Full of water she lies awash, lists, and answers the paddle at about a third of her best. A weeping leak alone never gets her more than a third full. On the sand the water runs out in a minute and nothing gets worse; with nobody aboard she waits. Sand never hurts her. A rock does from 0.7 m/s: a scrape, a crack from 1.25, a piece out of her from 2.3.

## Mending
Hold Use at the damaged place with the thing in hand. Alone or two at once, afloat or on the beach.

| With | Mends | Lasts for |
|---|---|---|
| rope | a lashing | 4 to a coil |
| driftwood | a log, lashed on | used up |
| hammer, with driftwood or a saved plank | a log, for good or nearly | the wood is used up |
| tar | a leak, or a crack | 5 to a bucket |
| sailcloth | a leak, roughly | 3 |
| tar and sailcloth | the two worst places within reach, well | one of each |
| Pip's pillow | a leak, for 210 s | comes out by itself, or when the leak is tarred, and lies with the cargo again |

While his pillow is in a leak Pip hugs his knees and looks round at it, over the shoulder that is nearer to it (`PipSad`, clips `sad…` and `sad_left…`). From the first seat the leak on the starboard quarter is right beside him; neither clip looks there, and he just sits. From the third seat that same leak is 50° off where the clip looks, which is the poorest fit still used. Each PC works it out from the seat and the leak; nothing is sent. Checked for two with `DuoTests pip 0 3`.

With Oda sitting aboard it takes half as long and holds as well as nailed work. The book learns each way once it has been done.

## Bailing
Hold Use while there is water on the boards: a potful at a time with the pot in hand, cupped hands with nothing in them. A scoop takes a share of what stands in her, so the deeper the water, the more goes out. With somebody at it she comes to rest at some depth instead of filling. A pull at it lasts under two seconds and goes on for as long as the button is held.

## Losing her
From a running leak that nobody touches it takes five and a half minutes at the least; from four at once, three minutes and a bit. Awash she holds for another 90 s. Then she is gone, and all her cargo and stores with her. It goes dark, and both captains wake on the nearest beach with what was in their hands. What was in their pockets is lost like the cargo, and may wash up. They are hungry, thirsty and limping. The crew come ashore too. What is in the notebook stays.

Three to five of the lost things wash up around there, the first after 45 s, then one about every 80 s; never the Bell. Two pieces of driftwood come in within the first 35 s.

## Building another
No menu and no outline. Everything is done with what is in the hands, by holding Use.

1. Carry driftwood to the water's edge and lay it down. The first log says where she will lie, bow out to sea.
2. Lay the next beside it, on either side, up to seven.
3. Tie each to the next at both ends, with rope or vine rope: one knot at a time, four to a coil. Two vines make a rope, and vines grow again.
4. Three logs that hold together float. Push off. What isn't tied stays on the sand.

| Logs | Knots | Carries |
|---|---|---|
| 3 | 4 | 2 people, next to no cargo |
| 5 | 8 | 4 people |
| 7 | 12 | 6 people |

A raft of logs rows at 65 to 84 % of the ship's raft, fills when she has too much on her, and wears 1.4 to 1.9 times as fast. She is mended like the other one. Nobody is left behind: she can't be pushed off until there is room for all who are ashore.

Two logs with one end tied are finished before rope goes to any others, and the next pair is begun beside logs that hold already (`RaftFrame.Next`), so one coil always makes three logs float. Until then the other knots are not offered. Two captains can tie two knots at once, one at each end. With Oda beside her each knot takes half as long; she kneels at the next one by herself.

Alone, by a captain who makes no mistake and knows where everything lies, the smallest raft takes 81 to 142 s from waking (12 islands, `PaddleTests build`), 72 to 132 s with Oda on the same islands. A person will need longer. Two captains against one, both walking the same way on the same 12 islands (`DuoTests build 0 12`, a quicker walker than the one above, so only compare these two with each other): one takes 56 to 72 s, 69 in the middle; two take 37 to 57 s, 46 in the middle, with vines back after 45 s. With four logs lying there and one coil, as when both lay a log at the same moment, two took 36 to 49 s on 5 islands (`DuoTests build 0 5 four`); before the rule below, one such raft took 271 s. On 40 islands there was a place to build within 6 m of every one of 320 places to wake (`PaddleTests build where`), and breaking up on any side, at any distance and pointing any way always ends on a beach (`PaddleTests build wake`).

`RaftFrame` is made so that the raft of a captain left behind, two rafts lashed into one, and a wider ship's raft can use it later (`docs/later.md`). None of that is there yet.

## How long she lasts
`tools/tests/raft`, 2000 rafts of each kind, legs of 200 to 260 s afloat. How often each kind meets a rock or a bite, how soon they see to a leak and how much they bail are guesses, not measured from play.

| Captains | Earliest loss | Lost by leg 5 / 6 / 8 / 12 / 30 |
|---|---|---|
| careful | leg 6 | 0 / 0 / 1 / 3 / 9 % |
| average | leg 4 | 0 / 2 / 18 / 51 / 78 % |
| average, with Oda | leg 6 | 0 / 0 / 1 / 5 / 32 % |
| never mend | leg 3 | 100 % from leg 5 on, 17 % by leg 3 |

Never on the first crossing. The pace is `RaftMind.Every`, `Tired` and `Fills`. It no longer hangs on how much a scoop holds: with 30 % less bailing careful captains lose 8 % by leg 12 and average ones 72 %, with 40 % more 0 % and 30 %.

## Where it is
`RaftState` how she is, `RaftMind` what makes it worse, `Patch` the mending, `RaftHarm` how it looks, `RaftFrame` what she is built of, `Build` the laying, tying and bailing, `LogRaft` how that looks, `SessionRaft` the word to the other PC (message 23, five times a second). The pieces: `tools/art/island/raftmend.py`.
