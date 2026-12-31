# Trailer

A cinematic one, not gameplay. Rendered from the game's own models outside the game. Story agreed with the owner; storyboard first, once 0.99 is out.

54 seconds, sixteen shots (`tools/art/trailer/film.py`, the moments to the frame in `timing.json`):

1. Black. Creaking wood. The captain asleep at the desk, a lantern swinging.
2. Lightning. A huge wave over the ship: one long smooth lip with spray blowing off it.
3. An eye opens.
4. The cabin door flies open and the captain bursts out onto the deck, into the rain.
5. The crew running, a barrel loose. The captain is already there.
6. **The mast breaks** (the owner's wish: right before the leap, and big). Lightning strikes it. A crack runs up the wood, close. Ropes part one after another. Everybody looks up and a shadow crosses them. It leans, slow and enormous, against the lit sky, sail tearing.
7. The captain runs along the deck. The mast comes down behind, across the ship, through the rail and into the sea. The planks break up under the last steps, and the push-off is the moment her back breaks: the great wave from shot 2 falls on her, the halves tilt apart, the cabin goes dark. The leap, with empty hands. Slow motion; the roar cuts out to silence in mid-air. Approved by the owner.
8. Morning, flat sea, a tiny raft. All of them stare at what was saved: a spoon. It is the first time we see it.
9. A fin slides in close to us. One after the other they notice: eyes, head, shoulders, the captain last. They stare, nobody moves. Black. AHOY.

The mast falls across the ship as in the game, from the middle over the side at -X (`FallenMast.cs`), never along it. No spoon before the raft.

Wanted: voice lines from the owner, a music track. Order: storyboard stills, rough moving cut, final.

Direction from the owner: high quality, smooth movement and transitions, as if a great large-format director had shot it. Weight and scale, a camera that feels real, light from things in the scene, tension by cross-cutting, silence at the leap, the spoon played straight. A way of filming only: no shot, title or music is taken from any film.

## Paused: how to go on

Paused on 31 December for work on the game. Nothing is rendering. `S` below is the session's temp folder; it can be cleared, and then the pictures have to be made again.

    S=/tmp/claude-0/s/374087399219/scratchpad
    bash $S/art_ship/rough2.sh

That makes the missing half-size pictures (640 x 268, 12 samples), one shot after the other at nice 4, into `$S/art_ship/trailer/rough/`, and skips those that exist. Run it in the background. If it is stopped, delete empty files there and run it again. It ends with `ALLDONE` in `$S/art_ship/trailer/rough.done`.

One shot by hand (12 = the shot; add `grey` for the quick version, `40,60` for single pictures):

    cd tools/art/trailer && TRAILER_STOCK=$S/art_ship/trailer/stock.blend nice -n 4 $S/bl/bin/python -B film.py $S/art_ship/trailer/rough .5 12 12

`stock.blend` is made again by itself if it is gone, and so is `wreck.blend` beside it (the ship sawn into pieces, over a minute). The Python needs Blender's module `bpy`.

Pictures there: 02, 13 and 14 whole, 01 80 of 120, 12 118 of 132. Missing: the rest of 12 and 01, and all of 09, 10, 11, 15, 05, 04, 07, 08, 03, 06 (708 pictures; 03 and 06 were made once and are made again because of faults that are now fixed). Shot 16, the logo, is drawn when the film is joined.

Then:

1. A smooth clip of the leap for the owner, as soon as 12 is whole: `cd $S/art_ship/trailer && python3 -B ../leap2.py rough` writes `art/previews/trailer_leap_smooth.mp4`.
2. Join everything: `python3 tools/art/trailer/cut.py film $S/art_ship/trailer/rough art/previews/trailer_rough.mp4 1 $S/agent-ui/trailer/final/mix.wav` (54.000 s; the sound comes from `tools/audio/trailer.py`).
3. Go through every shot for jumps, flicker, noise and things passing through each other. 02, 13 and 14 have been looked at as sheets, the first 87 pictures of 12 too.
4. Measure one full-size picture of each shot, then the final. Not measured yet. The rough took from 7 to 80 seconds a picture, the most while other jobs ran on the machine.

Weak so far: in 04 the captain is dark at the back; in 05 the windows and door are still warm for a storm; the one step back in 10 has only been seen as single pictures.

Safe copy: `art/trailer/rough/` holds the finished pictures as one clip per shot (24 a second, picture 0 first; `ffmpeg -i s12.mp4 -start_number 0 12_%03d.png` gives them back), `art/trailer/mix.flac` the sound.
