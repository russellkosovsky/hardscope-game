# The visual review: films, stills, notes

The owner looks at films and stills of the finished game on a local page, marks each one (Love it, Fine, Fix it) and pins notes to spots. Every "Fix it" becomes a small task; then the same number is shot again and the page shows both, side by side or under a slider.

## Write a reel
One scenario per letter, next to the helpers it needs: `ReelG` (Player/Scenarios), `ReelA` (Characters/Scenarios), `ReelZ` and `ReelF` (Harness/Matrix, on the shared `ReelStage`), `ReelM` (Harness), `ReelH` (UI/Scenarios). The recorder is `Assets/Game/Harness/Reel.cs`:

    yield return t.Film("G01", "P9: raise, aim, fire, reload", 8);      // 8 seconds, waits for the end
    t.Film("G02", "Carbine: the same", 8);                               // 8 seconds, while the script goes on
    var film = t.Film("G03", "Longbow: quickscope"); ... film.Cut();     // until you say so (a minute at most)
    yield return t.Still("G04", "Carbine, close", look: "Metal or plastic?");   // one picture; always with yield return
    film.Hold = true; ... film.Hold = false;                             // a cut inside a film: change gun, place or camera meanwhile
    if (t.Wants("G05")) { ... }                                          // skip the preparations when it is not asked for

- Last arguments: `cam` (default: what the player sees), `hud: true` (off by default; **a sniper's scope is part of the HUD**), `look` (the question to the owner).
- `Reel.Eye(from, at, fov)` makes a camera and makes it the eyes of the game, `cam.Aim(from, at)` moves it.
- A film has 60 pictures a second of game time however slow the Mac is, 1600 x 1034. A still is the owner's whole screen, 3456 x 2234, one frame after the call. Both as sharp as the game on their Mac, after reflections and fog have settled.
- 3 to 10 seconds, starting with the action. Same places, light and seeds every time (`Random.InitState`), so that before and after can be compared.

**Numbers**: letter and two digits: **G** guns in the hand, **A** soldiers, **Z** undead, hounds, machines, power-ups, **F** effects, **M** maps, **H** HUD and menus, **N** playing together, **S** sounds (cut out of a recording by `Tools/review/sound.py`), **W** the White House (`ReelW`; pictures that give the secret away never go on the page, the owner may want to find it themselves). A number keeps its meaning for ever: never give it to something else, new things get new numbers. **Titles** say what is seen, in the owner's plain words. `look` is one short question.

## The numbers of G and A
Guns in the hand (`ReelG`) and soldiers (`ReelA`). Every gun runs the same course; the soldiers move at the bots' speeds and are hit by real bullets; A29 and A30 are real matches, so they differ a little from shoot to shoot. All of G takes 4 to 12 minutes and all of A 6 to 8, depending on how busy the Mac is: give them `--seconds 300`.

| Number | What is seen | Where | |
|---|---|---|---|
| G01 | P9: raise, walk, sprint, aim, fire, reload | Drydock | 7 s |
| G02 | Carbine, from the hip | Drydock | still |
| G03 | Carbine: a long burst through the sight | Drydock | 3 s |
| G04 | R-357: raise, walk, sprint, aim, fire, reload | Drydock | 8 s |
| G05 | MX-9: raise, walk, sprint, aim, fire, reload | Drydock | 8 s |
| G06 | SMG-45: raise, walk, sprint, aim, fire, reload | Outpost | 8 s |
| G07 | VK-4 Carbine: raise, walk, sprint, aim, fire, reload | Drydock | 8 s |
| G08 | KR-74: raise, walk, sprint, aim, fire, reload | Outpost | 8 s |
| G09 | HMG-60: raise, walk, sprint, aim, fire, reload | Outpost | 11 s |
| G10 | SPX-12: raise, walk, sprint, aim, fire, reload | Outpost | 8 s |
| G11 | Double Deuce: raise, walk, sprint, aim, fire, reload | Drydock | 7 s |
| G12 | Longbow .338: raise, walk, sprint, aim, fire, reload | Outpost | 8 s |
| G13 | Warden 98: raise, walk, sprint, aim, fire, reload | Drydock | 8 s |
| G14 | Reaper .50: raise, walk, sprint, aim, fire, reload | Outpost | 8 s |
| G15 | GL-6: raise, walk, sprint, aim, fire, reload | Outpost | 9 s |
| G16 | ARC-9: raise, walk, sprint, aim, fire, reload | Blackstone | 8 s |
| G17 | Inferno: raise, walk, sprint, aim, fire, reload | Blackstone | 9 s |
| G18 | Knife: raise, walk, sprint, stab, slash | Drydock | 5 s |
| G19 | P9: last round, reload from empty | Drydock | 3 s |
| G20 | VK-4 Carbine: last round, reload from empty | Outpost | 3 s |
| G21 | KR-74: last round, reload from empty | Outpost | 4 s |
| G22 | Longbow .338: last round, reload from empty | Outpost | 4 s |
| G23 | Longbow .338: two quickscopes | Outpost | 4 s |
| G24 | Warden 98: two quickscopes | Drydock | 4 s |
| G25 | Sprint and slide | Drydock | 3 s |
| G26 | Jump and landing, standing and running | Outpost | 4 s |
| G27 | Climbing over sandbags | Outpost | 2 s |
| G28 | Swapping: carbine, pistol, carbine | Drydock | 3 s |
| G29 | A blow with the rifle in the hands | Outpost | 3 s |
| G30 | Throwing a frag grenade | Outpost | 5 s |
| G31 | Throwing a smoke grenade | Outpost | 7 s |
| G32 | Walking up to a wall and along it | Drydock | 3 s |
| G33 | Holding your breath in the scope | Outpost | 6 s |
| G34 | Pistol, iron sights | Drydock | still |
| G35 | Rifle, iron sights | Outpost | still |
| G36 | Carbine, its own sight | Drydock | still |
| G37 | Carbine with the holo sight | Outpost | still |
| G38 | MX-9 with the 3x scope | Outpost | still |
| G39 | Longbow, through the scope | Outpost | still |
| G40 | KR-74, close | Outpost | still |
| G41 | R-357, close | Drydock | still |
| G42 | Longbow, close | Outpost | still |
| G43 | Glove with a grenade, close | Outpost | still |
| G44 | Climbing onto a stack and jumping down | Drydock | 3 s |
| G45 | KR-74 with the dot sight | Outpost | still |
| G46 | HMG-60: a burst from the hip to the last round, reload from empty | Outpost | 9 s |
| G47 | Warden 98: last round, reload from empty | Drydock | 5 s |
| G48 | KR-74: a long burst through the sights | Drydock | 3 s |
| G49 | SMG-45: a long burst through the sights | Drydock | 3 s |
| G50 | HMG-60: a long burst through the sights | Drydock | 4 s |
| A01 | Soldier: walk, sprint, stop | Outpost | 5 s |
| A02 | Both teams side by side | Outpost | still |
| A03 | Running | Drydock | 3 s |
| A04 | Sprinting | Drydock | 3 s |
| A05 | Strafing right and left, gun up | Drydock | 5 s |
| A06 | Walking backwards, gun up | Outpost | 3 s |
| A07 | Crouching down, sneaking, standing up | Outpost | 5 s |
| A08 | Sprint, slide, up again | Drydock | 3 s |
| A09 | Running jump and landing | Outpost | 3 s |
| A10 | Climbing over sandbags | Outpost | 3 s |
| A11 | Stairs, up and down again | Drydock | 6 s |
| A12 | Turning on the spot | Outpost | 5 s |
| A13 | Aiming high and low | Outpost | 5 s |
| A14 | Firing a rifle | Drydock | 3 s |
| A15 | Firing a pistol | Drydock | 3 s |
| A16 | Firing a pump shotgun | Outpost | 3 s |
| A17 | Firing a bolt-action rifle | Outpost | 4 s |
| A18 | Reloading, a magazine | Outpost | 3 s |
| A19 | Reloading, shells | Outpost | 5 s |
| A20 | Throwing a grenade | Outpost | 3 s |
| A21 | Knife stab, seen from the side | Outpost | 3 s |
| A22 | Hit by three bullets, still standing | Outpost | 3 s |
| A23 | Killed: shot in the head | Outpost | 4 s |
| A24 | Killed: a burst in the chest while running | Outpost | 4 s |
| A25 | Killed: shot in the legs while sprinting | Outpost | 4 s |
| A26 | Killed: shotgun from two steps away | Drydock | 3 s |
| A27 | Killed: sniper, from the side | Drydock | 3 s |
| A28 | Killed: a grenade at his feet | Drydock | 4 s |
| A29 | Bots fighting on Drydock | Drydock | 9 s |
| A30 | Bots fighting on Outpost | Outpost | 9 s |
| A31 | Alpha, body 1: front and back | Outpost | still |
| A32 | Alpha, body 2: front and back | Outpost | still |
| A33 | Alpha, body 3: front and back | Outpost | still |
| A34 | Alpha, body 4: front and back | Outpost | still |
| A35 | Alpha, body 5: front and back | Outpost | still |
| A36 | Bravo, body 1: front and back | Outpost | still |
| A37 | Bravo, body 2: front and back | Outpost | still |
| A38 | Bravo, body 3: front and back | Outpost | still |
| A39 | Bravo, body 4: front and back | Outpost | still |
| A40 | A blow with the rifle in the hands | Outpost | 3 s |

## Shoot it
    python3 -I Tools/app.py play ReelG .swarm/g --seconds 120                      # for yourself, pictures land in .swarm/g
    python3 -I Tools/app.py play ReelG .swarm/g --seconds 120 --only G01,G07       # just these
    python3 -I Tools/app.py play ReelG .swarm/g --seconds 120 --reel               # for the owner's page, once it has landed

`--reel` writes to `Review/reels/<date>_<commit>/` in the landing repo (not in git): `G01.mp4`, `G01_small.mp4`, `G01.jpg`, `G01.json`. Scenes and art are those of the base build (`"build"` in the json), code is yours. If it crashes at once with "Position out of bounds", somebody has changed saved fields since that build: wait for the next one in `builds` of the work folder (`python3 -I Tools/where.py work`).

Look at your films before the owner does: `Tools/review/film sheet G01.mp4 out.jpg 12 [from] [to]` puts pictures of it on one sheet, `film picture G01.mp4 out.png 141` takes one out, `film check G01.mp4` finds doubled pictures and wrong times.

## Reel M: maps
`ReelM` (Harness), all of it in about four minutes. It goes from map to map: a flight with bots alive (Blackstone and the range without), then stills of the empty map, then the same map with a player for the gun in the hand. The places are plain numbers in the script. After a map has changed, look at its numbers again; the log says "careful, M11 flies through something" when a flight touches a wall. M01-10 Drydock, M11-20 Outpost, M21-30 Blackstone without power, M31-35 with it, M41-50 Highline, M51-57 practice range.
| | |
|---|---|
| M01 film | Drydock: along the quay, under the crane, to the shed |
| M02 | Drydock: first look after the spawn |
| M03 | Drydock: first look from the other side |
| M04 | Drydock: the plaza under the crane, flag B |
| M05 | Drydock: flag C between the containers |
| M06 | Drydock: the view from the crane |
| M07 | Drydock: between the racks in the shed |
| M08 | Drydock: container door at arm's length |
| M09 | Drydock: hiding in an open container |
| M10 | Drydock: carbine in the hand on the quay |
| M11 film | Outpost: from the gate to the crashed helicopter |
| M12 | Outpost: first look after the spawn |
| M13 | Outpost: first look from the other side |
| M14 | Outpost: the crashed helicopter, flag B |
| M15 | Outpost: flag C at the vehicle shed |
| M16 | Outpost: the view from the watchtower |
| M17 | Outpost: the operations room in the bunker |
| M18 | Outpost: sand wall at arm's length |
| M19 | Outpost: hiding in the trench |
| M20 | Outpost: KR-74 in the hand by the gate |
| M21 film | Blackstone without power: down the ward corridor |
| M22 | Blackstone: first look when the game starts |
| M23 | Blackstone without power: the ward of the first rounds |
| M24 | Blackstone without power: the dining room |
| M25 | Blackstone without power: the house from the courtyard |
| M26 | Blackstone without power: moon in the upper corridor |
| M27 | Blackstone without power: a corner upstairs |
| M28 | Blackstone: peeling wall at arm's length |
| M29 | Blackstone without power: the day room, a place to hold out |
| M30 | Blackstone without power: P9 in the hand in the corridor |
| M31 film | Blackstone with power: down the ward corridor |
| M32 | Blackstone with power: the ward of the first rounds |
| M33 | Blackstone with power: the dining room |
| M34 | Blackstone with power: the house from the courtyard |
| M35 | Blackstone with power: the corridor from the other end |
| M41 film | Highline: over the open bridge, the city below |
| M42 | Highline: first look after the spawn |
| M43 | Highline: first look from the other side |
| M44 | Highline: the deck round the crane mast, flag B |
| M45 | Highline: flag A by the containers |
| M46 | Highline: the view from the cabin roof |
| M47 | Highline: the passage through the concrete core |
| M48 | Highline: concrete at arm's length |
| M49 | Highline: hiding on the hung deck below |
| M50 | Highline: MX-9 in the hand on the bridge |
| M51 film | Practice range: past the trigger wall and out to the targets |
| M52 | Practice range: first look at the lanes |
| M53 | Practice range: the trigger wall |
| M54 | Practice range: the corner where you try the trigger |
| M55 | Practice range: guns on the wall at arm's length |
| M56 | Practice range: along the benches |
| M57 | Practice range: what you hold when you arrive |

## Reel F: effects
32 films, about four minutes for all. The four maps come one after the other, so `--only` numbers of one map are quickest. Everything is staged: same place, same seconds, same random seed.

| number | what is seen | where |
|---|---|---|
| F01 | Frag grenade at 15 metres | Outpost |
| F02 | Bullet hits on concrete | Highline |
| F03 | Bullet hits on metal | Drydock |
| F04 | Bullet hits on wood | Highline |
| F05 | Bullet hits in sand | Outpost |
| F06 | Bullet hits on tiles | Blackstone |
| F07 | Bullet hits on glass | Highline |
| F08 | Muzzle flash by day: pistol, SMG, carbine, machine gun, shotgun, sniper | Outpost |
| F09 | Muzzle flash by night: the same six | Blackstone |
| F10 | Tracers across the yard, from the side | Drydock |
| F11 | Shells flying out of an AK | Drydock |
| F12 | Blood: three hits in the body, from the side | Outpost |
| F13 | Blood: headshot, from the side | Outpost |
| F14 | Frag grenade at 5 metres | Outpost |
| F15 | Smoke grenade from outside | Outpost |
| F16 | Walking through the smoke | Outpost |
| F17 | Flash bang: looking straight at it | Drydock |
| F18 | Sticky: thrown, sticks, blows | Outpost |
| F19 | GL6: two shells at 12 metres | Outpost |
| F20 | Inferno: the flame jet, and what it leaves burning | Blackstone |
| F21 | ARC-9: lightning jumps from one to the next | Blackstone |
| F22 | Mortar strike at 20 metres | Outpost |
| F23 | Gunship: in the sky, then what it does to three soldiers on the ground | Outpost |
| F24 | The nuke, from the last second to the end | Drydock |
| F25 | Three hits, nearly dead, and back again | Highline |
| F26 | Outpost: the burning wreck, embers, dust and heat | Outpost |
| F27 | Drydock: evening haze and water at the quay | Drydock |
| F28 | Highline: dusk over the city | Highline |
| F29 | Blackstone: rain and fog in the yard | Blackstone |
| F30 | Drydock: a window of the shed: one round, a second, a burst, a load of shot | Drydock |
| F31 | Highline: a frag grenade in front of the glazing | Highline |
| F32 | Blackstone: an old sash window at night | Blackstone |

## Reel Z: the dead, the machines
Films Z01 to Z39 (only Z02 is a still), stills Z40 to Z58, all on Blackstone, about five minutes for all. The same seed is the same body. Z27, Z28, Z34 and Z35 are one moment from four places and are shot together; Z36 is the same moment in a fresh night, with the player's own eyes.

| number | what is seen |
|---|---|
| Z01 | Walkers in the start ward, coming for you |
| Z02 | Dead Eye without power |
| Z03 | Walk: three bodies, from the side and coming at you |
| Z04 | Jog: the same |
| Z05 | Out of the ground and into a sprint: three bodies, then the same three from the side |
| Z06 | Crawl: legs gone, still coming |
| Z07 | A horde of 24 across the yard |
| Z08 | Tears the last boards off and climbs in |
| Z09 | Two of them reach you and strike |
| Z10 | The Brute: out of the ground, walks, swings |
| Z11 | Loses an arm and keeps coming |
| Z12 | Loses the legs, falls, crawls on |
| Z13 | Loses the head |
| Z14 | Dies walking: three rounds in the chest |
| Z15 | Dies close: a shotgun at three metres |
| Z16 | Dies running: shot in the sprint |
| Z17 | Dies by a grenade: three at once |
| Z18 | Burning: walks on in flames, then falls |
| Z19 | Hounds arrive with the lightning |
| Z20 | Hounds running, from the side and coming at you |
| Z21 | Hounds jump and bite |
| Z22 | A hound shot in its run |
| Z23 | Buying and drinking Dead Eye |
| Z24 | The crate opens: a Reaper |
| Z25 | The crate has had enough and leaves |
| Z26 | The Forge takes the carbine and gives it back |
| Z27 | The breaker is thrown |
| Z28 | The lights come on, seen from the yard (from the fence since 23 December, so that the house, its sign and the theatre are in one picture; before that only the theatre) |
| Z29 | The trap: four walk into the lightning |
| Z30 | The six power-ups: Resupply, Deathblow, Double Pay, Nuke, Barricade, Crate Sale |
| Z31 | Taking the Nuke with ten of them around |
| Z32 | The last one falls, the quiet (cut short), a new round begins |
| Z33 | Second Wind: down, and up again |
| Z34 | The lights come on, the front of the house |
| Z35 | The lights come on in the long hall upstairs |
| Z36 | Throwing the breaker, through your own eyes |
| Z37 | Buying and drinking Dead Eye, from the side of the machine |
| Z38 | Buying and drinking Quickhands |
| Z40 | Fleetfoot without power |
| Z41 | Hair Trigger without power |
| Z42 | Ironhide without power |
| Z43 | Quickhands without power |
| Z45 | The Forge without power |
| Z46 | The trap's switch without power |
| Z47 | The breaker, not thrown yet |
| Z50 | Dead Eye with power |
| Z51 | Fleetfoot with power |
| Z52 | Hair Trigger with power |
| Z53 | Ironhide with power |
| Z54 | Quickhands with power |
| Z55 | Second Wind (runs without power) |
| Z56 | The Forge with power |
| Z57 | The trap's switch with power |
| Z58 | The crate, waiting |

## Reel W: the White House
`ReelW` (Harness/Matrix): W01 to W19 rooms and grounds, W20 to W29 the special undead, W30 to W39 bosses, W40 to W49 machines, traps, doors, W50 and up furniture and portraits. **The secret stays a secret:** nothing here shows a step of it, its last boss or the end. The rooms before the generator runs are filmed without power, those behind it with. Numbers without a line are still free.

| Number | What is seen | |
|---|---|---|
| W01 | The house from the lawn: a shell has gone through the wall, brick and laths show | 6 s |
| W02 | Entrance Hall: where the night begins | 6 s |
| W03 | Cross Hall: down the red carpet | 6 s |
| W04 | Blue Room: eleven camp beds, all turned to the windows | 6 s |
| W05 | State Dining Room: the table for forty became a sick bay, and somebody still lies on it | 6 s |
| W06 | Red Room: they burned the house to stay warm | 6 s |
| W07 | East Room: the ceiling of the ball room is down | 6 s |
| W08 | Green Room: the wall of the missing, now with their faces | 6 s |
| W09 | Rose Garden: the graves, and one that is empty | 6 s |
| W10 | West Wing: the corridor | 6 s |
| W11 | Oval Office | 6 s |
| W12 | East Wing: colonnade and cloakroom | 6 s |
| W13 | The small cinema: the audience is still here | 6 s |
| W14 | The bunker, before the power | 6 s |
| W15 | Situation room: the ones who stayed seated | 6 s |
| W16 | The tunnel under the house: one of them got this far | 6 s |
| W17 | The vault: soot, brick and the Forge | 6 s |
| W18 | Upstairs: the long hall, its worn carpet and the covered ones | 6 s |
| W19 | From the balcony over the lawn | 6 s |
| W20 | The man in the dark suit comes through the rose garden | 4 to 8 s |
| W21 | He strikes | 4 to 8 s |
| W22 | Shot in the body: the vest holds, then breaks; the head is open | 7 s |
| W23 | The swollen suit comes down the tunnel | 4 to 8 s |
| W24 | Shot among the others, it takes them with it | 6 s |
| W25 | It bursts beside you | 4 to 8 s |
| W26 | The woman at the end of the hall upstairs | 4 to 8 s |
| W27 | She breathes in and screams: the lamps go out | 4 to 8 s |
| W28 | One shot while she breathes in, and there is no scream | 4 to 8 s |
| W29 | The three special ones side by side | still |
| W30 | The Butler enters | 7 s |
| W31 | He holds the silver tray before him: from the front nothing gets through | 5 s |
| W32 | He throws the tray, and while it flies he is open | 5 s |
| W33 | He strikes | 4 s |
| W34 | He rings for the waiters | 6 s |
| W35 | The Butler goes down on his knees and falls, his tray rolls away | 9 s |
| W36 | The Gardener comes out of the snow | 7 s |
| W37 | Shears as long as a man | 4 s |
| W38 | Roots break out of the ground where you stood | 6 s |
| W39 | The Gardener goes down on his knees and falls, the shears stay standing | 9 s |
| W40 | A tonic machine without power | still |
| W41 | The generator: dark, the dials, lamp after lamp, the engine, through the player's own eyes | 10 s |
| W42 | The Forge in the vault | still |
| W43 | The crate in the ball room | still |
| W44 | Both levers are thrown: the blast door to the vault opens | 8 s |
| W45 | A gun on the wall: chalk, the price and a candle, through the player's own eyes | 6 s |
| W50 | Situation room: he never left his screens | 6 s |
| W51 | The lawn: somebody laid them in a row and covered them | 6 s |

## Reel H: HUD and menus
`ReelH` (UI/Scenarios), always with the HUD on top. All of it is the real game: matches on Outpost (H01 with a sniper rifle, H02 the flags) and Drydock with bots that stand still where a kill has to happen, Zombies on Blackstone, the real menus.
| | |
|---|---|
| H01 film | Hits, a headshot, medals, then you are hurt |
| H02 | Domination: flags, score, map |
| H03 film | Hit, kill, headshot, triple kill |
| H04 film | Earning a mortar strike and calling it |
| H05 film | Shot at from the right, the left and behind, down to your last health |
| H06 film | Death, kill cam and back in the fight |
| H07 film | Taking flag B |
| H08 film | The last kill, the result and the scoreboard |
| H09 film | Zombies: shots for points, a gun off the wall, the next round |
| H10 film | From the main menu into the match |
| H11 film | Choosing a class |
| H12 film | Trackpad settings: the gauge follows your finger |
| H13 | Main menu |
| H14 | Choosing map and mode |
| H15 | Class editor |
| H16 | Settings: the trackpad |
| H17 | Pause |
| H18 | Scoreboard in the middle of a match |
| H19 | End screen after a victory |
| H20 | End screen of a Zombies game |
| H21 | Zombies: round, points, ammunition |
| H22 | Choosing a class before the match |
| H23 | The very first start: an offer to practise |

## The page
    python3 -I Tools/review/serve.py --start --open    # for the owner: starts it in the background and shows it in the browser. Agents: without --open. --stop ends it
    python3 -I Tools/review/serve.py --notes           # for agents: what is to be fixed, with a picture of every pinned spot
    python3 -I Tools/review/serve.py --perks           # for agents: what the owner chose on the page about the perks

Notes are in `Review/notes.json` (its first line explains it). Of each number the page shows the newest version; the marks of older ones stay as "Last time". After a fix: land, shoot that number with `--only ... --reel`, look at it beside the old one.

**The perks** of the zombies mode have a page of their own, `/perks`, linked from the bar: the six machines with what they really do, five names each on the real sign, ideas for more, wishes. Texts and numbers are in `Tools/review/perks/data.json`; `paint.py` beside it paints the signs into the photos. Choices are in `Review/perks.json`.
