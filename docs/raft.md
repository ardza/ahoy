# The raft wears, and can be mended

On only together with making things by hand (`LegMore.Making`). Nothing about it is ever written on the screen: it is seen, heard and felt.

## What goes wrong
| What | Looks like | Comes from | Does |
|---|---|---|---|
| Lashing, six of them | frays, then two loose ends | time afloat; a hard knock | loosens the logs beside it; she lists and rows slower |
| Log, twelve places | scratched, cracked, a piece out | shark, rocks, a parted lashing | opens a leak at that corner; she lies lower |
| Leak, four | weeps, then wells up | a cracked or missing log | fills her |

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

With Oda sitting aboard it takes half as long and holds as well as nailed work. The book learns each way once it has been done.

## Losing her
From a running leak that nobody touches it takes six minutes at the least. Awash she holds for another 100 s. Then she breaks up: it goes dark, and both captains wake on the beach with what is left of her. Half the cargo lies along the shore, and she can be made whole again.

## How long she lasts
`tools/tests/raft`, 1500 rafts of each kind, legs of 200 to 260 s afloat. How often each kind meets a rock or a bite is a guess, not measured from play.

| Captains | Earliest loss | Lost by leg 5 / 8 / 12 / 30 |
|---|---|---|
| careful | leg 15 | 0 / 0 / 0 / 2 % |
| average | leg 10 | 0 / 0 / 1 / 37 % |
| never mend | leg 4 | 2 / 75 / 99 / 100 % |

Never on the first crossing. The pace is `RaftMind.Every`.

## Where it is
`RaftState` how she is, `RaftMind` what makes it worse, `Patch` the mending, `RaftHarm` how it looks, `SessionRaft` the word to the other PC (message 23, five times a second). The pieces: `tools/art/island/raftmend.py`.
