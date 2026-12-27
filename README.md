# HARDSCOPE

A fast, realistic-looking first-person shooter for the Mac, made to be played on a MacBook's trackpad. Three ways to play, none of them needs the internet:

- **Multiplayer** against bots: Team Deathmatch, Free-for-All, Domination, Snipers Only and Gun Game.
- **Play together** with friends on the same Wi-Fi, each on their own Mac.
- **Zombies**: hold out for as many rounds as you can, in an abandoned asylum (alone or with up to three friends on the same Wi-Fi) or in the White House three weeks after the end of the world (alone).

![The container port in the evening sun](docs/pictures/drydock.jpg)
![Blackstone, the asylum, at night](docs/pictures/blackstone.jpg)
![The White House, three weeks after the end of the world](docs/pictures/whitehouse.jpg)

**What is special about it.** The game reads the fingers on the trackpad themselves instead of the mouse pointer: one finger looks, a second finger resting on the pad aims, a press fires. Every gun has its own trigger weight, and the pad's motor plays its recoil, the reload and the hits you take. A mouse or a gamepad works too.

**Status.** A beta made in a few days, not a finished product. It has been tried on an M3 Pro MacBook Pro. Intel Macs and Macs with 8 GB of memory are supported by the code but nobody has played on one yet. Reports are welcome.

## Play
Download `HARDSCOPE.dmg` from [Releases](../../releases/latest), drag the game onto Applications and open it. It needs macOS 12 or later and about 2.5 GB of disk. macOS stops it the first time, because the game has no paid Apple signature: "Read me first.txt" in the disk image shows the one extra step.

| | |
|---|---|
| Look, aim, fire | one finger, second finger resting, press (or mouse: move, right, left button) |
| Move | W A S D |
| Sprint, hold breath | Shift |
| Jump, climb | Space |
| Crouch, slide | Ctrl |
| Lie down | C |
| Reload, use, knife | R, E, V |
| Grenades | Q, G |
| Change weapon | 2, 3, X |
| Killstreaks | 1, 4, 5, 6 |

Everything can be changed under Settings. The game sends nothing anywhere; only while you play together do the Macs of the players talk to each other, inside your own network.

## Open the project
1. Install Unity 6000.7.1f1 with Mac Build Support through Unity Hub (free for personal use).
2. Clone this repository. It is about 4 GB, everything is in it (no Git LFS needed); `git clone --depth 1` is enough.
3. Add the folder in Unity Hub and open it. The first import takes a while: about 2,200 pictures are compressed for your Mac.
4. Open `Assets/Game/UI/MainMenu.unity` and press Play.

The **Hardscope** menu in the editor rebuilds maps, guns, characters, effects and sounds, and builds the app.

## Build the app
Close Unity, then:

    python3 -I Tools/u.py method Hardscope.EditorTools.GameBuild.Mac      # Build/HARDSCOPE.app
    Tools/make_dmg.sh                                                      # Build/HARDSCOPE.dmg, for Intel and Apple silicon

## Rebuild the art
Nothing in the scenes was placed by hand. Maps, props, characters, guns, effects and sounds are made by scripts from openly licensed sources and can be made again:

| What | Script |
|---|---|
| Fetch the sources (models, scans, recordings) | `Tools/assets/objaverse.py`, `polyhaven.py`, `freesound.py` |
| Props and surfaces | `Tools/assets/prop.py`, `surface.py` (needs Blender 5.2 and Python with Pillow and numpy) |
| Maps | menu Hardscope > Maps, code in `Assets/Game/Maps/<map>/Editor` |
| Guns, characters, zombies | `Tools/weapons`, `Tools/characters`, `Tools/zombies` |
| Sounds and music | `Tools/audio/build.py` |

## Find your way around
Every module lives in its own folder under `Assets/Game` and talks to the others only through `Assets/Game/Core`. `docs/DESIGN.md` says what the game is meant to be. `docs/WHITEHOUSE.md` gives the secret of that map away. `docs/making-of/README.md` tells how a person and a group of AI agents built it.

## Licences
- **Code and our own art:** MIT, see [LICENSE](LICENSE). Copyright 2026 Russell Kosovsky.
- **Models, scans, sounds, fonts:** each keeps the licence of its author, listed with author, link and changes in `Tools/assets/credits.json` and in the game under Credits, explained in [LICENCES.md](LICENCES.md). They are not under MIT. If you share a copy, keep those credits: CC BY requires it.

The maps, people and brands in the game are invented, except that one map shows the White House, a real building, in a made-up future. Nobody real appears in it, and HARDSCOPE has nothing to do with the White House, with any government or with any other game or its makers.
