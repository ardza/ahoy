# Recording the voices

There are <!-- COUNT --> short lines, about half an hour's work. The game runs without them: each line shows as a subtitle until you record it, and starts playing as soon as its file is in place. Do a few, play, do a few more.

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

<!-- LINES -->
