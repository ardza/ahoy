# Playing together

Two people, online, on two PCs. Made for friends who know each other: no strangers, no accounts to make, no listings.

## What must stay true

- **Solo is untouched.** Playing alone never starts any networking, never signs in, never needs the internet, and still pauses.
  Everything here is off until someone chooses to play together. If the online packages fail to load, solo still works.
- Up to two captains. The same sixty seconds, ship, raft and rules.
- Your own captain always answers at once. Lag never makes your own movement, camera or jump feel worse.

## Getting together

Main menu: Play, Online, Settings, Quit. Online: Host, or Join.
- Host shows a short code. The other types it (keyboard, paste, or picking letters with the controller). When both are in, the host starts.
- Plain messages when it can't connect: wrong code, no internet, already full, different version of the game. Always a way back.
- A hidden direct connection by address (command line, and an editor menu) lets two copies on one PC or one home network be tested without any service.

## Who decides what

| Thing | Decided by | Notes |
|---|---|---|
| A captain's position, animation, aim, held items shown | The PC of whoever plays them | Other PC shows them smoothly, about 100 ms behind |
| State, clock, seed, attempt number | Host | Guest's clock is steered gently to the host's, never jumps while playing |
| Ship tilt, waves, flooding, mast, timed hazards | Both, from the same clock and seed | Must come out the same on both |
| Who gets an item | Host | Guest's hand closes at once; if the host says no, the item slips back |
| Thrown items | The thrower's PC until they land | Then the host: aboard, lost, or loose |
| Loose items moved by physics | Host | Guest is shown the result |
| Raft cargo and crew, who is saved | Host | |
| Being hit by a barrel or wave | The PC of whoever is hit | |
| Sounds, particles, subtitles | Each PC for itself, from the events above | |

## Rules for two

- Each captain counts only for themselves: one can get off while the other goes under. The run ends when both are aboard or lost, or time is up.
  One shared haul and one shared total. Game over only if neither makes it. The raft doesn't leave while the clock runs.
- Only two of the three crew are on the ship, a different pair from run to run. Both can be saved, so there are never more than four aboard and nobody is found who can't come.
- Captains don't block or push each other. No taking things out of each other's hands.
- Pausing opens the menu but the ship keeps sinking. Restart and main menu are the host's; the guest can leave.
- If the guest drops out, the host carries on alone and what the guest held falls to the deck. If the host drops out, the guest gets a short message and the menu.
- Second captain: same model, different coat and hat colours, so you can tell who is who at thirty metres.

## Two at sea

- Only the host steps the voyage. Twenty times a second it sends the whole of `LegState`, so a lost message costs nothing. The guest sends what it holds
  (paddling, rope) as often as it can, and what it does once (reach, eat, push off) so that it is sure to arrive.
- The guest's own paddling moves the raft at once: from the host's last word it works forward to now with its own strokes, and slides out any difference.
- Captains on the raft are sent by their place and facing on it, so both stand still on the same moving deck.
- The friend can join in the middle of it, unless all three crew are aboard: then they wait at the menu for the next run.
- If the line goes quiet, held paddling stops after half a second. If the friend leaves, the other sails on alone.
- Names: the guest's goes with Hello, the host's with Welcome, so both are known when the friend comes. `Names.Clean` is applied at both ends; an odd or missing name never turns anyone away.
- Lifting each other: the host says who has whom, either may end it at once without asking. Where the lifted one is never crosses the line:
  each PC puts them on the shoulders it shows, so neither sees them trail behind. A line quiet for a second ends it. Their own PC checks headroom and
  footing, and pulling up only goes where there is room. In `Player/Lifting.cs`, `Player/CaptainLift.cs` and `Net/Logic/SessionLift.cs`; switched by `Lifting.Enabled`.
- Washed-up things have the same numbers as on the ship, driftwood the eight after them. The host lays them out; the guest makes whatever the host speaks of
  and isn't there yet, and never lays out anything itself. Nothing is lost for good out there. Taking, throwing and stowing go by the ship's rules.
- Digging is held, like paddling: said thirty times a second, gone after half a second without a word. Two at one cairn are twice as fast.
- A change to any message raises `Protocol.Version`. Different versions refuse each other with a plain message.

## Shape of the code

- `Assets/Scripts/Net/Logic`: messages, snapshots, clock steering, smoothing, item claims, session steps. No Unity services, no scene access. Fully tested without Unity.
- `Assets/Scripts/Net`: `ILink` (send reliable, send latest, receive, state), the direct link, and the glue to the game.
- `Assets/Scripts/NetOnline`: its own assembly, the only code that touches Unity's online services; registers itself as an `ILink` maker.
- We send our own small messages over Unity Transport and Relay. The scene is built by code, so prefab-based networking would fight it.

- `Net/Duo.cs` is all the rest of the game sees: alone, every question to it answers as if nobody else were there. `Net/DuoRig.cs` makes the
  things on this PC match what both have agreed on, afresh every frame. `Player/FriendCaptain.cs` is the other captain to look at.
- The friend is shown as they were half a round trip ago plus a buffer: 100 ms on an even line, up to 250 ms on an uneven one. In development builds,
  or with `-netinfo` on the command line, the corner shows round trip, buffer and loss, and the log gets the same every ten seconds.
- `tools/tests/duo` plays whole runs for two with the game's real code, twice in one program, on a stand-in for the engine:
  `BaseOut=/tmp/ahoy-duo dotnet run -c Release -- 12`. No real physics, captain's movement, screens, sound or picture in it.

## Known to be rough in the first version

- The friend's own splashes, footsteps and throws are made from what this PC sees, so they can differ a little between the two. Spoken lines are picked separately.
- Barrels going over the side look simpler on the guest's PC than on the host's.
- The raft doesn't dip under a friend's feet until one of you is safe aboard.
- Sending one of the crew takes the guest a moment longer, since the host's PC has to hear about it.
- Whoever is safe first waits on the raft, and can only look round. Whoever goes under watches the friend after three seconds.
- Someone who joins while a run is on waits for the next one.
- The time left and the best score shown are each PC's own; the haul and its total are shared.

## Packages

In `Packages/manifest.json`, with versions chosen for this editor: `com.unity.transport` 2.7.4, `com.unity.services.core` 1.18.0,
`com.unity.services.authentication` 3.8.1, `com.unity.services.multiplayer` 2.4.1. Without them the two online assemblies are simply
skipped and the game plays alone as before.
