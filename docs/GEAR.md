# Attachments

Three slots on a gun, one part in each. Every part gives one thing and costs one thing. The numbers are in `Assets/Game/Core/Gear.cs` (`Gear.Parts`), the rules are checked by `GearTests`, and `GearPlay` plays every part with a scripted hand.

| Part | Slot | Gives | Costs | In the hand | Guns |
|---|---|---|---|---|---|
| Red dot | sight | 1.35x, clear view | sights up 5 % slower | - | KR-74, SMG-45, HMG-60 (the other two have a dot of their own) |
| Holographic | sight | 1.6x | sights up 10 % slower | - | rifle, SMG, LMG |
| 3x scope | sight | 3x | sights up 25 % slower | - | rifle, SMG, LMG |
| Suppressor | muzzle | no dot on their minimap, bots hear it at 35 % of the distance | damage falls off a fifth earlier, and beyond 45 m no gun keeps its full punch | kick 0.85, ring 0.6: softer, drier | rifle, SMG, LMG, sniper, P9 |
| Muzzle brake | muzzle | climbs a quarter less | a quarter wider from the hip; bots hear it 25 % farther | kick 1.1, ring 0.75: sharper | same |
| Extended mag | magazine | half as many rounds again | reload 20 % longer | - | same |

**Rules.** No part costs or saves more than one hit at any range, on any part of the body. The Longbow is accurate within 0.2 s with anything on it. A suppressor always costs reach. Zombies and Gun Game hand out guns as they come; Snipers Only keeps muzzle and magazine of a sniper class and leaves the scope on.

## Numbers

100 health, hits to the chest, first hit to last. "Reach" is the distance up to which the gun kills with its fewest hits. Climb: degrees after ten shots, sights up (bolt rifles: one shot).

| Gun | Kill at 5 / 15 / 30 / 50 m, ms | the same, suppressed | Reach, m: bare > suppressed | Sights up, ms | dot | holo | 3x | Climb: bare > brake | Hip spread: bare > brake | Rounds: bare > extended | Reload, s: bare > extended |
|---|---|---|---|---|---|---|---|---|---|---|---|
| VK-4 Carbine | 231 / 231 / 231 / 308 | 231 / 231 / 231 / 308 | 42 > 33 | 168 | - | 185 | 210 | 3.5 > 2.6 | 2.6 > 3.3 | 30 > 45 | 1.9 > 2.2 |
| Longbow .338 | 1 hit / 1 hit / 1 hit / 1 hit | 1 hit / 1 hit / 1 hit / 900 | all > 46 | 192 | - | - | - | 3.1 > 2.3 | 4.6 > 5.8 | 5 > 8 | 2.2 > 2.6 |
| P9 | 400 / 400 / 667 / 800 | 400 / 533 / 667 / 800 | 16 > 13 | 104 | - | - | - | 7.1 > 5.3 | 1.9 > 2.4 | 15 > 22 | 1.4 > 1.6 |
| KR-74 | 281 / 281 / 281 / 281 | 281 / 281 / 281 / 375 | 76 > 46 | 200 | 210 | 220 | 250 | 5.3 > 3.9 | 3.0 > 3.8 | 30 > 45 | 2.1 > 2.5 |
| SMG-45 | 250 / 250 / 417 / 417 | 250 / 333 / 417 / 417 | 19 > 15 | 144 | 151 | 158 | 180 | 3.3 > 2.5 | 1.9 > 2.4 | 25 > 38 | 1.8 > 2.1 |
| MX-9 | 189 / 253 / 379 / 379 | 189 / 253 / 379 / 379 | 12 > 10 | 136 | - | 150 | 170 | 2.6 > 2.0 | 1.8 > 2.3 | 30 > 45 | 1.7 > 2.0 |
| Warden 98 | 1 hit / 1 hit / 1 hit / 1 hit | 1 hit / 1 hit / 1 hit / 800 | 64 > 46 | 160 | - | - | - | 2.4 > 1.8 | 4.0 > 5.0 | 6 > 9 | 2.5 > 3.0 |
| Reaper .50 | 1 hit / 1 hit / 1 hit / 1 hit | 1 hit / 1 hit / 1 hit / 364 | all > 46 | 256 | - | - | - | 44.6 > 33.5 | 6.0 > 7.5 | 8 > 12 | 2.5 > 3.0 |
| HMG-60 | 200 / 200 / 200 / 200 | 200 / 200 / 200 / 300 | 63 > 46 | 296 | 311 | 326 | 370 | 3.7 > 2.8 | 3.8 > 4.8 | 100 > 150 | 3.9 > 4.7 |

The four distances miss part of what silence costs. Share of all distances up to 60 m on which a suppressed gun needs one hit more: P9 27 %, KR-74 24 %, HMG-60 24 %, Longbow 24 %, Warden 24 %, Reaper 24 %, VK-4 20 %, MX-9 20 %, SMG-45 16 %.

## Bots

`BotKit.For(style, level)` hands every bot one class for the whole match. Both sides get the same classes, seat for seat, each man in paint of his own (`BotKit.Twin` in `MultiplayerMatch.Enlist`): guns and parts together are worth some 16 kills a match, whichever end of the map they start from.

- **How many:** with at least one part Recruit 20 %, Regular 50 %, Hardened 60 %, Veteran 75 %. One in three is painted, on every level. Gold only on Veteran, on about 3 in 100.
- **Taste:** flankers like the suppressor, rushers brake and extended magazine, anchors (the squad's marksmen) the 3x, all-rounders the holo. Snipers keep their scope and take suppressor, brake or magazine. A shotgun takes nothing, so its owner's P9 gets the part. The numbers of the parts work on bots as on the player. A sight that magnifies (the 3x, a sniper's scope) also steadies their aim beyond 25 m, once it is up: a bot sees no better through it, and without that the 3x only cost it time (`BotAim.Magnified`, one number).
- **Minimap:** `Radar.LeavesDot` in Core is the one rule for the map on the screen and for the bots: every shot leaves a dot, except from a quiet gun. A recon sweep shows everybody.
- **Ears:** a shot carries `loudness x hearing of the level` (0.65, 0.75, 0.9, 1.1). For a Regular bot, bare / brake / suppressed: rifles 45 / 56 / 16 m, SMGs 37 / 47 / 13, HMG-60 60 / 75 / 21, Longbow 71 / 89 / 25, P9 34 / 42 / 12.
- **What a quiet bullet tells:** beyond earshot, a bot that is hit or hears one whip past learns the way it came, not how far. It looks and searches along that line and throws no grenade there. Everybody else learns nothing: the dead no longer finish a call-out they had begun, and the bots' rough idea of where the other side is (it steers their patrols) comes from spawns, dots, sightings and sweeps, no longer from the true positions.

**Balance.** Ten bots-only Team Deathmatches with parts against the same ten with bare guns (same names, seats and guns; Regular, 6 against 6, 75 points, five on Drydock, five on Outpost). "Chance" is what the dice alone do to such a difference.

| | with parts | bare | difference |
|---|---|---|---|
| First hit to kill, ms | 490 | 509 | -3.8 % (chance ±5.6) |
| First sight to kill, ms | 1439 | 1440 | -0.1 % (chance ±2.6) |
| Shots per kill | 20.5 | 21.4 | -4.2 % |
| Length, min | 3.5 | 3.4 | +2.8 % (chance ±6.6) |
| Points Alpha | 70.9 | 67.4 | +5.2 % (chance ±5.8) |
| Points Bravo | 63.9 | 65.8 | -2.9 % (chance ±10.3) |

An earlier run of the same twenty matches, before the last change to the patrols: -0.8, +3.7, +2.7, +1.4, -3.7 and +4.3 %. The signs change from run to run, so parts are neither an advantage nor a burden for bots.

Checks: `python3 -I Tools/app.py play GearBots <dir> --seconds 400` (all of the above in numbers, one minute), `GearBalance` (the table; `-- -hsPairs 10 -hsLevel Veteran`, or `-hsMixed 1` for parts against no parts).

## How it works

- `Gear.Fit(gun, setup)` gives a copy of the gun's data with other numbers and the same id; `parts` and `quiet` on it say what is on (paint travels along as `parts.camo`). The weapon assets never change. Compare guns by `id`, or by `plain`.
- `GearModels.Dress(rig or world model, gun)` puts the models on, right after the gun model is made. A part without a model works but does not show, and the gun keeps its own sight.
- Camos (`GunPaint`) go on after the parts. Sights, muzzles and long magazines keep their own finish on every gun; the short magazine belongs to the gun and is painted. The first coat costs 3 to 16 ms, so it is laid on at the spawn.
- Gold is earned with 50 headshots on that gun. The end of the match says so, and the class page until its camos have been looked at (`Earned.cs`).
- A quiet gun raises its shots with `ShotFlags.Suppressed`; minimap, sound, flash and bots go by that or by `quiet` and `loudness`.
- `GunMath` (hits, time to kill, time to aim, climb, reach) is there for bars and tests.
- Kill cam and final replay show the gun as its owner saw it: sight, zoom, scope, parts, paint. Check: `python3 -I Tools/app.py play KillCamSights <dir> --seconds 900` puts play and replay side by side for 14 guns (a minute).

## Models

`Assets/Game/Weapons/Resources/Gear/{part}_{gun}.prefab`, or `{part}.prefab` for every gun without one of its own. All made by script, nothing by hand:

1. `Tools/weapons/gear.py` (Blender) builds sights, suppressors and brakes and bakes four 1K sheets: `dot`, `holo`, `3x`, `muzzle`. About 20 s a sheet; `--draft` is faster, `--look <folder>` takes pictures. Sizes are in millimetres in the file.
2. `Tools/weapons/mags.py` (Blender) makes the long magazines from the guns' own: a slice of the body is repeated, the floor plate moves down. They use the gun's own material.
3. `Tools/weapons/build.py -- --world ak p9` (Blender) writes the world models again, with the variants an attachment needs: `ak_noMagazine_LOD0`, `carbine_noSight_noMagazine_LOD0`. The far one (`_LOD2`) has the long magazine in it.
4. `u.py method Hardscope.EditorTools.GearPrefabs.Build` makes the prefabs, after `Armoury.Build -- -ids ...` if a mount or a world model changed.

Rules:
- Origin on the mount, +Z to the muzzle, +Y up, metres. Mounts: `Weapons/Editor/GearMounts.cs`. `Mount_Sight`: top of the rail. The AK gets a bridge over its dust cover, the SMG-45 a strip of rail, the HMG-60 a riser; each is part of that gun's model. `Mount_Muzzle`: where a sleeve begins that covers the gun's own flash hider, not the tip of the barrel. `Mount_Magazine`: middle of the old floor plate, moving with the magazine's bone.
- Meshes end in `_LOD0`, `_LOD1`, `_LOD2`. Hands show the first; in the world each goes with that level of the gun.
- A sight has an empty child `Sight` in the middle of the glass and a pane `Glass` with three materials (mark, window open, window shut). Only a gun in the hands keeps the window, the player's and the killer's in a replay: both are drawn by a camera that sees 4 m far (`PlayerBuilder`, `Replay.Rig`). The mark is drawn on the line of fire, not on the gun's axis: `WeaponPrefabs.Glass`, kinds `reddot`, `holo`, `prism`. The 3x (`prism`) is an eyepiece like those of the sniper rifles (`scope`): black glass from beside it, and a picture that opens from the middle as the eye comes behind it (`Hole` in `WeaponDot.hlsl`).
- A muzzle has `Muzzle` where the flash comes out.
- A magazine model is the whole magazine: the old one disappears, its bone and the bullets stay, so every reload and the dropped magazine carry the long one.
- The own dot sight of VK-4 and MX-9 and the P9's compensator disappear by themselves when a part takes their place.
- Pictures: `u.py method Hardscope.EditorTools.WeaponSheets.Run -- -ids ak -gear dot,suppressor,extended -shots "hip;ads" -hsOut .swarm/x` (or `-gear "ak=dot,brake;p9=suppressor"`); `WeaponSheets.Lineup` takes `-gear` too; `WeaponSheets.Parts` shows every part close up.
