# The shark

Design accepted and playable in code, behind its switch, with its model and clips (`SharkBody.cs`). `LegShark.cs` is its mind and the rules, `SharkRig.cs` puts it in the world, `LegHurt.cs` is being hurt, `SharkMemory.cs` keeps its scars from one evening to the next on the host's PC. To switch it on: `LegMore.Shark` in `OpenSea` (alone and for two) and `Swing.AtStart` in `CaptainStrike.cs`; without the second nobody can hit it. `SharkMemory.Always` brings it in every crossing, for trying it out. Still missing: the marks on its skin (they need a shader that reads `shark_marks.png`), being hauled in after going down (she simply comes round on the raft), the crew's looks and words. One shark, always the same one, that keeps coming back until it is killed. Behind a switch (`LegMore.Shark`), off until whole.

Less a fight than a wait. A fin, then nothing, then you know which side and have a moment. No blood, health bars, markers, or music that warns you.

## One visit, 30 to 50 seconds

| | Seconds | Seen and heard |
|---|---|---|
| Fin | 8-12 | 25 m off, then round the raft, closer each time. Crew aboard look after it. Time to stop paddling and take something in hand |
| Under | 4-6 | It goes down, and the sea's sounds drop back. A long dark shape passes beneath the boards, out on the far side, turns out there and faces the raft |
| Bump | 1.5 | A knock from below, and the raft tips towards the edge it will come at. A bump never lies |
| Rush | 0.8 | A bulge of water runs straight at that edge, louder and louder |
| Bite | 1.6 | In the last 0.3 s of the rush its head comes up out of the water. The jaws close on the edge log, and it hangs there and shakes for 1.25 s, letting go and biting again after 0.5 and 1.17 s, and each time the raft jolts, out of the water to behind the fin, its head as high as a captain's waist. The raft dips on that side. Then it slides back in 0.35 s with whatever it takes |

The first go comes at the side where it came out from under the raft, so whoever keeps an eye on it knows. It is one animal in one place: on both PCs it moves no faster than it can swim (9 m/s, 24 in the rush) and can't turn on the spot. The knock only comes once it is in place.

Then it swims round for 3 to 10 s and comes once more, or leaves. Two goes at most. Beaten off, it often leaves; beaten off twice, or missed twice, always. **With two captains** the second go is at the opposite edge, sometimes after only 3 s, so each has to hold a side.

## Hitting it

Face that edge and press Use. The raft is only 3.6 by 3 m, so any edge is a second away: what is hard is which, and when.

**From the moment its head comes up until it slides back, about 1.5 s, every blow that reaches it lands**, with anything, and from 0.45 m further off than the table says, because its head is in over the boards. Whoever looks at the head hits it, from beside it too. Before that, the better weapons already count as it rushes in:

| In hand | Does | From the edge | Counts, before the bite | Ready again after a miss |
|---|---|---|---|---|
| Oar | shoves | 1.3 m | 0.8 s | 0.5 s |
| Shovel | shoves | 1.1 m | 0.7 s | 0.5 s |
| Any other thing | shoves | 0.9 m | 0.45 s | 0.5 s |
| Empty hands: a boot | shoves | 0.9 m | 0.35 s | 0.5 s |
| Harpoon | **wounds** | 1.6 m | 0.6 s | 1.8 s |
| Cutlass | **wounds** | 0.9 m | 0.6 s | 0.35 s |

**Harpoon or cutlass:** the harpoon strikes from where nobody can be knocked in, but after a miss it takes 1.8 s to draw back in. The cutlass needs you right at the edge, where you can be, and gives you a second try.

**Hammering the button doesn't help.** A blow that only hits the water, 0.6 s or more before the bite (with the shovel and the oar a little earlier still), makes it duck: it stays down this time and bites from below, with nothing to hit. A swing only a little too soon costs nothing but the wait, and with the light weapons there is time for one more.

**A hit throws it back** off the boards, 2 m with a shove and 3.5 m with a wound, with a splash, and the raft swings up again.

**Two at one edge:** if a friend's oar lands first, a blade still wounds if it lands before it would have slid back. But the oar sends it off, so whoever holds one does well to let the blade have it.

**Shoving** drives it off for now. It always comes back another time.

**Wounding** does too, and stays. One wound at most in a go, and after one it leaves three times in four. Three wounds kill it, so mostly in three visits, sometimes two.

## It carries its marks

Every hit shows, on both PCs, for as long as it lives, across visits and islands. No counter: you read it off its body.

- **First wound:** a slash along the side. **Second:** a piece out of the fin, so you know it from afar, and it swims a little crooked. Fresh during that visit, pale scars from the next one on.
- **Shoves:** scrapes and bruises, smaller, up to six. They don't count towards killing it.

## Killing it

The third wound. It rolls over and lies still, a dark cloud in the water at most. The sea goes calm, the crew say a few words. It floats alongside for a minute and can be hauled in: 6 s for one captain, 2 for two together. That is six meals.

Then no shark for three islands. Whether another ever comes is one number; if it does, it looks different.

## If it isn't hit, one of these

1. Someone right at that edge is **knocked into the water**, not bitten. It needs at least 5 s to come round to them; climbing back takes about 2.
2. Otherwise it **drags off one thing** from that side, which floats and can be fetched. What nobody fetches, the sea lays on the beach, as it does now. Never the oar, the Bell, or the last food or water.
3. If nothing is there, the raft alone gets it.

**Whichever it was, its teeth leave a mark where it bit.** There are twelve places, three along each edge and 0.75 m apart, and three stages: scratched, cracked, a chunk missing. A bite that isn't beaten off cracks the board at least; one in two takes the chunk at once (`Outright`), and at a cracked place every one does. Scratches come only from bites that were beaten off once the jaws had closed; beaten off before that, it leaves nothing. In three visits and goes of four it wants the side and the place it has bitten worst, as long as there is something left to bite off: it circles a little longer for that, and still goes under so that whoever watches knows the side. With two captains the second go stays at the opposite side. The marks belong to the raft: they stay while she is ashore and pushes off again, and can come along to the next leg. A new game starts with a sound raft. Only to look at for now: she doesn't sink. `RaftWear.cs` keeps them (24 bits) and already knows the worst place, how worn she is all told and how to mend one stage, for sinking and mending with wood and rope later; `RaftMarks.cs` shows them.

**You can see which place it is coming for:** the knock and its sound come from there, she heels towards it, and it rushes in on a straight line to it. Whoever stands at the next place along can still hit it; from the far end of a side only the longest reach does.

She always floats and steers as before. Nothing is lost for good and nobody is stranded.

## In the water, and being hurt

Whoever swims in water deeper than 1.6 m is what it wants. The fin turns to them from at least 20 m, at 5.5 m/s against their 3.6 to 4.6. It bites once and leaves. A friend on the raft can still beat it off as it passes the edge.

- **Bitten: limping.** Each captain for themselves. Runs at 0.7 of the speed, no sprint. Jumping, swimming, carrying, lifting and paddling stay as they are, so no place or puzzle is closed. Shown by walk and breath alone.
- **It always mends**, in 4 minutes: twice as fast when well fed and watered, twice again at rest. A meal takes off half a minute.
- **Bitten while limping, the worst case:** they go down, and are got up by the friend, by Doc or by themselves: `docs/gameplay.md`, section 7. What follows is only what happens with that switched off. One decision in one place (`BadlyHurt`): dark and quiet for 3 s, then they come round on the raft. The friend aboard pulled them in, or the crew, or they lie across the edge. The limp starts again, what they held floats. Nobody dies, nothing starts over.
- **Doc's place:** all mending is one function with a rate and a "treated" mark, for him, his bag and rum to use later. Other ways of being hurt go through the same place.

## When

- Two crossings in three, by the seed (one number), but never a player's very first. While it lives, never two crossings running without it.
- Not in the first 40 s, nor within 40 m of the beach. A crossing takes 122 to 139 s alone, less for two.
- One time in three on pushing off again. Surely, for anyone swimming over deep water longer than 40 s.
- At most two visits in a leg, 4 minutes apart. **Once wounded, three, 2 minutes apart**, and it is sure to come when they push off again: so it can be killed in one evening, by hitting well. It leaves when the raft touches sand and ignores an empty raft. Doing nothing is survivable: it gets bored.

## Two PCs

- The host decides, and says with the bump which edge and the exact time of the bite, 2.3 s ahead. Both PCs show the same rush at the same moment, on a slow line too.
- A hit is judged on the PC of whoever swings. Nothing is taken until it has slid back, 0.35 s after the last moment to hit it, so a guest's hit has time to arrive. On a slower line the hit still counts for up to 0.7 s more, but what it took stays taken.
- Whether a swimmer is bitten is judged on the swimmer's PC, as with barrels now.
- Wounds and scrapes are the host's to count, and belong to the voyage, not to the visit. A guest who comes back is told them.
- The marks on the raft are in `LegState` too, whole every time, so a friend who comes back has them at once.
- About 26 bytes more in `LegState`, two new deeds (Strike, Bitten), and a new protocol version.

## What is needed

`SharkWatch` in `RaftHull.cs` already has the phases, the 1.5 and 0.8 s and the shorter moment for poorer weapons. It gets edges, swimmers and captains.

| Needed | Who |
|---|---|
| **First, and on its own: taking things off the raft at sea.** Until then everyone out there is empty-handed | net: the shared rule. Items: reaching and the prompt |
| Swing on Use, clip and sound, one call at the hit that answers yes or no. From bump to bite, Use strikes for everyone aboard, whatever they hold (agreed) | items |
| Shark, our own: broad, blunt, few big shapes, dark slate over pale. A tall leaning fin with a notch, and old line trailing from it: somebody tried before you. Marks as masks on one texture (slash, scrapes, fresh or healed), and a second, torn shape for the fin. A cracked board to lay on | ship and island artist |
| Cruise, rush, bite and hold, struck, turn under, roll over dead. Captain: limp, hauled in | character artist |
| Fin, knock, rush, jaws on wood, struck, tail slap, the drop in the sea's sound | sound |

**Order:** things off the raft; the shark, hits, marks and stolen cargo; swimmers and being hurt; killing it and hauling it in; cracked boards. The first goes out by itself, the rest is switched on together.

**Checked first:** a thousand crossings with good, middling and hopeless captains, one and two, on every kind of line. The PCs agree, nothing is lost or doubled, nobody is stuck in the water or bitten twice in a visit. Simulated so far, with a guess at how quick people are: a middling captain beats off a go about 8 times in 10 with an oar, 7 to 8 with a blade, 5 to 6 with a boot; one who hammers away, never. Over five legs a middling captain alone with a blade kills it in about 7 evenings of 10. In every crossing meant to have it, it got as far as a first go. With two whole PCs (`tools/tests/duo`, `shark 0 12`): both see the same rush within a fifth of a second and the same wounds and scars, it dies of the third wound and gives its meat once, nothing it drags off is lost, and whoever leaves and comes back finds the same marks. Not tried in Unity yet. Whether it frightens, only the owner can say.

**Not now:** several sharks, bait, the pistol, storms, night, losing boards. When this is switched on, `docs/first-leg.md` must change: it says falling in costs nothing and nobody is hurt.
