# Build contract: first playable (the sinking ship)

Owner's decisions: **look A** (animated film), **crew D** (big heads, chunky shapes), **camera F** (third person). Unity 6000.3.28f1, URP 17.3, Input System. Keyboard and mouse and PS5 controller are equal. No text-based survival. It must look and feel like a studio made it.

Target look: `art/target/` (`ship.jpg`, `raft.jpg`, `crew.jpg`), chosen by the owner over a later, more realistic render that they did not like. Match its **style**: warm amber light against deep teal, rich saturated colour, rounded clean shapes, smooth painted surfaces, big rolling waves with simple ribbon-like foam. Raise its **finish**: better materials, lighting, water depth and detail. Avoid pale washed-out light, noisy realistic textures, frothy realistic sea and bead-like droplets. Design: `docs/gameplay.md` sections 2, 3, 8, 9 and 10. Story and lines: `docs/story.md`.

## The big trick

The ship never moves. It sits at the origin in **ship space** (+Z bow, +X starboard, +Y up, metres) and the world tilts around it: `ShipMotion.WorldUp`, `Gravity`, `WorldToShip`, `SeaLevel`, `HoldWater`. The camera leans with `WorldUp`, so the player sees the ship heel. Never rotate or move the ship. Never write a second copy of the wave maths: use `ShipMotion.Waves` / `SeaPoint` / `SeaDepth`.

## Who owns what

Only edit files in your own folders. `Assets/Scripts/Core` is shared and frozen: if it blocks you, report the change you need instead of editing.

| Section | Folders | Delivers |
|---|---|---|
| Player | `Assets/Scripts/Player` | Movement on a tilting deck, camera, carry, aim and throw, input for both devices, rumble and lightbar |
| Ship | `Assets/Scripts/Ship`, `Assets/Scripts/Items` | RunDirector (state, clock, restart), ship colliders and set building, hazards, item spawning, raft, the crew |
| Look | `Assets/Scripts/Look`, `Assets/Shaders`, `Assets/Editor` | URP setup on first open, scene creation, sea, sky, rain, spray, lighting, post, shared surface shader, model import rules |
| Ship art | `tools/art/ship`, `Assets/Resources/Models` (names below) | Ship pieces, raft, items, props |
| Character art | `tools/art/characters`, `Assets/Resources/Models/Characters` | Captain, Pip, Oda and Doc, rigged with animations |
| UI and audio | `Assets/Scripts/UI`, `Assets/Scripts/Audio`, `Assets/Resources/Audio`, `tools/audio` | Title, HUD, pause, haul screen, subtitles, sound, music, voice line system |

## How it starts

There is one scene, `Assets/Scenes/Ship.unity`, created by an editor script on first open. It holds nothing but an object named `Ahoy`. Each section has one entry class with
`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` that creates its own persistent object, in any order, coping with the others being absent. Find each other through `Links`, `Run`, `Sfx`, `Controls`. No scene references, no prefabs by hand, no tags or custom layers in project settings.

Restart must be instant (under 1 s), without reloading the scene: listen to `Run.Restarting` and `Run.StateChanged` and reset yourself. Statics must be reset with `SubsystemRegistration`, since domain reload may be off.

Flow: `Title` -> `RequestStart` -> `Prelude` (about 6 s first time, 2 s after) -> `Scramble` (60 s) -> either the captain is on the raft (`Aboard`) or thrown clear at zero (`Leap`: a few seconds to swim to the raft) or `Drowned` -> `Haul` (camera orbits the raft and shows what was saved) -> restart.

## Unity models

`Art.Spawn(name, parent, boxSize, tint)` loads `Resources/Models/<name>` or makes a coloured box. Models carry no colliders, cameras or lights. FBX, metres, forward +Z and up +Y once inside Unity, origin at the centre of the base (the point that touches the floor), except where noted. Textures sit beside the model as `<model>_albedo.png`, `<model>_normal.png`, `<model>_mask.png` (R metallic, G occlusion, B glow, A smoothness; leave B at 0 unless the surface gives light). One material per model where possible.

| Name | What | Origin |
|---|---|---|
| `ship_hull` | Outer hull, keel, bow, stern, rails with the port gangway gap, bowsprit | ship origin |
| `ship_deck` | Main deck planks with the hatch opening, quarterdeck, foredeck | ship origin |
| `ship_cabin` | Cabin walls, windows, inside furnishings | ship origin |
| `ship_galley` | Galley walls, shelves, stove | ship origin |
| `ship_hold` | Hold floor, ribs, walls, pump | ship origin |
| `ship_stairs_stern`, `ship_stairs_hold`, `ship_net` | Stairs; the climbing net that replaces the hold stairs (same place) | ship origin |
| `ship_mast` | Mast, yard, torn sail, rigging, crow's nest | base of the mast |
| `ship_mast_stump` | What is left after it falls | base of the mast |
| `ship_door`, `prop_cannon`, `prop_barrel`, `prop_crate`, `prop_lantern` (hangs, origin at the hook), `prop_wheel`, `prop_chest` | Movable set pieces | base centre; door at its hinge |
| `raft` | The raft, 3.6 x 3.0 m | centre of its top surface |
| `item_<id>` | The 27 items in `ItemCatalog` | base centre |
| `Characters/captain`, `Characters/pip`, `Characters/oda`, `Characters/doc` | Skinned, with clips | between the feet |

Animation clip names (captain): `idle run sprint carry_idle carry_run aim throw brace stumble fall swim grab cheer slide`. Pip: `cling wave leap run sit cheer`. Oda and Doc: `work turn run leap sit cheer down swim refuse`. Loops at 30 fps, in place, no root motion. Bone names use `hand_L`, `hand_R`, `head`, `chest`, `hips`, `carry` (a bone in front of the chest where big items attach).

## Measurements

**The ship has been made bigger: `docs/ship-v2.md` overrides older numbers here and in `gameplay.md`.**

`Assets/Scripts/Core/ShipLayout.cs` is the truth. Art and colliders must agree with it to within 2 cm on walkable surfaces.

## Sound ids

`step_wood step_wet land jump grab drop throw splash_small splash_big land_raft wood_creak wood_crack mast_fall cannon_roll door_jam pump glass bell_toll thunder wave_hit whistle ui_move ui_select ui_start tick`. Also: `bite crunch gulp swig lantern_on lantern_off glass_open glass_shut lift fan_open fan_take shark_tail shark_roll`; the rest of the shark goes through `Audio.Shark`. Loops owned by audio: wind, rain, sea, hold flood, music.

## Bark triggers

`countdown_60 countdown_30 countdown_10 junk grab_bell rescued full pip_leap pip_catch oda_found oda_go doc_found doc_go throw_good throw_miss mast_warning wave stumble drowned aboard haul_good haul_poor restart`.

Voice files the owner records go in `Assets/Resources/Audio/Voice/<speaker>/<trigger>_<n>.wav`. A line with no recording shows its subtitle only; never use a robot voice.

## Checking your work

There is no Unity editor here, so nobody can press Play. Everything that can be checked must be:

- C#: `AHOY=/home/user/ahoy UOUT=<your own temp folder> python3 /tmp/claude-0/s/374087399219/scratchpad/pk/ucheck.py` compiles our code against the real Unity 6000.3.28f1 and URP libraries. Zero errors before you hand back. Errors in another section's folder are theirs, not yours.
- Unity's own source for URP, Input System and shader includes is under `/tmp/claude-0/s/374087399219/scratchpad/pk/unity/opt/unity/Editor/Data/` and `.../pk/pkgs/`. Look things up there instead of trusting memory.
- Never claim something works in Unity. Say what was checked and how.
- Do not commit or push. Do not install software outside your temp folder.
