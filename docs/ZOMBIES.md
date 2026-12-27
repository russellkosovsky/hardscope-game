# Zombies: the pace of a night

Two maps: **Blackstone** (called Blackridge in the code and in the commands below) plays by the numbers in `Assets/Game/Zombies/Mode/ZmRules.cs` (guns in `WeaponTuning.cs`), the **White House** by a sheet of its own on top of them. The first half of this page says what Blackstone's numbers lead to in play and why they are what they are; from "A map's own numbers" on it is about what the White House does differently. The idea of the mode is in DESIGN.md. Nothing here gives the secret of the White House away.

## The table (Blackstone)

Measured on 23 Dec in the finished game on Blackstone: the real player with real recoil, spread, ammunition and speed, moved by hands like a person's on a trackpad (`NightHands`: about a third of a second until somebody new is noticed, an unsteady finger, 35 to 70 % hits, walks backwards while shooting, runs when caught) and sensible shopping (`ZmNight`). Rounds 1 to 6 are two nights, one with average and one with good hands; 7 to 16 one night with good hands; 17 to 25 another, which began in round 17 with what such a player has by then (forged carbine, KR-74, four tonics, all doors). One or two nights are no average: read the columns as a shape, not to the second.

| Round | Undead | Health | Seconds at least | Seconds, clumsy hands | Of these nobody to shoot | Points earned | Bought | Hits to kill, plain | From the Forge | Blows taken |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 6 | 150 | 12 | 31 | 16 | 700 | door to the corridor | 3 / 2 / 1 | 1 / 1 | 0 |
| 2 | 8 | 250 | 15 | 62 | 32 | 1200 | R-357 | 4 / 2 / 1 | 1 / 1 | 2 |
| 3 | 13 | 350 | 23 | 74 | 26 | 1300 | Second Wind, door to the yard, VK-4 Carbine | 6 / 3 / 1 | 2 / 1 | 4 |
| 4 | 18 | 450 | 31 | 76 | 18 | 1850 | R-357 ammunition, door to the yard, carbine ammunition | 7 / 4 / 1 | 2 / 1 | 4 |
| 5 | 24 | 550 | 39 | 113 | 25 | 3250 | VK-4 Carbine, door to the boiler room, power, Second Wind | 9 / 5 / 1 | 2 / 1 | 13 |
| 6 | 27 | 650 | 42 | 88 | 22 | 2850 | door to the boiler room, power, Second Wind, carbine ammunition | 11 / 5 / 1 | 3 / 2 | 13 |
| 7 | 28 | 750 | 41 | 92 | 32 | 3200 | a box pull, an HMG-60 out of it, Ironhide | 12 / 6 / 2 | 3 / 2 | 16 |
| 8 | 28 | 850 | 39 | 78 | 24 | 1650 | Second Wind, Ironhide | 14 / 7 / 2 | 3 / 2 | 30 |
| 9 | 29 | 950 | 38 | 159 | 53 | 3350 | Ironhide | 15 / 8 / 2 | 4 / 2 | 35 |
| 10 | 34 | 1045 | 42 | 129 | 47 | 3700 | HMG ammunition | 17 / 8 / 2 | 4 / 2 | 44 |
| 12 | 37 | 1264 | 41 | 94 | 27 | 3150 | the Forge (HMG) | 20 / 10 / 2 | 5 / 3 | 19 |
| 13 | 40 | 1391 | 42 | 210 | 72 | 5550 | Fleetfoot, Dead Eye, the Forge (carbine) | 22 / 11 / 3 | 5 / 3 | 77 |
| 14 | 42 | 1530 | 42 | 102 | 31 | 4000 |  | 24 / 12 / 3 | 6 / 3 | 41 |
| 15 | 44 | 1683 | 43 | 199 | 65 | 5300 |  | 26 / 13 / 3 | 6 / 3 | 84 |
| 17 | 46 | 2036 | 44 | over 300 | 86 | 6850 | the Forge (KR-74), Second Wind, Ironhide | 32 / 16 / 3 | 7 / 4 | 101 |
| 18 | 55 | 2240 | 44 | 143 | 55 | 5900 | ammunition for the forged KR-74 (4,500), Fleetfoot | 35 / 17 / 4 | 8 / 4 | 50 |
| 19 | 56 | 2464 | 44 | 139 | 51 | 5950 | Dead Eye, ammunition for the forged KR-74 (4,500) | 39 / 19 / 4 | 9 / 5 | 52 |
| 20 | 60 | 2710 | 45 | 136 | 51 | 4050 | ammunition for the forged KR-74 (4,500) | 42 / 21 / 4 | 10 / 5 | 39 |
| 22 | 67 | 3280 | 46 | 239 | 70 | 8900 | ammunition for the forged KR-74 (4,500) | 51 / 25 / 5 | 12 / 6 | 92 |
| 23 | 73 | 3608 | 46 | 208 | 63 | 9800 | ammunition for the forged KR-74 (4,500) | 56 / 27 / 6 | 13 / 7 | 78 |
| 24 | 65 | 3968 | 46 | over 300 | 114 | 10650 | ammunition for the forged KR-74 (4,500) | 62 / 30 / 6 | 14 / 7 | 135 |
| 25 | 83 | 4365 | 47 | 292 | 77 | 13050 | ammunition for the forged KR-74 (4,500) | 68 / 33 / 7 | 15 / 8 | 113 |

- **Seconds at least** is the time the dead need to come in, however well one shoots. **Clumsy hands**: in a crowd these hands are much worse than a person (they shoot in a tenth of the time), so rounds from 7 on are quicker for people, and the blows are an upper bound. A blow that would end the night is counted and healed; that happened 2 to 21 times a round from round 7 on.
- **Hits to kill**: pistol / carbine / shotgun, then the forged carbine / the same with Hair Trigger; one hit in four to the head, at 8 m, worked out from the numbers. Measured: 4 to 6 rounds fired per kill with a forged KR-74, Hair Trigger and Dead Eye in rounds 18 to 25.
- **Hounds** come in round 5 or 6 and every four or five rounds after: 6 to 20 of them, 17 to 34 s, and always a Resupply at the end.
- The pause after a round was 7 s for rounds 1 to 6 and 10 s for the rest of this table; since 33c1baaa it is 7, 9 and then 11 s, with 3.5 s instead of 1.5 until the first one sets out. Add 2, 4 and 6 s to "nobody to shoot" in rounds 1, 2 and 3 to 6, and 3 s from round 7 on.

## What it should feel like, and what was changed for it (23 Dec)

- **Rounds 1 to 3 easy and short.** Round 2 was neither: 75 rounds of the P9 at 9 hits a kill ran dry, and the test player stood there with a knife (183 s for eight walkers, 13 blows). The P9 now does 1.6 instead of 1.1 times its damage to the undead (4 hits in round 1, 6 in round 2) and carries 90 in reserve; its Forge version is as strong as before. Round 2 now takes about a minute with 0 to 5 blows.
- **Rounds 4 to 13: time to learn walking backwards.** The dead jogged from round 4, some sprinted in round 6 and all of them in round 10. A jogger (3.4 m/s) can be shot while walking backwards (4.6 m/s); from a sprinter (5.4) one has to run, turn round and aim, which is what a trackpad is slowest at, and the test player lost every round from 6 on. Now a quarter jogs in round 4 and everybody in round 7; one in eight sprints in round 7, every other one in round 10, all from round 14. The gap between two of them shrinks by 5 % a round instead of 6. How much of the improvement is due to this and how much to better test hands was not measured apart.
- **Power by round 5 to 7.** Three doors, 3,000 points; the test player threw the switch in round 5 or 6, after a gun and Second Wind.
- **The box and the Forge are worth it.** 950 points turned about 10 carbine rounds a kill into 5 or 6 (HMG-60, rounds 7 and 9). The first forged gun comes in round 12 or 13, when the plain one starts to be slow.
- **No bullet sponges before round 20.** Forged and with Hair Trigger the carbine needs 5 hits in round 20 and 8 in round 25; without either it is 21 and 33, and that is what the points are for. From round 18 on filling up a forged gun (4,500) eats most of what a round earns (6,000): that is the end of the climb, on purpose.

## A map's own numbers and the special undead

`Resources/Zm/Rules_<scene>.json` (class `ZmSheet`) holds what one map does its own way: from when they run, how many at once, Brutes or none, price of the first Second Wind, and for every part of the map its boxes, its clothes and the kind it is known for. A map without such a file plays by `ZmRules`, exactly as before. Try numbers without a build: `-- -hsRules <absolute path>`.

| | Weakness | What it costs who does not see it | Avoided by |
|---|---|---|---|
| **Detail** | the head (6 hits instead of 24 in round 6); after 0.8 of his health in hits the vest breaks | 60 | a step aside: he lifts his arm 0.7 s before, and for the last 0.4 s he no longer turns |
| **Burster** | shot among others: the burst takes 0.7, the cloud 0.25 a second of an ordinary one's health | 50 down to 12 by the burst, 14 a second in the cloud, 0.6 speed | walking off when he stops and swells (1.2 s) |
| **Wailer** | any hit in the 1.5 s she breathes in; killed in the breath pays most | lamps out for 6 s, the others run for 4.5; 30 if she is the last and comes herself | hitting her, or a wall between |

In the White House rounds 10 to 16 are **the bad hours**: fear instead of health (`bad`, `roams` and `paces` in the sheet). Special ones come half as often again and sooner after each other, a Wailer may come in any part of the house, and the pace goes by a table, not by the two straight lines. Before and after them every number is as it was.

Who comes is decided when somebody is due (`ZmMix`): where the player is, not where the point is. Never more special ones at a time than the sheet says, 9 s between two; a kind that comes for the first time tonight waits until at most four others are about, and nobody new comes for 22 s or until it is dead. Measured (`ZmMeetings`, 16 meetings each on Blackstone, plain carbine, 150 health, average hands who know no weakness, five ordinary ones at once): with a Detail 62 health lost instead of 41, with a Burster 75 instead of 49, with a Wailer 103 instead of 54; knocked out 2, 2 and 6 times instead of 2, 1 and 4. Nearly all of it is done by the others meanwhile. They walk in from `ZmRiser` markers with `param` "detail", "burster", "wailer" while nobody looks there, else through windows and out of the ground like the others. They pay 150, 300 when the weakness was played (and drop something four times as often), a cloud that takes three pays 250 more.

### The rhythm of the White House and its events

With `bossFrom` and `rhythm` in the sheet every round has its place (`ZmSheet.SlotOf`, `m.Slot`); without them hounds come by chance as on Blackstone.

| Round | What |
|---|---|
| 1 to 3 | ordinary |
| 4, 9, 14 ... | something new: an event. In round 4 always the Dinner Bell; after that each of the four comes once before one comes again |
| 5, 10, 15 ... | meaner: a fifth less time between two of them, one more special kind at a time; in round 10 they run like one round later, from 15 on like two |
| 6, 11, 16 ... | hounds; from 11 on one time in three an event instead, and always where no hound can get in |
| 7, 12, 17 ... | a boss (`BossRules.Due`) and 60 % of the others |
| 8, 13, 18 ... | a breath after the boss: ordinary, three quarters of the number, but each of them tougher than any before |

| Event | Rules (`Mode/ZmEvents.cs`) |
|---|---|
| The Dinner Bell | half of them, all sprint (before round 7 they jog), everything pays double, no special kinds |
| Siege | no special kinds; all through the 3 to 6 windows around the player from which there is a way to them (the breaker opens parts of the house from inside: open is not yet connected), two boards already off each, half the time between two of them. Whoever goes 40 m away is followed as always |
| Blackout | every lamp of the house out, fires stay; three waves, the next after 40 s or 5 s after the last one fell |
| Whiteout | 85 % of them, one sees 12 m (weather: whoever listens to `HouseEvent`), they speak twice as often |

A test calls one with `m.Events.Next = "siege"` or `-hsEvent siege`. `ZmEventRounds` plays each as a round and then a night of 13; `-hsNight 0` leaves the night out.

## For somebody who has never played this (24 December)

All of it is data of the map (`Rules_ZM_WhiteHouse.json`); a map without it, Blackstone, looks and speaks as before.

- **Guns on the walls are signs** (`shop.signs`, `ZmSign`): drawn 1.6 times as large as the gun (a revolver more, a long rifle less) with a stroke of 2.5 cm, the price in chalk above, since the prompt stands below; from nine metres on they begin to glow and breathe. Pictures `Sign_*` and the figures `M_Figures`: `BuildZmChalk.Signs`, after a gun is added to `shop.walls`. The figures are laid out in the game, so a new price needs no new picture. Over each one the scene hangs a candle (`GunLamps` in BuildWhiteHouse.Lighting.cs, same list).
- **A door says where it leads**: "Open the door to the East Room, 750 points" (`areas[].name`; vault and oath have none on purpose).
- **Whatever needs power says where that is** (`power.where`), and it is told once in the quiet after round 1.
- **The throw of the breaker** (`power`, `ZmGenerator`, `ZmPowerGrid`): 0.7 s without light and sound, three coughs of the starter, at 1.62 s the engine catches, shakes, smokes, dust falls from the vault, the hands of the switchgear climb (`Needle` below the breaker's marker), then tube after tube away from the breaker (markers "start 1.75 tube"), one of them bursts, a siren turns once over the house, and from 5.2 s on the lamps of the house follow room by room.
- **The crate's light** has a name of its own per map (`shop.crateLight`).
- **The prompt** (all maps, `PromptPart`): a plate of ink just as wide as the words.
- **To try it in the finished game without a build**: `app.py play HouseLook .swarm/x -- -hsMap <map> -hsViews "..." -hsRules <the json> -hsArt <bundle of FxBundle.Art> -hsFx <bundle of FxBundle.Build>`; `-hsSay "words"` puts a prompt before the eyes on a map that sells nothing.

## What a map sells (guns, crate, Forge, ammunition)

The block `shop` in the same file (class `ZmShop`). Without it a map sells as Blackstone does: guns where its markers are, a crate with fixed odds, one step of the Forge, 4,500 for a forged gun's ammunition. The White House (and grenades for 250 under the west colonnade):

| On the wall | Price | One body hit | A second, with reloading | Body hits to kill in round 5 / 10 / 15 / 20 / 25 / 30, plain | forged once | twice |
|---|---|---|---|---|---|---|
| R-357, hall | 600 | 290 | 339 | 2 4 8 15 28 53 | 1 2 4 7 13 24 | 1 1 2 4 7 12 |
| Double Deuce, hall | 750 | 1080 a barrel | 283 (at 8 m) | 1 2 2 4 8 15 | 1 1 1 2 3 5 | 1 1 1 1 2 3 |
| SMG-45, dining | 1000 | 84 | 485 | 7 14 26 50 95 182 | 3 7 12 23 43 83 | 2 4 6 12 22 42 |
| SPX-12, ball room | 1250 | 760 a shell | 561 (at 8 m) | 1 2 3 6 11 21 | 1 1 2 3 5 10 | 1 1 1 2 3 5 |
| MX-9, Rose Garden | 1400 | 85 | 627 | 7 14 26 49 94 181 | 3 6 12 23 43 83 | 2 3 6 12 22 42 |
| Warden 98, lawn | 1500 | 946 | 677 | 1 2 3 5 9 17 | 1 1 2 2 4 8 | 1 1 1 1 2 4 |
| VK-4 Carbine, East Wing | 1600 | 111 | 738 | 5 11 20 38 72 138 | 3 5 9 17 33 63 | 2 3 5 9 17 32 |
| KR-74, West Wing | 2000 | 150 | 815 | 4 8 15 28 53 102 | 2 4 7 13 25 47 | 1 2 4 7 13 24 |
| Longbow .338, upstairs | 1800 | 1764 | 1140 | 1 1 2 3 5 9 | 1 1 1 2 3 4 | 1 1 1 1 2 2 |
| HMG-60, guards' cage in the bunker | 2750 | 170 | 1133 | 4 7 13 25 47 90 | 2 3 6 12 22 41 | 1 2 3 6 11 21 |
| Reaper .50, situation room | 3500 | 1390 | 1847 | 1 1 2 3 6 11 | 1 1 1 2 3 5 | 1 1 1 1 2 3 |

Against the health the map has since 24 December: 50 + 100 a round to round 7, then 14 % more each round (round 20: 4,120, round 30: 15,270). `ZmArms -hsParts table` prints it anew for the present numbers; with Hair Trigger half as many hits. Every gun does more a second to one of them than anything on a wall in the parts before it; `ZmArms` checks that. `force` is what makes some of them stronger here than on Blackstone. The ARC-9 out of the crate is held back here (`force`: 0.6 of its damage, the Forge makes 1.25 and 1.5 times of it instead of 2 and 4 times; `arcHands`: each jump of the arc hands on 80 % instead of 93 %), because it hits seven at a pull: why and what came of it is in docs/WHITEHOUSE.md, "How hard".

- **Crate.** Odds lean from the guns' own weights to better ones with luck = 0.6 x (round 3 to 18) + 0.4 x (share of the house that is open). Duds (what a wall near the start sells, or a fair gun) 53 % at the very beginning (67 % without the rule below), 40 % in round 10 and 30 % in round 20 with the whole house open (6,000 pulls each); ARC-9 or Inferno then 15 to 20 %. After two duds the next is none. A pull that ends with the crate leaving does not count.
- **The Forge twice.** 5,000; from round 15 on 15,000 for twice the damage again, a second name and one of four effects; 2,500 draws another, never the same. A twice forged gun is a copy of its `WeaponDef` with the same id (`Tempering`), so compare guns by id. What an effect does: `ZmTempers`, as a share of what the gun does in a second, at most 3 healths of the round a second. It pays the kill but not the hits.
- **Ammunition.** Plain: half the gun. Forged 3,000, twice 4,500, crate guns 4,200 and 6,300; the cabinet beside the cage fills any gun. With Hair Trigger, one hit in two and one in four of them to the head, a KR-74 costs in round 15 / 20 / 25 about 1,800 / 4,900 / 12,600 forged once and 1,500 / 3,700 / 9,600 forged twice (the old sum for the new health and prices, not played). From round 20 on that is as much as a round earns, so what keeps a gun going late are the Resupplies, about one in two rounds, and the second forging.

| Effect | What it does | Good for | Damage in 6 s to ten of them (round 20, health times 2.5, 24 body shots with a KR-74; one run each, a second differed by up to a quarter) |
|---|---|---|---|
| none, forged once | | | 11,800 |
| Fire | burns 5 s for 40 % of a second's damage, passes to two when one falls | a crowd one cannot stay to finish | 34,100, 3 dead |
| Lightning | every 0.7 s to three others within 5.5 m, 18 % each, stops them for a moment | holding a crowd | 41,200, 3 dead |
| Frost | 0.45 of their speed for 2.5 s; who falls frozen shatters, 12 % and cold to all within 2.6 m | getting away | 30,300, 2 dead |
| Burst | who falls takes 30 % from all within 2.6 m, four times a second at most | a dense crowd | 40,600, 2 dead |

A boss takes 0.15 to 0.2 % of his health a strike, at most about twice a second, no cold, no stun. What the pictures cost with 24 of them: no difference that could be seen, but on a very busy Mac (40 to 60 ms a picture with and without), so not proven.

Check: `python3 -I Tools/app.py play ZmArms .swarm/a --seconds 600 -- -hsMap ZM_WhiteHouse [-hsParts table,walls,crate,forge,look,effects,cost]`. New numbers without a build: `-hsRules <file>`.

## Ways in

The dead come from where they really have the shortest walk (`UndeadDirector.Measure`), not from the nearest point as the crow flies: somebody upstairs no longer gets a horde that needs a minute for the stairs, and a point that leads nowhere is never used. `ZmPlaces` stands a hero in all 45 places a person stands and checks that everybody arrives: the first walker is there after 3 to 4 s on average (11 at worst), the last after 10 (21).

## What brought you down

Every end says in one line why (`ZmFate`, set in `ZombiesMode.LastBreath` at the deadly blow): on the end screen under the survived rounds, and small under "You are down" while Second Wind runs. It looks back five seconds. What took most in them is the cause; if something else struck last, both are named ("A walker finished what the Butler began."). The dead are counted, each once, by kind ("Torn down by three runners and a hound."); if the magazine was being changed at the deadly blow and one of the dead struck it, that is the line ("Reloading with four of them in the room.": within eight metres, nothing between, a ceiling above; outside "around you").

- Rules for a new line: true every time it appears, dry, never mocking, at most 48 letters, names as the game uses them, and nothing that belongs to the secret of a map (`ZmFate` says how that is kept).
- Something new that hurts the hero goes through `ZombiesMode.Harm(damage, ZmHarm)`, a boss's move through `ZmBoss.Hurt(..., by:)`; without it the end screen stays silent.
- `ZmFateTests`: blows in, line out, and every combination is short enough. `python3 -I Tools/app.py play HowItEnded .swarm/how --seconds 600 [-- -hsMap ZM_WhiteHouse]`: nine deaths on Blackstone and ten in the White House by their real causes, with pictures. `ZmNight` writes a WHY line for each time somebody goes down: what the game said, and beside it who struck by its own count.

## One to four people (26 December; the network is not in yet)
`ZmPerson` is one of them: body, hands, purse, tonics, forged guns, down or out, where the dead find them. `ZombiesMode.Me` is the one whose screen this is, `People` are all. `Hero`, `Points`, `Perks` and the like are short for Me and right for whatever is about the screen; whatever is about the world asks `Of(actor)`, `Nearest(place)` or goes through `People`.
- **Alone nothing is different.** All that friends change hangs on `Together` (more than one person). Proof: `ZmNight` with `-hsBlind 1 -hsSame 1 -hsFixed 60` plays the same night again and writes a TRACK line every second. Two runs of one version part after three to four and a half minutes, by a centimetre at first (the crowd steering of Unity is not repeatable for ever); so did the version before the rebuild and the one after it.
- The dead go for the nearest who is up, a storey counts as three times its height, and those who have fewer after them are preferred (`ZombieActor.Choose`, twice a second). The next one comes in for whoever has the fewest (`UndeadDirector.Next`).
- How many: times 1.6, 2.1, 2.6 for two, three, four people; 32 at once instead of 24 (`ZmRules.More`, `Crowded`).
- Own: points, guns, tonics, what lies in the Forge, what the crate offers. Shared: doors, power, windows, power-ups; the Nuke and the Barricade pay everybody.
- No Second Wind and somebody else still up: down for 40 s. A friend who holds the use key for 3 s (`ZmLift`) gets them up with all their tonics; the 40 s stand still meanwhile, and whoever lets go begins again. The host counts (`Lift`, `Climb`), so it does not matter whose Mac is a moment behind. Nobody came: out, watching a friend (`ZmWatch`), back in the next round with a pistol and their points. All down: over.
- Over the wire: a guest's own Mac judges the blows. When one would have killed, it lies down at once, says so (`IZmWire.Fell`), and the host decides (`ZombiesMode.Fell`) and tells everybody (`Life`, heard as `Told`).
- `IZmWire` is what the network has to bring; null alone. White House: bosses, secret and dread still know only Me.
- `... play ZmFriends .swarm/f --seconds 900 -- -hsPeople 4 -hsRounds 3`: all of this with test people on one Mac (under a minute).

## Checking it

- `python3 -I Tools/app.py play ZmSuite .swarm/s --seconds 900`: every rule, 8 rounds, the real player (4 minutes).
- `python3 -I Tools/app.py play ZmRoundsBlackridge .swarm/r --seconds 300 -- -hsRounds 25`: counts, health, hounds, Brutes, nobody stuck (5 minutes).
- `... play ZmPlaces .swarm/p --seconds 300`: every part of the map (7 minutes).
- `... play ZmCorners .swarm/c --seconds 900 --timeout 7200 -- -hsMap ZM_WhiteHouse`: is there a place where a player stands and nobody gets at them? The player's own motor walks, leaps, climbs and crawls through the whole map, then somebody who does nothing stands for a minute of round 7 in every place that looks safe (8 minutes on Blackstone). Run it after every change of furniture or floor. `-hsOnly plan -hsAt "x y z"` draws a place, `-hsAt "x y z"` alone stands in it.
- `... play ZmLampFall .swarm/lamp --seconds 200 -- -hsMap ZM_WhiteHouse`: the chandelier that can be made to fall, and its light: one hangs there and not two, dark without power, no shadow of its own, out on the floor, burning again when it hangs. A minute, five pictures.
- `... play ZmSpecials .swarm/x --seconds 420`: the rules of the three special kinds, lures and calls (45 s; also in ZmSuite). `-- -hsStrip 1` photographs their moments. `ZmMeetings`: what a first meeting costs the real player. `ZmWhoComes`: the White House part by part, who comes and from where.
- `... play ZmNight .swarm/n --seconds 300 -- -hsRounds 12 [-hsHands new|average|good] [-hsSeed 3] [-hsFrom 7 -hsKit "<KIT line of another run>"]`: the table above, one ROW line a round.
- `python3 -I Tools/zombies/nights.py play .swarm/n --map ZM_WhiteHouse --nights 20 [--hands new|average|good] [--shop careless,normal,best] [--healed] -- -hsBlind 1`: many nights, each to its first real death, added up: how many reach which round, when power, tonics and doors come, where and by whom people die, how long nothing is new. `nights.py curve <dir>` (after `--healed`): what every round costs, how long it is, how much of it one spends below half health.
- **What the test hands are since 24 December** (`NightHands`). The table above was played by older ones, which lost to their own faults: they emptied magazines into boarded windows, broke off every third reload (by raising the sights, sprinting or changing guns), changed back to an empty rifle with the dead at arm's length, ran against tables and never picked up a power-up. Now they only aim at what a bullet reaches, load with the sights down and with room to do it, run when it gets tight or the picture turns red and turn round when they are far enough ahead (the faster the dead, the further), hop over what is knee-high, go round where they have hung before, fetch power-ups, avoid rooms with one door and wait for the next ones where there is room. What keeps them from being machines: they know nothing of who comes from behind until they hear him (`Ears`, 4.5 m), misjudge where he is (`Blur`), run a moment late (`Nerve`) and think about their next step three times a second (`Rethink`). new, average and good differ in these and in aim.
- `... play ZmSuiteWhiteHouse .swarm/w --seconds 1800 --timeout 2400 -- -hsMap ZM_WhiteHouse`: this map's own suite (every rule, doors, machines, traps, crate, Forge, restart, balcony). What takes long runs by itself: `ZmPlaces`, `ZmBossFights` (rules, tricks and fights of the bosses), `ZmEventRounds`, `ZmArms`, `ZmQuestSuite` (the secrets; its pictures give them away), `DreadNight` (the frights: never in a fight, never twice in a row, never costing health). What passed when: docs/QA.md.
- `... play ZmOdds .swarm/o --seconds 1500 --timeout 3000 [-- -hsParts marks,bosses,breath,dark,guns,deals,siege,waste,again,other,monkey]`: somebody who wants to break a night. A body used again must be, field by field, what it was in its first life; screams, a Blackout and the breaker into each other; every gun twice forged with every effect, fired by the finger; everything one pays for, in the wrong moment (`deals`: a point too few, hands busy, the same gun twice, down on one's knees, left lying, pressed twice); a Siege after the breaker from fifty places; garbage a frame; death, restart and menu in the middle of everything; another map and a match against bots right after it (`other`); a night of random things at random moments (`-hsMonkey` seconds, `-hsSeed`), watched every frame.
- `... play ZmBreakSuite .swarm/q --seconds 9000 --timeout 3400 -- -hsMap ZM_WhiteHouse [-hsRun ZmQuestBreaks,ZmBossReach,ZmMonkey]`: the same for bosses and secret (**its report gives the secret away**). `ZmQuestBreaks`: everything that was wrong once, one part each (`-hsParts`, list in its header). `ZmBossReach`: many places on the floor and on furniture; does each boss get at somebody who only stands there. `ZmMonkey`: presses every key and does everything at random moments (`-hsNights`, `-hsMinutes`, `-hsSeed`), and says what it did before something broke.
- Every scenario here plays Blackstone unless told otherwise: `-- -hsMap ZM_WhiteHouse`.

## Speed

A full house (24 undead) costs 10 to 12 ms a frame on High and 4 to 6 ms on Performance (docs/PERF.md); the mode's own logic is a small part of it.
