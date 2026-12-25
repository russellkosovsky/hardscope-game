# QA: what was played, on which commit, with what result
*Commits named here are those of the private history in which the game was made. A published history may begin later; the dates still tell the order. The map Blackstone was called Blackridge until 24 December 2026, and still is in the code and in the commands.*


`Tools/matrix.sh --build` builds the app and plays it without a window: from the main menu through every mode, map and end screen and back. `Tools/matrix.sh "tdm@MP_Drydock;quit@MP_Outpost"` plays only that, in the app that is already in `Build`. The kinds are listed in `Assets/Game/Harness/Matrix/Matrix.cs`. One process at a time: each holds 2 to 3 GB.

**What came after beta 1 has suites of its own** (all in the finished game, no window, no sound):

| Suite | What it proves |
|---|---|
| `python3 -I Tools/netplay.py <dir>` | playing together: one host and up to three guests on this Mac, over a network made as bad as one likes (`--lag 60 --loss 2`); at the end kills, table, winner, blasts and places of all of them are laid side by side. `--leave`, `--kill`, `--late`, `--grant`, `--rubbish` for everything that goes wrong |
| `python3 -I Tools/netmenus.py <dir>` | two games that have nothing but the menus and a keyboard: find, lobby, three matches, Esc, back, host gone |
| `ZmSuiteWhiteHouse` (`Tools/app.py play`) | the rules of Zombies on the White House: doors, machines, traps, crate, Forge, special undead, who comes where, restart, balcony. About ten minutes |
| `ZmQuestSuite` with `-- -hsMap ZM_WhiteHouse` | the secrets: every thing reached and seen, the whole way, every wrong turn, a death in each step. **Its report and its pictures give them away** |
| `ZmBreakSuite` with `-- -hsMap ZM_WhiteHouse` | somebody who wants to break bosses and secrets: what was wrong once, places where a boss cannot reach one, whole nights of random keys and moments. About half an hour; **its report gives the secrets away** |
| `ZmBossFights`, `ZmEventRounds`, `ZmArms`, `DreadNight` | bosses, event rounds, guns and Forge, frights: each too long for the suite above |
| `python3 -I Tools/zombies/nights.py play <dir>` | how hard a map is: many whole nights, each to its first real death, by hands like a person's that shop carelessly, normally or well |

A scripted player uses the real player, movement and guns. Since a38c98f4 every change of scene goes through the loading card, as in real play. Runs never write the owner's settings, make no sound and do not touch the trackpad, so the trackpad itself is **not** covered here. PASS means every check of that row held in the built app. A frame time counts only with the load next to it.

| when | commit | what | result |
|---|---|---|---|
| 12-23 00:12 | 1a53fb2 | Drydock: Team Deathmatch to 25, rematch | FAIL: [1] [2] |
| 12-23 00:12 | 1a53fb2 | Drydock: Domination to 25, then Outpost | FAIL: [1] [2] [3] |
| 12-23 00:12 | 1a53fb2 | Outpost: Gun Game to the end | PASS |
| 12-23 00:12 | 1a53fb2 | Outpost: leaving in nine phases | FAIL: [1] [3] [4]. Nothing of the match is left behind in any of the nine |
| 12-23 00:12 | 1a53fb2 | Practice Range from the menu | FAIL: [5] |
| 12-23 00:12 | 1a53fb2 | Blackstone | no result: the scripted player died in round 1, the test was at fault |
| 12-23 00:35 | 1a53fb2 | Drydock: Free-for-All to 30, Snipers Only to 50, Gun Game | FAIL: [1] [2]. Played to the end, right results, player walked 241 to 821 m, no bot stuck |
| 12-23 00:35 | 1a53fb2 | Outpost: Team Deathmatch to 75, 60 s match, Domination | FAIL: [1]. Team Deathmatch 75-36, no bot stuck in 111 kills. Domination ended on a 60 s clock the test had left behind, so reaching 200 is not proven |
| 12-23 00:44 | 1a53fb2 | Drydock: ten matches in a row, five modes | FAIL: [1] [3]. Memory steady: 657 MB of Unity allocations after the first matches, 696 MB after the last, 2.2 GB footprint in play |
| 12-23 00:53 | ed1bc6b | Practice Range, from the first-launch offer | PASS: no match, one player, drill to the end, introduction, leaving |
| 12-23 00:54 | ed1bc6b | Drydock: leaving in ten ways, one of them "Start again" | FAIL: [3] [4]. Class picker right 10 of 10 times |
| 12-23 00:59 | ed1bc6b | Blackstone: 15 rounds, down, back up, killed by the undead, record, restart | PASS. Counts per round as designed, nobody lost, record kept, second night starts clean |
| 12-23 00:59 | ed1bc6b | Blackstone: leaving in five phases | PASS |
| 12-23 01:00 | ed1bc6b | Drydock: Team Deathmatch to 75, rematch | PASS. 0 bad spawns of 103, no bot stuck, player walked 792 m |
| 12-23 01:04 | ed1bc6b | Drydock: Domination on the menu's defaults, 60 s match | FAIL: [3]. Both end properly, Domination on its 10 minutes at 167-137 |
| 12-23 01:12 | 829b68a | Drydock: leaving in ten ways, "Start again" among them | PASS |
| 12-23 01:13 | 829b68a | Drydock: Free-for-All, Snipers Only, Gun Game, Team Deathmatch, Domination, 60 s match | PASS, all six to the end. Domination on the clock at 171-143 |
| 12-23 01:14 | 829b68a | Outpost (dressed): Team Deathmatch to 75 | FAIL: [7] |
| 12-23 01:16 | 829b68a | Outpost: Domination, 60 s match, Free-for-All, Snipers Only, Gun Game, leaving in ten ways | PASS. Domination decided by the score, 201-17 |
| 12-23 01:20 | 829b68a | Drydock: ten matches in a row, five modes | PASS. 658 MB of Unity allocations after the first matches, 709 MB after the last |
| 12-23 01:24 | 829b68a | Blackstone: 15 rounds and everything after | FAIL: [8]. All rounds, down, death, record and restart work |
| 12-23 01:25 | 829b68a | Blackstone: leaving in five phases. Practice Range | PASS |
| 12-23 01:08 | ed1bc6b | Drydock: one match in real time | PASS, with the final slow motion on the real clock |
| 12-23 01:30 | 829b68a | Leaving in real time: ten ways on Drydock, five on Blackstone | PASS |
| 12-23 01:37 | 56e1b275 | Drydock: Team Deathmatch, Domination, 60 s match, Free-for-All, Snipers Only, Gun Game, leaving in ten ways, ten matches in a row | PASS. Domination on the clock at 185-115 |
| 12-23 01:43 | 56e1b275 | Outpost: the same six matches, leaving in ten ways | PASS, [7] not seen again. Domination 201-27, one-sided for the second time |
| 12-23 01:47 | 56e1b275 | Blackstone: 15 rounds and everything after, leaving in five phases. Practice Range | PASS, but see [8] |
| 12-23 04:48 | a38c98f4 | Drydock: Team Deathmatch 75-28, Domination 201-92, 60 s match, Free-for-All, Snipers Only, Gun Game, leaving in ten ways | all to the end, right results. FAIL only: [9] |
| 12-23 04:56 | a38c98f4 | Outpost: the same: 75-25, 201-27, 40-14, 30-11, 50-30, 13-9, leaving in ten ways | FAIL: [7] once, [9]. Everything else holds |
| 12-23 04:52 | a38c98f4 | Blackstone, shopping on foot: 6 doors, power, 6 perks, 8 chalk guns, box three times, Forge, trap, window | all work and cost what they say. FAIL: [9], and see [11] |
| 12-23 04:59 | a38c98f4 | Blackstone: 15 rounds, down, back up, death, record, second night, leaving in five phases | FAIL only: [9]. Counts per round as designed, nobody lost or stuck |
| 12-23 05:00 | a38c98f4 | Drydock: every picture of three deaths and a match end (1,084) | FAIL: [10] |
| 12-23 05:01 | a38c98f4 | Ways out of the dead tree's bed (Blackstone) and of the roof hatch (Outpost), on foot and jumping | PASS, no traps |
| 12-23 05:05 | a38c98f4 | Highline, not in the menu yet: Team Deathmatch 75-18, Domination 200-32 | both play to the end. FAIL: [7] once, [9] |
| 12-23 05:07 | a38c98f4 | Drydock: ten matches in a row, five modes | FAIL only: [9], it does not grow: 650 MB of Unity allocations after the first matches, 717 MB after the last, textures the same 561 MB |
| 12-23 05:09 | a38c98f4 | Practice Range, from the first-launch offer | PASS |
| 12-23 09:38 | f7ee0251 | The app out of the DMG (Intel and Apple silicon), as a stranger has it (`Tools/dmg/stranger.py`): first start and range straight from the image; Team Deathmatch to 75 on Drydock (75-22) and Outpost (75-22) and a Zombies night of 7 rounds from a copy; the range again with the Intel half through Rosetta | all to the end, exit clean, no network tried, nothing written outside its own folders, no process left. FAIL only: [9] again, 180 to 190 MB after a match with grenades, 293 MB after Zombies |
| 12-23 15:20 | 8b7eb839 | The app out of beta 1 once more, as a stranger has it: range, a match on three maps, six rounds | FAIL: [12] on Outpost, the player was caught for the rest of the match |
| 12-23 15:30 | f97e06a0 | Every map searched for places with a way in and no way out (`MapTraps.All`), and 705 jumps at the lorry on Outpost from all sides | PASS: no traps, nobody inside (before: 357 of 705) |
| 12-23 21:36 | main of 21:35 | Playing together for the first time: one host, two guests, a whole match over a bad network | FAIL: what the three of them saw differs in 112 points, mostly kills and score |
| 12-23 22:19 | main of 22:18 | The same with three guests, six matches, three modes, three maps, 5 ms | PASS: the same kills, score and winner on all four |
| 12-24 02:21 | several of that night | All nine pairs of mode and map, one host and three guests, 5 ms there and back, about a minute each | PASS: the same kills in the same order, the same table and winner, every blast on every Mac; soldiers at most 0.11 m off their real way (99 %) |
| 12-24 04:27 | up to 77e61263 | The same at 60 ms and 2 % loss; at 120 ms and 5 % loss | 60 ms: PASS for seven, Snipers Only on Drydock and Outpost not played. 120 ms: FAIL (deaths up to 0.8 s late), repaired since and **not measured again** |
| 12-24 04:27 | up to 77e61263 | Guests who leave, vanish or come late, a host who leaves or dies, killstreaks, 194,536 spoilt messages | PASS after two repairs [14] [15]. The wreck of a gunship may lie 3 m apart on two Macs |
| 12-24 03:09 | before 77e61263 | Alone, with the network code in: PlayerSuite 231 checks, TogetherFlow 96, PlayerInMatch 20, Matrix on Drydock and Highline 221 each | PASS |
| 12-24 03:09 | before 77e61263 | Matrix on Outpost, 220 checks and one | FAIL: [13] |
| 12-24 03:09 | before 77e61263 | InterfaceSuite, 576 checks and three | FAIL: two passed when run alone; the display took 0.66 ms instead of 0.4 on a very busy Mac |
| 12-23 22:43 | bd7238a1 | White House, still grey: eight rounds, every door, tonic, gun, trap, power, Forge, death, restart, balcony; every place reached by the dead | PASS, but no lamp hung on the power. Repaired in 55cccd47 |
| 12-24 02:21 | 14ff8bf3 | ZmSuiteWhiteHouse, clean house | **not finished**: 30 minutes were over in the boss fights. Until then 639 checks held and 4 did not, two of them [16] |
| 12-24 02:43 | up to 621882be | The secrets, from the first thing to the reward, by hands that jump from place to place | the large one PASS in the ruined house (editor). Of the small ones one PASS there, all three in the clean house. Not repeated on foot among the dead |
| 12-24 02:33 | a99b0f80 | ZmArms, 127 checks; ZmSuite on Blackstone, 509 | PASS |
| 12-24 09:46 | d13c9497 | nights.py: 32 nights on the White House, clean house, average hands | careless shoppers all dead by round 10, as wanted. Normal: two in five too early. Good ones: one in four past round 25, wanted: most |
| 12-24 19:22 | a9140e95 | nights.py: 56 whole nights on the White House, ruined and furnished, repaired average hands (the row above was played by hands that died of their own faults: not comparable); 12 healed nights for the curve; 3 nights by the clock against 4 fast ones | careless dead by round 11, 8 in the middle. Ordinary 14.5 in the middle. Very good shopping 25 in the middle, 30 at most. Harder from each five rounds to the next, not from every round to the next. Fast time gives what the clock gives. Tables: docs/WHITEHOUSE.md, "How hard" |
| 12-24 10:22 | 4538dcec | Bosses: 89 checks of their rules, first fights | PASS: first boss 71 and 81 s, second 106 and 80 s (wanted 60 to 90) |
| 12-24 12:22 | 4538dcec | The ruined, furnished White House in the finished game for the first time: 27 stills | PASS for drawing: no error, nothing pink; thin light lines on dark doors remain. Whether furniture shuts a passage is the next check |
| 12-24 13:45 | after 9a06a613 | Playing together with 5, 8 and 12 people (`netplay.py --crowd`): a host, a guest and pretend guests; 5, 60 and 120 ms; coming and going; all twelve against six bots with killstreaks. And the first time on a new Mac (`netmenus.py --shut 25`) | PASS where it counts: 9 matches, in the 5 that count no difference between the two games and no hit refused. Four not counted: in three a game stood still for 2.7 to 7.7 s on the overloaded Mac, in one the pretend guests walked during the countdown |

Bugs these rows refer to:
1. No class picker after a match that was left or finished alive. **Fixed** in 76eb1ba, confirmed.
2. Drydock: every spawn at (35.5, 0, 22.5) was inside the parked car. **Fixed** in 17e4625, not seen again in nine matches.
3. Exception in the HUD whenever a match follows Domination. **Fixed** in d65a94c, confirmed at 829b68a.
4. Pausing in the last slow motion: leaving kept the menu, "Start again" a whole match at 0.35 speed. **Fixed** in d65a94c, confirmed at 829b68a.
5. A Team Deathmatch started on top of the firing range. **Fixed** in 76eb1ba, confirmed.
6. Cracks between the triangles of bent sleeves, all soldiers from the second level of detail on. **Fixed** in bf28a9b8.
7. A bot in a fight stands still for 8 s although it wants to go on and nothing blocks it: Outpost (-16.8, 4.1, 15.7), Highline (22.2, 4.5, 10.5), about once in seven matches. **Fixed** by still-1: in a fight the dice for "stand or step" did not know how long the bot had been standing, and between two walls it knew no way to step. Twelve matches before and after: longest stop 29.0 s, now 4.3; over 4 s 48 times, now once (`Tools/bots/still.py`). A second cause, seen once for 41 s on Outpost: footwork taken for being stuck jumped a bot two metres aside, there through the gate and out of the map; fixed in `BotMotor.WatchForSticking`.
8. Blackstone: the scripted player was caught at the dead tree in late rounds. **Not a bug:** a crowd held it. At a38c98f4 there is a way out in all eight directions.
9. Memory at the menu after a match: see the table below. **Fixed** on 23 December (b7f7ae71, 3c79f731): what a match loads is given back, six matches in a row leave 9 MB of textures behind. The Matrix watches it after every match (30 MB allowed).
10. The first picture after every respawn still shows the view from the place of death. **Fixed**, `PlayerRegressions` looks at it.
11. Every chalk gun gets a bullet hole across it when it is bought. **Fixed**: only dust now (`ZmWallBuy.Hang`).
12. Outpost: half of all jumps at the lorry with the canvas top ended inside its closed bed, for good. The search for a ledge did not see a thin wall it started in. **Fixed** in f97e06a0 for every thin wall, with tests (`MotorTests.NobodyClimbsThroughAThinWall`); the first disk image of 23 December, 14:57 (0.1.448), still has it, the one that replaced it (0.1.453) does not.
13. Outpost, Gun Game: one bot began the match inside a wooden crate. Once, and not again in 379 births. Cause unknown; the code that places people is the same as in beta 1.
14. 2 and 1 pressed quickly no longer kept the gun in hand: something new for the left hand had switched that off for everybody, on every map. **Fixed** in c580c73b. The preview of 23 December, 23:23 (f02ef805) has the fault, beta 1 does not.
15. A spoilt message could put soldiers and the camera 10^30 m away. **Fixed** in 77e61263: places off every map are refused.
16. A body that is used again still knew that it had been called, and what had lured it, so more special undead than allowed could come. **Fixed** in 8312cf8a.

## Memory (macOS footprint, one process, no pictures)

| commit | fresh menu | Drydock 6v6 | menu after it | Blackstone | menu after it |
|---|---|---|---|---|---|
| ed1bc6b | 1.00 GB | 1.77 | 1.31 | 2.07 | 1.75 |
| 56e1b275 | 0.93 GB | 1.48 | 1.28 | 1.97 | 1.70 |
| a38c98f4, Drydock | 0.92 GB | 1.36 | 1.16 | | |
| a38c98f4, Outpost | 0.96 GB | 1.52 | 1.20 | | |
| a38c98f4, Blackstone | 0.93 GB | | | 1.68 | 1.33 |

Textures alone at the menu, a38c98f4: 387 MB at the start, 566 after any match in which the player was hit, 834 after 15 rounds of Zombies. Since de30c3fb the loading card sweeps out what nobody holds; what is left is held by three forgotten references [9].

## Loading, from the press to the picture, through the loading card

a38c98f4 at a load of 45 to 65: Drydock 0.5 to 0.8 s, Outpost 0.5 to 1.2, Highline 0.4 to 0.7, Blackstone 1.7 to 1.8, back to the menu 0.2 to 1.0. All with a warm disk cache; the first start after a restart of the Mac was not measured.

It does not grow with more matches or rounds. (Until noon of 23 December what a mode had loaded was never given back, see bug 9.) All 16 guns are in memory from the first menu on (277 MB). `Tools/matrix.sh "mem@MP_Drydock"` makes the full list. The game's garbage in a match went from 7 KB to 0.3 KB a frame between 1a53fb2 and ed1bc6b.

## Open, not proven

- Frame times: **measured since on a quiet Mac, see `docs/PERF.md`; do not use these.** 56e1b275 on a Mac with a load of 45 to 82, one run, without the HUD's own drawing. Median milliseconds a frame at 3456x2234, on the default tier High: Drydock 14 to 17, Outpost 11 to 15, Blackstone with 24 undead 15 to 18. Performance: 10, 14, 10. Most of it is the main thread handing over the drawing (7 to 15 ms); game logic is 3 to 5 ms. The goal is 8.3.
- Quitting takes 2.3 s, from the menu or the White House, also with the Mac at a load of 35 to 55. By samples of the process (24 December): a tenth of a second for what is ours, then twice one second in which the engine waits for a sound thread of its own that has already ended. Without free memory it took 11 to 112 s, probably because everything has to come back from the disk to be thrown away; 38 of 68 test games in the night to 24 December. Settings and records are saved before that. The system ends a game that is not gone after five seconds (`QuitInTime`, tried with the scenario `QuitHang`): exit code -14, no window, no report; `Tools/app.py` then goes by the report of the run.
- In the night of 24 December 38 of 68 finished test games did not close by themselves within eight seconds and were ended by `QuitInTime`. The Mac was short of memory and disk; on a quiet one nobody has looked.
- Playing together: two real Macs on a real Wi-Fi, with the questions macOS asks; more than four real games at once (above that only pretend guests).
- White House: frame time in the finished ruin (docs/PERF.md has nothing about it yet), sound by ear, a whole night on foot in the ruined house.
- Unity warned four times, in one run on the overloaded Mac, that a job's memory lived too long. Not seen again in the 12 runs since.
