# Review: what fresh eyes found
*Commits named here are those of the private history in which the game was made. A published history may begin later; the dates still tell the order.*


Every module read by somebody who wrote none of it. "Path" = followed through the code line by line, nothing run. "Run" = seen to fail in Unity (scenario name). Fixed by = commit on main.
**State, 23 December 05:30: all 32 findings are fixed and green.** `ReviewAll` in the finished game (build a38c98f4 with the code that closed 5): no FAIL. The five of the second review (33 to 37, further down) are fixed too: `ReviewAll` on base e21474bb, 114 checks, no FAIL. The last column says which check is green today; where it names another commit, the module's own run at that commit counts. The third review (38 to 53) is repaired too; 10 of its 16 repairs were only read, its table says which.
Regressions live in `Assets/Game/Review`: `ReviewRange`, `ReviewThrows`, `ReviewMatch`, `ReviewDeaths`, `ReviewZombies`, `ReviewMenu`, all in one launch with `ReviewAll`. They expect the right behaviour.

| # | Weight | Finding | Evidence | Fixed by | Green today in |
|---|---|---|---|---|---|
| 1 | high | Trackpad speed, precision, edge glide, coast, steady press and tap to fire did nothing: the assignments stood behind a line comment in `TrackpadService.Apply` | path, confirmed by trackpad | trackpad, 2cf25ac | SettingsTests |
| 2 | high | A gamepad could not look, aim or fire on any MacBook: the pad stayed "in use" until a mouse moved | path, confirmed by trackpad | trackpad, 2cf25ac | AGamepadTakesOverOnlyFromAnIdleHand |
| 3 | low | Enter that keeps the press calibration also skipped the next lesson | path, confirmed by trackpad | trackpad, 2cf25ac | read again: Enter still held from the calibration does not count (`IntroCoach.Next`) |
| 4 | high | Dying (or restarting) with the flamethrower on breaks the next match: `SpecialFire` keeps a destroyed nozzle and throws every frame | run (ReviewRange at c25adca: 30 exceptions); player: 110 -> 0 | player, 18986b26 | ReviewRange |
| 5 | high | Grenades and launcher rounds pass through a wall when a friend, a corpse or the thrower's own body is in the same step | run by player: 12 of 24 went through -> 0 (ReviewRange does not hit the case) | player, 18986b26 | ReviewThrows: 0 of 7,632 thrown get into anything, see below. Behind friends: PlayerSuite too |
| 6 | medium | A gun taken while a grenade is in the hand stays invisible | run (ReviewRange at c25adca) | player, 18986b26 | ReviewRange |
| 7 | medium | Tapping reload skips the bolt or pump | run (ReviewRange at c25adca: 0.20 s); player: longbow 0.86 s, spx 0.52 s now | player, 18986b26 | ReviewRange: 0.87 s and 0.53 s |
| 8 | low | Gun Game: a kill with an automatic gun fires one extra bullet of the old gun in the same frame, and the new gun starts with a fire animation instead of its draw | run (ReviewMatch at c25adca, all three guns); player: 2 -> 1 | player, 18986b26 | ReviewMatch |
| 9 | medium | Mouse movement from menus arrives as one jerk in the next match | path; RawMouseTests | player, 18986b26 | RawMouseTests, among 589 unit tests at a505c5b0 |
| 10 | medium | After Second Wind the player stays prone | run (ReviewRange at c25adca) | player, 18986b26 | ReviewRange |
| 11 | low | A knife lunge in the air keeps 14 m/s | run by player: 13.0 -> 5.4 m/s | player, 18986b26 | ReviewRange: 5.3 m/s |
| 12 | low | Reload during a buffered sniper shot leaves the rifle raised | run (ReviewRange at c25adca) | player, 18986b26 | ReviewRange |
| 13 | medium | Bots learn where a grenade thrower or gunship owner stands from being hit | path; right in ReviewMatch at c25adca | bots, 4f555b56 | ReviewMatch |
| 14 | medium | In free-for-all your own gunship is your enemy, and shooting it down pays 200 | right in ReviewMatch since | bots, 4f555b56 | ReviewMatch |
| 15 | medium | Gamepad streak buttons differ from the ones shown; zoom calls Recon; rebinding to named keys fails | path | bots, 4f555b56 | ReviewMatch, ReviewDeaths |
| 16 | low | Bodies pop out instead of fading, dropped guns stay | path | bots, 4f555b56 | ReviewDeaths |
| 17 | low | No kill cam when anybody else dies right after the player; final replay skipped while a kill cam runs | path | bots, 4f555b56 | ReviewDeaths |
| 18 | medium | Helicopters and training dummies bleed and scream | path | 314e0a9, f3e4080 (dummies), bots 4f555b56 | ReviewMatch, ReviewDeaths |
| 19 | medium | Ammunition is sold with a full reserve | run (ReviewZombies at c25adca: paid 450) | zombies, 0b43da6c | ReviewZombies |
| 20 | medium | A burning zombie pulled out of the world dies in the pool, is handed out twice, and the round never ends | path; ReviewZombies does not hit the case at c25adca | zombies, 0b43da6c | ReviewZombies |
| 21 | low | Falling out of the zombies map kills before the rescue can act | path; right in ReviewZombies at c25adca | zombies, 0b43da6c | ReviewZombies |
| 22 | low | The trap's lightning survives a restart | path; right in ReviewZombies at c25adca | zombies, 0b43da6c | ReviewZombies |
| 23 | medium | Pause in the last kill's slow motion, start again: the whole next match runs in slow motion | run (MenuTraps); QA saw it right in the built app at 829b68a | interface, d65a94c | ReviewMatch |
| 24 | medium | Esc in the trackpad check also leaves Settings and draws it behind the menu | run in both orders (MenuTraps, with a stand-in for the check) | interface, d65a94c | ReviewMenu |
| 25 | low | Zombies end screen shows medals of the multiplayer match before | run (MenuTraps) | interface, d65a94c | ReviewZombies |
| 26 | low | "A new best" on a tie; Scoreboard ignores rebinding to named keys and pad buttons; pause from the class picker does not pause | run (MenuTraps); a rebound pad button only by path | interface, d65a94c | MenuTraps |
| 27 | low | After 40 gibs every new one makes a fresh one vanish | run (BodiesTest: 48 thrown leave 40, 30 new ones all stay) | characters, bf28a9b8 | BodiesTest, among 7 of 7 at e23cfa5d |
| 28 | low | Smoke of the last match still blocks sight in the next one | path | 314e0a9 | ReviewDeaths |
| 29 | medium | After one frame of a quarter of a second or more (an effect seen for the first time on a new Mac, a stall) the gun and the view shoot out for a third of a second: `Spring3` is unstable there, and the limit of 0.1 s per frame was set in code but never saved in the project | the same arithmetic outside Unity: 0.01 becomes 6143 (gun kick, 333 ms); `CoreTests` | c25adca | CoreTests, 21 of 21 |
| 30 | medium | The crosshair does not turn red over an enemy while you stand or aim: the player's own unseen body is in the way | run (ReviewRange at c25adca); player: 0 -> 20 of 20 frames | player, 18986b26 | ReviewRange: 20 of 20 |
| 31 | medium | A grenade in a full horde leaves some of them untouched: a blast looked at 256 colliders, 24 walkers have 432 | run (ReviewZombies at c25adca: 9 of 24 untouched, 454 colliders in reach) | f5deebaf (1024) | ReviewZombies: 0 of 24 untouched |
| 32 | low | The knife looks at 16 colliders, but one walker and your own body are 17 to 26: whom it finds is luck | run (ReviewZombies: every one of 60 stabs) | player, 18986b26 (came with 30: the body's own hitboxes are off, so only enemies and walls fill the list of 16) | ReviewZombies: 0 of 60 stabs miss; in a crowd 0 of 116, although the list was too short in 73 of them (up to 62 colliders) |

## Second review: the code of the night of 23 December (all five fixed in 280d5680)
Read: `a505c5b0..fa107d49`, game code only: attachments and camos (Core, player, bots, replay, saved classes), how bodies fall, projectiles near walls, flash and effects, Domination, spawns and corners, HUD, loading card, the flick. Every line of the table was seen to fail in the finished game (base e21474bb, scenario `ReviewReuse`) and is green there now.

| # | Weight | Finding | How seen | Fixed by |
|---|---|---|---|---|
| 33 | medium | A nuke called with little time left loses the match: the clock runs on through its countdown, and since tonight for 3.6 s after the flash; whoever is behind gets DEFEAT although the nuke is on its way | ReviewReuse: called 7 s before the end, 0 to 5 behind: DEFEAT after 7.4 s | the clock stands still while a nuke is coming: VICTORY |
| 34 | low | The limbs of a body stay up to 3 cm out of their joints for good: a kill cam puts its puppets away 0.35 s after the death, in the middle of the fall, and the new ragdoll takes the open joints for the skeleton at the next death. The same bodies go to the bots | ReviewReuse: one body in twelve kill cams: 0, 23, 20 ... 30 mm | `Ragdoll.Leave` puts the bones back: 0 mm |
| 35 | low | Every match with a painted gun leaves 0.9 MB per gun in memory until the game is quit: the mesh made for the camo carried a flag that forbids Unity to clear it away | ReviewReuse: 1, 2, 3 meshes at the menu after 1, 2, 3 matches | flag gone: 0, 0, 0 |
| 36 | low | Headshots of a match do not count for the gold camo when the game is quit in the middle of it (Cmd+Q); experience from the same match does | ReviewReuse | `Earned` saves them on quitting |
| 37 | low | A class with Ghost, picked in the pause menu while alive, hides the player from the enemy's Recon at once, and one without it takes the cover away: the radar asked for the class of the next life | ReviewReuse: hidden before the pick no, after it yes | the perk is noted at the start of a life (`PlayerModifiers.Ghost`) |

Suspected, run, and right: classes and settings from an older file; every static number and list of the game after "Play again" from the thick of it (nuke, recon, mortar, smoke, blinded, hurt); gun, paint, rounds, health and picture at the start of each life while the class changes.
Suspected, only read, and right: guns compared by reference; a tie at the limit in Domination; saved gamepad buttons from before the nuke had one; a second load during the first; a blast inside a blast; round loops in the light of the own flash.
`ReviewSoak` (6 minutes, not part of `ReviewAll`): all five modes twice in a row, 12 fighters, 94 lives of the player, another class after nearly every death with parts and camos drawn by lot, streaks up to the gunship: no failure, no exception.
Not read: UI/Menu, BotKit and senses, rendering, Zombies (all still being changed), editor scripts, tests, shaders.

## Third review: trackpad, match and weapons, 23 December, afternoon (38 to 43 fixed in 8c6fec37, 44 to 48 in 88083bba, 49 to 53 in 5726fb57)
Read by somebody without Unity and without a Mac: every line was found by following the path through the code; where the table does not say more, nobody has seen it fail. "Check" = a test that covers the repair now; "only read" = nothing runs it.

| # | Weight | Finding | How seen | Fixed by |
|---|---|---|---|---|
| 38 | medium | A trackpad that reconnects, or a Mac that wakes, can leave the pad blind until the game is restarted: only the number of pads was compared, so the old, dead handles stayed in use | path; check: hs_test "after a sleep the pads are opened anew" (the test sends the wake message, no Mac slept) | pads are told apart by their ids and opened anew after a wake |
| 39 | medium | When the first source of touches goes blind, the second is never reached: its queue was emptied just before it was asked. The game fell back to pointer events, where a resting second finger cannot aim | path; check: `AimEngineTests.WhenTheFirstSourceGoesBlindTheSecondTakesOver` | the second source takes over, and the first is still tried again |
| 40 | low | Some mice are not taken for mice: only the first use a device names was read. The view turns, but the right button fires instead of aiming | path; only read. Which mice do this is not known | all uses a device names are read |
| 41 | low | With Vibration at zero the Mac's click is silenced all the same: the pad feels dead | path; only read | no silence without vibration |
| 42 | low | Squeeze does not follow a change of pad: a force pad that wakes after the start plays Two Finger, and on an old hinged pad Squeeze raises the sights but cannot fire | path; only read | the scheme is chosen again when the kind of pad changes |
| 43 | low | A motor that opens but refuses to play is called ours again every 2 s: the click goes silent each time and the first press after it is not felt | path; check: hh_test "a motor that will not play is not called ours" | after a refusal it counts again only once a pulse has played |
| 44 | medium | A key for a gun or a streak pressed just after death picks another class, saves it, and brings the player back with the wrong guns | path; check: ClassOwn "a gun key pressed a moment too late" | class keys count from 0.6 s after death |
| 45 | low | Gun Game can start behind the loading card on a slow first load: the other modes wait for the class picker, this one did not wait | path; only read | it waits until the map is prepared, 10 s at most |
| 46 | low | The nuke hands out the nuke again: its own kills announce "TAC NUKE" once per victim | path; only read | kills of the nuke earn no streaks |
| 47 | low | A changed class is not on disk until the page is left: a crash there loses it | path; only read | saved at every choice |
| 48 | low | Zombies: a NavMesh link laid under an opened door outlives the night, so that in the next one the dead could walk through the shut door | path; only read. Only where the log says "the NavMesh has a hole under this door" | the gate takes its link away with it |
| 49 | medium | A swap taken back at once skips the bolt or the pump: a one-shot rifle fires again after 0.33 s | path, then timed; check: PlayerRegressions "nor does a swap taken back", longbow and spx | the bolt is home only when the gun has left the hand: 0.88 s |
| 50 | medium | Smoke, fire and cases of the last match hang in the next one, and the bots see through that smoke | path; only read | cleared with the marks when the scene changes |
| 51 | medium | A bullet through a wall passes through a body whose hand or foot begins inside the wall: no damage, no hit marker | path; only read | what lies inside the wall no longer counts as already hit |
| 52 | medium | Zombies: a gun bought into a free slot with a grenade in the hand is paid for but does not come up | path; check: PlayerRegressions "also when it goes into a free place" | the grenade is put away unspent, the new gun comes up |
| 53 | low | A shot keeps only 64 hits, and which ones is chance: in a long queue of the dead a near one could be missed | path; only read | 256 |

Waits for the owner's own hands: Spotlight in a match (does the click come back, and does a press still fire?), the lock screen in a match, sleep and wake in a match.

## Run it again
`python3 -I Tools/app.py play ReviewAll .swarm/run --seconds 400`: in the finished game, no editor; it takes about a minute once it has a turn. The same with `Tools/u.py play` in the editor (56 s once it has a slot). Every line has to pass; the last one counts Unity's own complaints in the log. `CoreTests` needs the editor for one of its 21 tests (`Tools/u.py test EditMode --filter CoreTests`); Tools/quicktest does the other 20.

What was wrong with the checks themselves, and is put right: the range part needed a scene the finished game does not have (it now hangs a floor of its own above any map); Gun Game shot at a bot behind a container, or at one that had come back to life and walked off; the lunge started 5 cm inside the knife's reach; "one shot" counted as proof that the bolt is not skipped (now the second shot is timed). Findings 15 to 18 and 28 were only read before; `ReviewDeaths` runs them. The checks of 19 to 22 were tried the other way round too: with those four fixes taken out, all four go red.

## Read and found clean
Native code of trackpad and haptics (races, hot-plug, sleep, quit), the haptics engine, Core, Harness, Rendering at run time, Vfx, Audio, Impact (before its landing). A later reading, in the afternoon of 23 December, did find faults in the trackpad and haptics code, Vfx, the shot code, the class pages and Zombies: see the third review. Loops go on after a pause (ReviewRange). Physics runs at 50 Hz, not the 60 Hz `ProjectSetup` names: left alone, everything is tuned on it.

## How 5 was closed
A thrown grenade starts 0.65 m ahead of the eye, a launcher round 0.5 m, a bot's 0.35 m. The way there was tested with a thin line or not at all, and `Projectile.Meets` ignored what is touched at the start (distance 0): a wall within the grenade's 5 cm of that point did not exist. Player: 0.66 to 0.70 m (corners 0.78 to 0.84), GL6 0.51 to 0.55 m, bots 0.30 to 0.40 m; and every enemy closer than 0.7 m let it through, sticky grenades too.
Now `Projectile.Leaves` sweeps the way from the eye to the hand with the real size, for everybody who throws. With something in the way it leaves straight ahead of the eye instead, so what you can see past you can throw past. What it touches at the start counts unless it is on its way out of it (`Projectile.Into`). `ReviewThrows` tries six kinds at every centimetre from 0.30 to 0.90 m, standing, crouched and lying, against wall, corner, ceiling, floor, enemy, friend, wall behind a friend, and past an edge: 19 of 22 cases failed before, none now. Flight and rest are unchanged: 1,200 frags on three maps end where they ended before.

## Read since then
What landed in player, trackpad, haptics and impact between 0b43da6c and 0898e443 (18986b26, 333543d9, 456d9efd, 870a6115, a505c5b0, df8cd5e2, 62f46bfa, and the C# side of the click guard): one bug, the remainder of 5. Only read, except where the checks above run it. No statement anywhere in the game code hides behind a line comment any more (searched, the mistake of finding 1).

## Click guard
Question: can the Mac's own click stay off after the game is gone? Read line by line five times between 00:48 and 01:41 on 23 December, nothing called, the pad not touched. The answer is for the sources behind `hs_clickhelper` f132a95a4c (shasum); a build of my own from them gives the same bytes. Any change to them needs a new reading.

**Verdict: yes, also on by default in builds.**
Automatic live run on the real pad, 23 December, 01:40: 3 rounds, 249 checks, no failure, nothing left behind. Slowest returns: game killed 30 ms, helper killed 53 ms, game hangs 2.1 s, helper frozen 3.4 s, both killed 130 ms after the next start.
The owner's hand test, 01:44: switched off, 5 presses and no click (macOS's log: all dropped, the presses still arrive); after pause, killed game and frozen game every press clicked and was felt.

Covered: any single death, hang, quit, crash or force quit of game or helper, in any order; heavy load; a full disk (nothing is silenced); a switch that does not go back at once; a late message of a dead helper; a pad that leaves; two copies; an older helper; the app moved or deleted while it runs.
Left, because nobody is there to act: both processes killed at once, or the second within the milliseconds the other needs; a frozen helper and a game killed in the 3 s before it notices. Then the click is off in all apps and accounts until HARDSCOPE is started once more or the Mac restarts.
Only read, not tried: sleep, screen lock, user switch, restart, external pads, other macOS versions. Lock the screen once in the middle of a match and press the pad there.

What the review changed: every start turns a click on that is off, note or no note (it used to refuse, also in another account); a helper that no longer answers is noticed after 3 s while the click is silent; a mixed-up answer no longer counts as given back; a failed answer from a pad we silenced is not taken for "has no switch".
How to see it: on this Mac the switch is one variable in WindowServer (`HSTouchHIDService`), on at every start. The system log has every press: `log stream --predicate 'subsystem == "com.apple.Multitouch"'` says "was requested" when it clicks and "Dropping actuation event" when it is silent.
Never copy a build over an app that is running: that can end game and helper in the same moment.
