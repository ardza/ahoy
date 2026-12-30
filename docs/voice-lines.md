# Recording the voices

There are 55 short lines, about half an hour's work. The game runs without them: each line shows as a subtitle until you record it, and starts playing as soon as its file is in place. Do a few, play, do a few more.

**Change any wording that doesn't sound like something you would say.** These are a starting point. If a line comes out differently and it feels right, keep the take, and update the words in `docs/story.md` so the subtitle matches.

## Setting up

1. A phone is fine. Pick the smallest, softest room you have: a cupboard full of coats beats a big empty room.
2. Turn off fans, fridges and notifications.
3. Hold the phone a hand's width from your mouth and slightly to one side, so your breath misses it.
4. For shouted lines, step back an arm's length. Turning your head away a little also helps.
5. Before the first line, record five seconds of the room with nobody talking. Leave a second of silence at both ends of every take too.

## Getting a good take

- Do it standing up. For the captain, run on the spot for ten seconds first. The lines should sound like they are getting in the way of breathing.
- Picture who you are talking to and what is in front of you, then say it to them.
- Do three takes of each and don't listen back until the end. The second or third is usually the one.
- Leave the stumbles, breaths and swallowed words in. Being hard to hear for half a second is fine, because the subtitle is there.
- Don't put on a pirate voice. Don't do a parrot voice either; that is added later.

## Putting them in the game

1. Name each take as in the table and save it as a wav, for example `wren/throw_good_1.wav`. m4a and mp3 from a phone also work if ffmpeg is installed.
2. Clean them up (removes hiss, trims silence, evens out the loudness). This does a whole folder and keeps the names:

   `python3 tools/audio/clean_voice.py my-recordings Assets/Resources/Audio/Voice`

   Anything in a folder called `biscuit` gets the parrot treatment. Add `--effect shout` to put one file far away in the wind, or `--effect underwater`, or `--effect none` to leave a voice alone.
3. Play. Extra takes are welcome: add another line to the table in `docs/story.md`, run `python3 tools/audio/voice_lines.py`, and the game will pick between them without repeating itself.

## The lines

Several lines for the same moment are alternatives. The game picks one, so they don't need to follow on from each other.

### Wren

Starts sure, then talks themselves out of it. Close to the microphone, short of breath, never performing.

| # | Say | When | File name |
|---|---|---|---|
| 1 | "She's going. Raft's off the port side, move!" | The clock starts. The ship has just been hit. | `wren/countdown_60_1.wav` |
| 2 | "Right. Right. What do we need?" | The clock starts. The ship has just been hit. | `wren/countdown_60_2.wav` |
| 3 | "Half gone. Come on." | Half the time is gone. | `wren/countdown_30_1.wav` |
| 4 | "Leave it. Leave it, go." | Ten seconds left, and there is still something tempting to grab. | `wren/countdown_10_1.wav` |
| 5 | "Why have I got this?" | You have picked up something useless and you know it. | `wren/junk_1.wav` |
| 6 | "No. Fine. It's coming." | You have picked up something useless and you know it. | `wren/junk_2.wav` |
| 7 | "There you are." | You lift the Bell. | `wren/grab_bell_1.wav` |
| 8 | "It's warm. Why is it warm?" | You lift the Bell. | `wren/grab_bell_2.wav` |
| 9 | "Move, move!" | The mast is about to come down on the captain. | `wren/mast_warning_1.wav` |
| 10 | "Let go! I'm right here, let go!" | Pip is hanging in the rigging and has to let go. | `wren/pip_leap_1.wav` |
| 11 | "Got you. Raft. Run." | The captain has just caught Pip. | `wren/pip_catch_1.wav` |
| 12 | "Good. Next." | Something you threw landed on the raft. | `wren/throw_good_1.wav` |
| 13 | "Stay there." | Something you threw landed on the raft. | `wren/throw_good_2.wav` |
| 14 | "No, no..." | It went in the sea. | `wren/throw_miss_1.wav` |
| 15 | "Damn." | It went in the sea. | `wren/throw_miss_2.wav` |
| 16 | "Hold on!" | A big wave is about to hit. | `wren/wave_1.wav` |
| 17 | "Big one, grab something!" | A big wave is about to hit. | `wren/wave_2.wav` |
| 18 | (breath knocked out) | The captain is knocked flat. | `wren/stumble_1.wav` |
| 19 | "Up. Get up." | The captain is knocked flat. | `wren/stumble_2.wav` |
| 20 | "I'm on. I'm on, cut it loose." | Made it onto the raft. | `wren/aboard_1.wav` |
| 21 | "All right. We can live on that." | Looking at what you saved. There is enough. | `wren/haul_good_1.wav` |
| 22 | "Is that all of it?" | Looking at what you saved. There is not enough. | `wren/haul_poor_1.wav` |
| 23 | "I was just..." | The same night starts again. | `wren/restart_1.wav` |
| 24 | "Same rain." | The same night starts again. | `wren/restart_2.wav` |
| 25 | "All right. Again." | The same night starts again. | `wren/restart_3.wav` |

### Biscuit

A parrot. Repeats what he has heard, without understanding it. Say it in your own voice; the parrot is added afterwards.

| # | Say | When | File name |
|---|---|---|---|
| 26 | "Sixty!" | The clock starts. The ship has just been hit. | `biscuit/countdown_60_1.wav` |
| 27 | "Thirty! Raft! Raft!" | Half the time is gone. | `biscuit/countdown_30_1.wav` |
| 28 | "Ten! Nine! Eight, jump, jump!" | Ten seconds left, and there is still something tempting to grab. | `biscuit/countdown_10_1.wav` |
| 29 | "Spoon! Captain saved a spoon!" | You have picked up something useless and you know it. | `biscuit/junk_1.wav` |
| 30 | "Put it back." | You lift the Bell. | `biscuit/grab_bell_1.wav` |
| 31 | "Again." *quiet, the only time he is* | The same night starts again. | `biscuit/restart_1.wav` |

### Pip

Blunt and stubborn. Scared, and would rather drown than say so. Never pleading.

| # | Say | When | File name |
|---|---|---|---|
| 32 | "Captain! Now!" | Ten seconds left, and there is still something tempting to grab. | `pip/countdown_10_1.wav` |
| 33 | "The mast! It's the mast, get out from under!" | The mast is about to come down on the captain. | `pip/mast_warning_1.wav` |
| 34 | "Don't miss. Don't miss, don't miss..." | Pip is hanging in the rigging and has to let go. | `pip/pip_leap_1.wav` |
| 35 | "Ow. Good. Go." | The captain has just caught Pip. | `pip/pip_catch_1.wav` |
| 36 | "I wasn't stuck." | You have just landed on the raft, safe, and are not making a fuss of it. | `pip/rescued_1.wav` |
| 37 | "My hands wouldn't open." | You have just landed on the raft, safe, and are not making a fuss of it. | `pip/rescued_2.wav` |
| 38 | "Got it! Send another!" | Something you threw landed on the raft. | `pip/throw_good_1.wav` |
| 39 | "It's floating! I can nearly..." | It went in the sea. | `pip/throw_miss_1.wav` |
| 40 | "Is that everyone?" | Made it onto the raft. | `pip/aboard_1.wav` |
| 41 | "I can fish. I've seen people fish." | Looking at what you saved. There is not enough. | `pip/haul_poor_1.wav` |

### Oda

Gives instructions.

| # | Say | When | File name |
|---|---|---|---|
| 42 | "Captain. Here. Take the handle." | The captain has come down to you at the pump. | `oda/oda_found_1.wav` |
| 43 | "It'll hold a minute. Go." | You let go of the pump and make for the raft. | `oda/oda_go_1.wav` |
| 44 | "Good. I'm away." | You let go of the pump and make for the raft. | `oda/oda_go_2.wav` |
| 45 | "Who tied this?" | You have just landed on the raft, safe, and are not making a fuss of it. | `oda/rescued_1.wav` |
| 46 | "Go and look about. I'll see to her ropes." | The raft lies on the beach and she has just stepped off. | `oda/oda_ashore_1.wav` |
| 47 | "I've this end. You lead." | The captain has picked up something too heavy for one, and she takes the other end. | `oda/oda_lift_1.wav` |
| 48 | "Mind the stones." | The captain has picked up something too heavy for one, and she takes the other end. | `oda/oda_lift_2.wav` |
| 49 | "Straight on. I'm with you." | The captain has picked up something too heavy for one, and she takes the other end. | `oda/oda_lift_3.wav` |
| 50 | "Hold her there. I'm coming." | The captain wants to push off while she is still ashore. She is already running. | `oda/oda_back_1.wav` |
| 51 | "Wait for me, Captain." | The captain wants to push off while she is still ashore. She is already running. | `oda/oda_back_2.wav` |

### Doc

Polite because he is frightened.

| # | Say | When | File name |
|---|---|---|---|
| 52 | "Captain. One moment, I'm nearly packed." | The captain has found you packing your instruments. | `doc/doc_found_1.wav` |
| 53 | "My bag's below, by the beds. If you're passing." | The captain has found you packing your instruments. | `doc/doc_found_2.wav` |
| 54 | "Yes. Yes, all right. I'm going." | A hand on your shoulder: time to leave. | `doc/doc_go_1.wav` |
| 55 | "Is anybody hurt? Let me see." | You have just landed on the raft, safe, and are not making a fuss of it. | `doc/rescued_1.wav` |
