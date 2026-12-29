# Playing together

Two people, online, on two PCs. Made for friends who know each other: no strangers, no accounts to make, no listings.

## What must stay true

- **Solo is untouched.** Playing alone never starts any networking, never signs in, never needs the internet, and still pauses.
  Everything here is off until someone chooses to play together. If the online packages fail to load, solo still works.
- Up to two captains. The same sixty seconds, ship, raft and rules.
- Your own captain always answers at once. Lag never makes your own movement, camera or jump feel worse.

## Getting together

Main menu: Play, Play together, Settings, Quit. Play together: Host, or Join.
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
- Two of the three crew fit, as in solo.
- Captains don't block or push each other. No taking things out of each other's hands.
- Pausing opens the menu but the ship keeps sinking. Restart and main menu are the host's; the guest can leave.
- If the guest drops out, the host carries on alone and what the guest held falls to the deck. If the host drops out, the guest gets a short message and the menu.
- Second captain: same model, different coat and hat colours, so you can tell who is who at thirty metres.

## Shape of the code

- `Assets/Scripts/Net/Logic`: messages, snapshots, clock steering, smoothing, item claims, session steps. No Unity services, no scene access. Fully tested without Unity.
- `Assets/Scripts/Net`: `ILink` (send reliable, send latest, receive, state), the direct link, and the glue to the game.
- `Assets/Scripts/NetOnline`: its own assembly, the only code that touches Unity's online services; registers itself as an `ILink` maker.
- We send our own small messages over Unity Transport and Relay. The scene is built by code, so prefab-based networking would fight it.

## Packages

Held back from `Packages/manifest.json` until the game is joined up, so solo players download nothing they can't use yet. Without them the
two online assemblies are simply skipped. The versions chosen for this editor: `com.unity.transport` 2.7.4,
`com.unity.services.core` 1.18.0, `com.unity.services.authentication` 3.8.1, `com.unity.services.multiplayer` 2.4.1.
