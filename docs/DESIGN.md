# HARDSCOPE (working title) - game design

A fast first-person shooter for macOS (Unity 6.7, URP). Three ways to play, none of them needs the internet:
**Multiplayer** against bots, the same matches **together** with friends on one Wi-Fi, and single-player **Zombies**. The inspiration is the Call of Duty 4 - Black Ops 2 era.
Everything in the game is our own or openly licensed: no assets, names, logos, maps or audio from Call of Duty or any other game.

## The trackpad is the primary device

The owner plays on a MacBook Pro's trackpad (156 x 96 mm, pressure sensing, haptics), and wants this to be the shooter that is *best* on a trackpad. Every control, menu, hint, tutorial, difficulty and aim-help decision is made for the trackpad first. A mouse and a gamepad must still work well.

- Left hand on the keyboard does everything except look, aim and fire. Auto-sprint is on by default.
- Right hand: **one finger looks, a second finger resting on the pad aims, a press fires.** Lift the second finger to drop out of aim. A quickscope is: second finger down, press, lift. Other schemes: Squeeze (press = aim, deeper press = fire), Toggle, Key aim.
- The game reads the fingers themselves, not the mouse pointer: true millimetres, no system acceleration, its own curve (slow is precise, a flick is a 180).
- **Edge glide**: a finger resting at the edge keeps the turn going, so you never run out of pad. **Coast**: a fast flick keeps turning after the finger lifts, a touch stops it dead.
- **Steady press**: pressing never knocks the aim off. **Quickscope buffer**: a shot pressed a moment early goes off the instant the scope is accurate.
- **Haptics**: the pad's motor belongs to the game. The Mac's own click is silenced while playing (and always given back, also after a crash or force quit); what you feel is ours: the trigger break, each gun's own kick and ring, bolt and magazine, hits given, hits taken, explosions by distance, footsteps of something huge, heartbeat.
- **Trigger weight**: each gun has its own pull on top of the player's firmness. A light crisp sniper, a long heavy revolver, an LMG you lean on. More kick goes with more pull. Never so heavy that it tires the hand, and it can be turned off.
- Aim help tuned for fingers (friction near targets, gentle pull when raising the sights), always adjustable, never for bots or mouse.
- A short playable introduction on a firing range teaches it in a minute, and the range stays available for practice.

## Pillars (when two ideas conflict, the higher one wins)

1. **Snappy.** Input is felt on the next frame. Nothing takes control away from the player. Every animation is cancellable. 120 fps is the target.
2. **Sniping is king.** Quickscopes, no-scopes, jump shots, slide shots and collaterals are first-class: they work, they are readable, and the game celebrates them.
3. **Grounded realism in the look.** Photoscanned materials, physically plausible lighting, filmic grade, real military hardware. No neon, no cartoon, no sci-fi (one lightning gun in Zombies excepted).
4. **Juice.** Every hit, kill and headshot has sound, motion and a readable reward.

## Movement (metres, seconds)

| | |
|---|---|
| Run / strafe / backpedal | 5.3 / 4.9 / 4.6 m/s, times the weapon's `moveScale` |
| Sprint / tactical sprint | 7.4 m/s / 8.8 m/s (double-tap sprint, 2.5 s, recharges in 4 s) |
| Crouch / prone / ADS | 2.9 / 1.1 / run times `adsMoveScale` |
| Ground accel | full speed in 90 ms, stop in 70 ms. Direction changes feel instant |
| Jump | apex 1.05 m, gravity 21 m/s2, coyote 90 ms, jump buffer 110 ms, strong air control that never adds speed beyond the cap |
| Slide | from sprint + crouch. Starts at 10 m/s, eases to 4.5 over 0.7 s, steerable. Full ADS and fire while sliding. Jump cancels it and keeps momentum (cap 9.5 m/s). 0.35 s before the next full-speed slide |
| Mantle / vault | ledges up to 1.9 m in 0.35-0.55 s, low cover (up to 1.1 m) vaulted at speed without stopping |
| Landing | camera dip only. No movement penalty below 4 m falls |
| Health | 100. Regenerates 45/s after 3.5 s without damage |

Default field of view is 80 (slider 65-120, horizontal at 16:9). Trackpad: see above. Mouse is raw, unsmoothed, unaccelerated: 0.022 degrees per count times sensitivity. New players get the owner's own settings and keys (`Assets/Game/Core/Resources/HouseSettings.json`, written by `Tools/house_settings.py`): Shift sprint / hold breath, Space jump, Left Ctrl crouch-slide, C prone, V melee, E use, R reload, Q lethal, G tactical, 2/3/X/wheel swap, 1/4/5/6 killstreaks, Tab scoreboard. Scripted runs start from the plain values in `SettingsData` instead, so that no test depends on taste; with `-- -firstlaunch` behind `Tools/app.py play` they start like a new player. Hold or toggle ADS is a setting. Gamepad works too, with light aim assist.

## Gunplay

- Hitscan with tracers. 100 health. Assault rifles kill in 4 (230 to 280 ms), SMGs in 4 up close, snipers in 1.
- Hip spread, ADS spread zero. Recoil is a per-weapon pattern plus small noise, on the camera, with fast recovery. The gun model kicks separately. Aimed automatics kick back into the shoulder and hardly up, so the sights stay where the rounds go. On the trackpad, where the finger that aims also presses, automatics get recoil help (`GunClimb`; Off, Normal, Strong in the settings): three rounds almost on one spot, then a level of the gun's own instead of an endless climb, and what the finger has pulled is never undone. Mouse and gamepad keep the whole pattern.
- **Sniper rules.** ADS in 0.20-0.32 s. The scope overlay appears at 70 % of the way in, and the shot is dead accurate from 80 %. No sway for the first 0.6 s scoped, so a quickscope is never spoiled by sway; after that, gentle sway that Shift steadies. Un-scoped spread is wide but honest. One-shot to head, neck, chest (and stomach for the .50). Bolt cycles in about 0.85 s and can be cancelled by swapping weapons.
- Reload cancel, swap cancel, sprint cancel, slide cancel all work.
- Bullets go through thin wood and sheet metal (wallbangs) and through people (collaterals).

### Armoury (fictional names; models by DJMaesen, CC BY)

| id | name | class | notes |
|---|---|---|---|
| `carbine` | VK-4 Carbine | AR | 30 rd, 780 rpm, red dot, all-rounder |
| `ak` | KR-74 | AR | 30 rd, 640 rpm, hits harder, climbs more |
| `smg45` | SMG-45 | SMG | 25 rd, 720 rpm |
| `smg9` | MX-9 | SMG | 30 rd, 950 rpm, optic |
| `longbow` | Longbow .338 | Sniper | bolt, 5 rd. The quickscope rifle |
| `warden` | Warden 98 | Sniper | bolt, 6 rd, faster handling, legs/arms do not one-shot |
| `reaper` | Reaper .50 | Sniper | semi, 8 rd, slower ADS, heavy kick |
| `spx` | SPX-12 | Shotgun | pump, 7 rd |
| `sawnoff` | Double Deuce | Shotgun | 2 rd sawn-off (secondary) |
| `lmg` | HMG-60 | LMG | 100 rd belt |
| `p9` | P9 | Pistol | starter pistol |
| `r357` | R-357 | Pistol | revolver, 6 rd |
| `gl6` | GL-6 | Launcher | six-shot grenade launcher (zombies box, killstreak-free fun mode) |
| `inferno` | Inferno | Special | flamethrower (zombies box) |
| `arc` | ARC-9 | Wonder | chain-lightning pistol (zombies box only) |
| `knife` | Knife | Melee | quick melee with a short lunge |

Lethal: frag (cookable), semtex-style sticky. Tactical: flash, smoke.

## Multiplayer (bots or friends, up to 6v6)

Modes: **Team Deathmatch** (75), **Free-for-All** (30), **Domination** (200, three flags; a side that already holds two needs longer for the third, and people come back near their home flag while it is theirs), **Snipers Only** (TDM, snipers and knives, 50), **Gun Game** (work through the armoury, final kill with the knife). Nobody comes back to life in an enemy's face: with sides out of every enemy's sight and 12 m away, without sides out of the clear line of everybody within 30 m, never nearer than 8 m and not where they came back last time; for that the game waits up to half a second longer. Both sides carry the same classes, seat for seat: the enemy in the player's seat has the class the player picked.

- Bots: Recruit, Regular, Hardened, Veteran. They reaction-time, track with human error, burst, strafe, jump, slide, reload in cover, use lanes and perches, play the objective, throw grenades, and *sniper bots quickscope*. In the open nobody stands on one spot for more than a second or two; only a sniper on its perch, a flag or cover is worth staying for. They never see through walls or smoke and never aimbot.
- Loadouts: primary, secondary, lethal, tactical, 3 perks, parts and camo on both guns. Five default classes, ready on first launch, that can be changed and put back; up to five custom ones, each a copy of the class in use with a name of its own. Keys 1 to 5 are the default ones, 6 to 0 the custom ones.
- Killstreaks: **3 Recon** (enemies on minimap), **5 Mortar Strike** (pick a spot), **7 Gunship** (attack helicopter circles and fires), **25 TAC NUKE** (ends the match).
- Medals: Headshot, Quickscope, No-Scope, 360, Collateral, Longshot, Point Blank, Wallbang, Airborne, Slide Kill, Revenge, Buzzkill, First Blood, Double up to Killtacular-style multi-kills (our own names), Streaks.
- Match flow: class select, 5 s countdown, play, killcam-style final kill, scoreboard, rematch / next map / menu.
- **With friends** (since 23 December 2026): one Mac hosts, the others on the same Wi-Fi find the game by themselves and join, up to twelve people; bots fill the rest and take over for whoever leaves. Team Deathmatch, Free-for-All and Snipers Only on the three maps. Nothing of your own movement or shooting waits for the network: whom your bullet hits, your own Mac sees, the host only checks it. Esc opens a menu, the match goes on. How it works, what is proven and what is not: docs/MULTIPLAYER.md.

## Zombies

Survive rounds. Points buy weapons, doors, perks. One life, plus the machine that lets you get up by yourself once.

- **Rounds.** Health: round 1 = 150, +100 per round to round 9, then x1.1 each. Count: solo formula, 6, 8, 13, 18, 24, 27, 28, 28, 29, 33, then growing; at most 24 alive at once. Walkers early, joggers from 4, sprinters from 7, nothing else from 14. Every 5th or so round is a **hound round** (max-ammo reward). From round 10 a **Brute** joins some rounds.
- **Points.** 10 per hit, 60 kill, 100 headshot kill, 130 knife kill, 10 per board rebuilt (capped each round).
- **Barriers.** Zombies tear six planks off windows, then climb in. Hold Use to rebuild.
- **Perk machines** (own brands, need power): *Ironhide* 2500 (health 250), *Quickhands* 3000 (reload x2), *Hair Trigger* 2000 (fire rate, double bullets), *Second Wind* 500 solo (self-revive, max 3), *Fleetfoot* 2000 (move/sprint), *Dead Eye* 1500 (faster ADS, headshots, less sway).
- **Weapon crate** 950, moves after some pulls. **The Forge** (weapon upgrade, 5000): new name, damage, magazine, camo.
- **Power-ups:** Resupply, Deathblow, Double Pay, Nuke, Barricade, Crate Sale.
- **Power switch**, buyable doors and debris, wall-buys, one electric trap.
- Dismemberment: heads pop, limbs come off, legless zombies crawl.
- Best round and best score are saved, for each map.
- **A map may have nights of its own.** What stands above is Blackstone. The White House has numbers of its own (fewer at once, runners later, health that grows faster: money decides, not speed), three special undead with one plain weakness each, a rhythm of five rounds (something new, meaner, hounds, a boss, a breath), four events that change a whole round, bosses with a name and a bar, guns that get better the deeper one goes, a second step of the Forge from round 15, and secrets.
- How a night really goes, round by round, and why the numbers are what they are: docs/ZOMBIES.md.

## Maps

1. **DRYDOCK** (MP). Container port in low golden sun after rain. About 75 x 55 m. Three lanes: open quay (long sniper sightline), container maze, warehouse interior with racking and a mezzanine. A crane gantry and stacked containers give height. Wet concrete, puddles, long shadows.
2. **OUTPOST** (MP). Desert military camp, harsh late-morning light, dust haze. About 65 x 65 m. Hesco walls, tents, sandbags, guard towers, a wrecked helicopter in the centre, concrete bunker, motor pool. Rooftop and tower sniping.
3. **BLACKSTONE** (Zombies). Called Blackridge until 24 December 2026, and inside the code it is still called Blackridge: the scene `ZM_Blackridge`, folders, namespaces, classes, the arguments of the tests and the name under which a player's best nights are saved all stay. Abandoned hillside asylum at night, storm, fog, sodium lamps and moonlight. Start ward, corridor, dining hall, courtyard, morgue, boiler room (power), operating theatre (The Forge). Loops, not dead ends, so the player can train zombies.
4. **HIGHLINE** (MP). Two half-built towers at dusk, 128 m above a city, joined by bridges and a hung deck. A crane mast in the middle, containers, a concrete core, lamps and wind.
5. **WHITE HOUSE** (Zombies). The gala was the last evening of the world; three weeks later the house is a ruin in the snow. Two floors, two wings, the lawn, and a bunker, a situation room, a tunnel and a brick vault below: fourteen parts in three loops. The night begins in the Entrance Hall; the rest opens for points or with the power. Every room is one that whoever has seen pictures of the real house knows at once, and every room tells how it fell. Nobody real appears or is named. It hides a large secret and three small ones; docs/WHITEHOUSE.md gives them away.

## Look

Linear, HDR, URP Forward+, MSAA 2x on High and 4x on Ultra (crisp, no temporal ghosting on a fast shooter), MetalFX/FSR spatial upscaling, baked GI (lightmaps + probe volumes) with real-time sun and key lights, volumetric fog, SSAO, wet ground that mirrors its place through its own reflection probes, decals, AgX tone curve, restrained bloom, film grain and vignette. Motion blur is off in the plain values; a new player starts with the owner's settings, where it is on and the film grain off.

Target: 120 fps at 1728 x 1117 render output on an M3 Pro; never below 60.

**One film, five places.** All maps share the AgX curve, clean blacks with a breath of blue and whites that keep the colour of the light; a grey card in the sun is grey, never paint. What makes a place is its light and three numbers in `LookBuilder.cs`: white balance, contrast of the curve, strength of colour. Judge it with `GradeSheet` (fixed views, colour cards, people; `Tools/look/grade.py` tries numbers on the saved light in seconds), by eye first and by histogram second.

- **Drydock: gold, steel, wet.** The low sun is deep orange, so the camera is set for it (temperature -26) and gives the gold back only to the brightest light (highlights 1.10 / 1 / 0.84). Paint stays strong, weak colours go grey: concrete is concrete, guns are black, shade is steel blue. Contrast 1.7, exposure 0.55. Cards in the sun: white 252 242 231, grey 226 205 187 (was 230 195 147), black 166 136 112.
- **Outpost: hard, dry, wide.** The beige that lay on everything is taken off (temperature -10) and what is left of each colour is strengthened (saturation 34, blue more, dark tones less), so sand, canvas, wood and steel part under a blue sky and smoke stays black. The deepest contrast of all maps (1.8), exposure 0.40; clear air to 80 m, then a cool haze on the hills. Cards in the sun: white 239, grey 201, black 138, all neutral.
- **Blackstone: cold, wet, sodium.** Blue moonlight against orange lamps, both on purpose, so nothing is balanced away (temperature -6). Softest contrast (1.5) and a lift in the shadows (0.02): in the dark there is always a shape. Exposure 0.90; more and the muzzle flash bleaches the gun (FlashCheck).
- **Highline: dusk, lamps, height.** Blue hour with the last strip of sun: cold air (temperature -6), warm lamps, windows and yellow steel, contrast 1.6, exposure 1.0. The city brings its own air (`Highline/Shaders/Far.hlsl`): what is far takes the colour of the sky behind it, fire in the south and night in the north, so a look down is dark and clear and not grey milk; the fog of the look only does the last 80 m. The picture to judge by is F28 of the review, view 98 of `HighlineCheck`: the owner loves that mood. Soldiers at 24 to 46 m stand out from city, sky and site by 32 steps of 255, 20 at the weakest (`HighlineLook`, limit 10).
- **White House: night, fire, snow.** Moonlight through broken windows against barrel fires and red emergency lamps. One strong light in every room, the rest falls into the dark: half of the lamps are dead, and the power brings light back but no comfort. Weak colours on purpose (saturation -14), cold air (temperature -9), contrast 1.62, exposure 1.25. Never so dark that one cannot see what kills one: the dead have to stand out at 15 m.

A normal daylight view has its darkest 1 % between 2 and 12 and white paint in the sun near 240 to 250.

## Sound

Real firearm recordings (CC0) layered: close crack, body, mechanical, and an environment tail that differs indoors and outdoors. Distant shots are filtered and delayed. Footsteps by surface. Hitmarker tick, headshot ding, kill thump. Bots and zombies are locatable by ear.

## HUD

Quiet, military, legible. White with one amber accent; blood red only in Zombies, gold only for a kill by headshot. Edges: 40 units from the screen on every side; only the ammunition stands higher, above the reach of every gun.

**What is on the screen has to help in that moment.** Always: the map, the score on a small dark plate, the crosshair. Everything else comes when it is needed and goes again: ammunition from the first shot until the magazine is full again, and for a moment after a spawn, a grenade or a change of weapon; the rewards for a streak after a kill, while the next one is one kill away and when one is ready; stance and sprint while they change; the names of friends only when you look at them, those of enemies never.

A boss has his name and his health at the top of the screen for as long as he is here.

**A good shot is answered where the eye is.** The hit marker: white tick for a hit, gold for the head, heavy red for a kill; a kill by headshot has a sign of its own, four posts that thin to a hair, in gold, shut in a tenth of a second and gone after half a second. Beside the crosshair and just above the horizon, where on level ground nobody's head reaches, one word for the best thing about the shot and the points under it, gone after about a second. The word lands together with its sound and the pulse of the pad, 0.2 s after the shot. More of the same counts up in the same place (Headshot ×2), what is rarer takes it over (Triple kill), everything else is only points. The word is gold when the shot was to the head.

## The goal: a DMG a friend can test

The end result is `HARDSCOPE.dmg`, sent to a friend who installs it on their own Mac, plays, and gives feedback. `Tools/make_dmg.sh` makes it. The first one was beta 1 (0.1.453, 23 December 2026); it has neither the White House nor playing together.
- It must work on a Mac that has never seen this project: Intel or Apple silicon (native plugins are universal binaries), macOS 12 or later, other screen sizes, no absolute paths, no editor-only code, sensible first-launch defaults and automatic quality for weaker machines.
- The friend may use a mouse or a gamepad. The first launch must work out what they have and teach that, trackpad or not.
- The menu shows the version. Credits are in the game, because CC BY requires them in anything shared.
- Nothing is sent anywhere by the game. Only while friends play together do their Macs talk to each other, inside their own network.

## The visual review (the owner's idea, 23 December 2026)

This is the plan as it was. The reels and the page are there: `docs/REVIEW_REEL.md`, `Tools/review/README.md`.

"I want to dial in some of the visuals and animations. Let's plan to at some point put in some work and swarm it. Let's gather a bunch of images and hey maybe so videos / gifs and set up a full visual review."

1. **The reel.** Stills and short clips (60 pictures a second, 3 to 10 seconds, looping) out of the finished game, always from the same places, so that a later reel can be laid beside it. Each one has a number:
   **G** guns in the hand (raise, sway, walk, sprint, aim, fire, reload, melee), **A** soldiers (gaits, crouch, slide, jump, climb, reload, being hit, dying), **Z** undead and hounds (gaits, attack, windows, losing limbs, dying), **F** effects (flash, impacts per material, grenades, smoke, fire, blood, nuke), **M** maps (ten places and one slow flight each), **H** HUD and menus (hit, kill, medals, kill cam, end screen, loadout).
2. **The page.** A local page on this Mac (`Review/`, not in git): plays the clips, also at a quarter of the speed and picture by picture, and shows the last reel beside the new one. Per number: Love it, Fine, Fix it, and a note. The notes land in a file the agents can read.
3. **The sprint.** Every "Fix it" becomes one small task, together with what is left of `docs/CRITIQUE.md`. Then the same reel again, before and after, until the owner is happy.

The reel is shot after the visual tasks that are running now have landed, so that nobody judges what is already being changed.

## Attachments and camos (the owner's wish, 23 December 2026: "simple at first")

This is the plan as it was; what is in the game stands in `docs/GEAR.md`. Different from the plan: the extended magazine costs only reload time, the brake also widens the spread from the hip, and a sniper rifle always keeps its scope.

- **Three slots, one choice each.** Sight: iron, red dot, holo, 3x (snipers: their scope or iron). Muzzle: none, suppressor (quieter, no dot on the minimap, a little less range), brake (less climb, louder). Magazine: standard, extended (half as many rounds more, slower to raise and reload).
- **Every choice costs something**, two numbers at most, shown as bars that move when you pick it. No attachment may break the 0.2 s quickscope of the Longbow.
- **Felt as well**: a suppressor makes the kick in the pad softer and drier, a brake sharper.
- **Camos: eight patterns that work on every gun** (woodland, desert, urban, tiger, winter, digital, carbon, rust), laid over the gun's own wear, so metal stays metal. Gold as the ninth, earned with 50 headshots on that gun. The Forge's etching stays its own thing.
- **Where:** in the loadout screen on the gun itself, turning on its bench. Bots use them too. In Zombies the box and the Forge keep their guns as they are.
- Order: data and mounting points, camo shader, models, loadout screen, bots.

## After the beta: open source

The owner wants to publish the game (decided 23 December 2026): once there is a "beta release v1" with its DMG, the project moves to a public git repository on **their own personal account, not in any organisation**. It would be their first open source project, and is also meant to show what the most capable AI models can build. Nothing is published before they say so.

What that asks of everybody already now:
- Everything in the repository must be allowed to be passed on: CC0, CC BY, OFL, MIT, Apache. Author and licence in `Tools/assets/credits.json`, always. No file from any other game, ever.
- No personal data, home folder paths, account names or keys in files, scenes, builds or logs.
- Code and docs that a stranger can follow: what it is, how to open it, how to build it, how to rebuild the art.
- Other games' names and brands stay out of the game, its store text and its pictures.

## Playing together: what is there, and what may come

Friends on one Wi-Fi play together since the evening of 23 December 2026 (docs/MULTIPLAYER.md). **Not there:** play over the internet, Zombies together, Domination and Gun Game together. Whoever wants to build one of them finds the doors open:
- Everything that changes the match goes through Core: `Actor.ApplyDamage`, `Ballistics`, `GameEvents`, the mode's rules. No other module changes health, score or spawns directly.
- What a player *wants* (move, look, fire, use) is kept apart from what then happens, so the same code can be fed by a person, a bot or a network.
- `Local.Player` means "the person at this Mac". Nobody may assume that there is exactly one human.
- The match knows only `INetBus`, never the socket: a server on the internet would be another `INetBus`.

## Later, maybe: a better logo and app icon (the owner's wish, 23 December 2026)

"i feel like we could make a better game logo / app icon... but maybe thats future work". **Recorded only.** What is there now: the sight of a rifle over hills at sunset, drawn by `Tools/assets/app_icon.py`; the lettering of the menu is a typeface, not a logo. The icon of the disk image (`Tools/dmg/icon.py`) is drawn from the app icon, so it follows by itself.

## Later, maybe: the Hardscope mode (the owner's idea, 23 December 2026)

A special mode that lives up to the game's name. **Recorded only: do not build it until the owner says so.** They want to work it out once the game is more stable.

In their words: "a special game mode thats meant for 1v1 sniping where you can aim/scope but if you aim for too long (hardscope) then you either start taking a bunch of damage or you just die... idk yet because i will have to figure it out".

Theirs to decide: whether staying scoped too long **drains health fast** or **kills outright**, how long is too long, and everything else about the rules.

Notes from the lead, only suggestions:
- What it could build on: Snipers Only already has the loadout rules, a rifle is accurate about 0.2 s into the aim and sway starts after 0.6 s, so "too long" has a natural place somewhere after that.
- The warning could be felt: a heartbeat in the trackpad that speeds up as the limit comes closer.
- Drain and instant death could both be tried as one setting before choosing.
- Against a bot it needs nothing new, and since friends can play Snipers Only together, neither does it against a friend.
