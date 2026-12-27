# Playing together

The owner, 23 December 2026: friends in one room, each on their own Mac. One Mac hosts, the others join over the Wi-Fi; no server, no account. Later the same code should carry online play, so everything goes through `INetBus` and one UDP socket.

**What is there** (since 23 December 2026, after beta 1): Host and Join in the menu, games on the network found by themselves; Team Deathmatch, Free-for-All, Snipers Only on the three maps; up to 12 people, bots fill the rest. Pausing opens only your own menu. When the host leaves, the match ends. **Not in it:** Zombies, Domination, Gun Game, online play, joining a match that is already running (you wait in the lobby for the next one), voice, chat.

## Who decides what
| | |
|---|---|
| Where I am, where I look, my gun, my magazine | my own Mac. Nothing of my own movement ever waits for the network |
| Whom my bullet, knife or grenade hits | my Mac sees it (what I saw is what counts, so a quickscope stays fair) and sends a **claim**; the **host** checks it (alive, hostile, was there within the last 0.4 s, weapon can do that) and applies it |
| Health, death, score, medals, streaks, spawns, phases, clock, result, bots | the host alone |
| Broken windows | whoever breaks one says so; the host passes it on |
| Effects, sound, corpses, kill cam, final slow motion | every Mac for itself |

People in one room are friends: we check claims against mistakes and lag, not against cheats.

## How the code is laid out
- `Assets/Game/Core/Online.cs`: `IOnline` (what the menus use), `Online.Active/Host/Guest`, `IDamageGate`, `ActEvent`.
- `Assets/Game/Net` (knows only Core): socket, reliability, discovery, lobby, clock. `INetBus` is what the match uses. `NetWriter`, `NetReader`, `NetMsg`, `Lane`.
- `Assets/Game/Multiplayer/Net`: the match. `NetGame` knows every actor by `NetId` and runs the parts; `NetActor` is a soldier somebody else moves.
- Seams in Core: `Actor.Gate`, `Actor.Mirror...` (what the host has decided is shown), `Ballistics.Traced` and `Shot.Echo`, `GameEvents.Acted`.

Rules:
- **Alone, nothing changes.** Without `Online.Active` every seam is null, no socket is open, every old test passes as before.
- Star, not mesh: guests talk to the host only. `Loose` for what the next message replaces (poses), `Sure` for everything that happens once.
- A message must fit its reader: a bad, short or unknown one is dropped, never thrown on. Never trust an index or a number from the wire without a look.
- No allocation per frame in poses and shots.
- Time between Macs is `INetBus.Clock`, never `Time.time`.
- `Time.timeScale` stays 1 while `Online.Active`, except on each Mac for itself in the finale after the last kill.
- The numbers of actors: seat 1 to 12 = people, 32 and up = bots (32 + index), 200 and up = gunships.

## Messages
G = guest to host, H = host to guests, H* = the host passes on what it heard to the others.

| | Lane | What is in it |
|---|---|---|
| Hello G, Welcome H, Refused H, Lobby H, Rename G, ChangeTeam G, Launch H, Loaded G, ToLobby H, Bye both | Sure | session; free to shape for its owner |
| MyPose G | Loose, 60 a second, 30 when more than six people play | clock, one `NetActor.Pose` |
| World H | Loose, as often as MyPose | clock, all living actors: NetId, pose, health |
| Act both H* | Sure | `ActEvent` |
| Holds both H* | Sure | NetId, weapon id, its `GunSetup`: what is in the hands now |
| Shot both H* | Sure | shooter, weapon in hand, flags, eye, each pellet's direction |
| Claim G | Sure | victim, attacker (always the sender's own, or world), amount before armour, type, zone, point, direction, weapon id, flags, distance, shot id, the moment on the clock the shooter saw |
| Hurt H | Sure | victim, attacker, what was really lost, health left, type, zone, point, direction, weapon, flags, shot id |
| Died H | Sure | the `KillInfo` as numbers |
| Thrown both H* | Sure | thrower, number of the throw, kind, from, velocity, fuse |
| Stuck both H* | Sure | number of the throw, on whom (0: nothing that moves), where: on a body as seen from that body |
| WentOff both H* | Sure | number of the throw, where |
| Roster H | Sure | everybody: NetId, name, team, skin, person or bot |
| Phase H, Score H, Points H, Medal H, Announce H, Result H | Sure | the match as the HUD shows it |
| WantSpawn G | Sure | the class for the next life, and "now" |
| SpawnAt H | Sure | NetId, place, yaw, class, seconds of protection |
| StreakReady H, UseStreak G, Streak H, StreakShell H | Sure | killstreaks: you may; please, there; it comes; one mortar shell falls here. The nuke is a Streak like the others, every Mac counts down for itself, the host kills and ends the match (`Nuke` is not used) |
| GunshipPose H | Loose, 30 a second | where each gunship is and aims, whose it is, and whether it fires. The first one makes the gunship on a guest |
| Pane both H*, Panes H | Sure | a window broke: its number, how many there are, by whom, where, which way, how hard; one bit for every window, for somebody who comes late |

## Hits, in detail
- **A guest's own hit is shown at once**: marker, blood, sound, in the frame of the shot. The claim is on its way meanwhile; the host's Hurt then only corrects the health. The kill marker is shown at once too when the shot must kill by everything that Mac knows; the body falls with Died.
- The order on the wire is Shot, Hurt, Died. All hits of one trigger pull wait until its Shot is out.
- What makes the host refuse a claim is in `ClaimCheck` (Multiplayer/Net/NetHit.cs). "Late" (the victim was dead already) is no refusal. A match in batch mode ends with a line `[HS] fight ...` that counts all of it.
- Killstreak weapons (`Streaks.Owns`) hurt on the host only, also in the name of a guest. Guests show them and claim nothing.
- **Glass:** only the Mac that moves the shooter, thrower or body may break a pane; it says so. Bullets of an echo leave holes and cracks as far as the pane holds. Panes are numbered by their place on the map, not by the order in which they were found.
- **Grenades** of others fly here too, up to 0.4 s of the way made up at the start, and wait at the end of their fuse for WentOff, half a second at most.

## Lobby, launch, leaving (NetSession)
- **While maps load.** The host sends messages of the match (kinds 32 and up) only to people whose map is in; at that moment `INetBus.Arrived(seat)` is raised and every part sends that seat its whole state, so a guest never hears half a story. What a guest sends before the host's own map is in waits on the host, in order, until the new match has registered its handlers (`On`, in `INetPart.Begin`, all of them at once), and is then handed over with `CatchingUp` true; poses do not wait, and whatever belongs to the match before is dropped on both sides.
- `People` is who plays this match, frozen at the launch; `Seats` is everybody in the lobby, also those who came in later (`Waiting`). Numbers are not used again while a match runs, as long as there are others.
- `Ready` once everybody has the map in, or after 60 s. A Mac that says nothing is lost after 12 s in the lobby, 8 s in the match, 30 s while maps load.
- The clock comes from the quickest of the last 128 pings; during a match it is bent by at most 2 % and never goes back. A Mac that has slept gives three answers in a row that contradict everything before: then the clock begins anew.
- No Mac dozes off by itself while the game runs, nor does it nap behind other windows: Unity sees to both ("disable screen saver" in `pmset -g assertions`; Run In Background is on). A lid that shuts still puts it to sleep.
- Only the same version plays together: `Application.version`, the commit of the build and the list of messages.
- For test games: `-hsNetLocal` (127.0.0.1 only; always so in scripted and batch runs), `-hsNetPort N`, `-hsNetName X`, and `-hsNet host` or `-hsNet guest` with `-hsNetAddress A` to host or join without anybody pressing a button.

## Finding each other on a real network
What macOS does to a game that no registered developer has signed, and what the game makes of it. `-hsNetShut 25` pretends for so many seconds that macOS turns every packet away.
- **The question about the local network** (macOS 15 and later) comes with the first packet that goes out: when Play together is opened. Until somebody presses Allow, sending fails (error 65). Whoever looks for games asks again every two seconds and whoever hosts calls every second, so Allow is noticed by itself. After three seconds of refusal the page says which switch to look for.
- **The firewall's question about incoming connections** comes only on a Mac whose firewall is on, and perhaps only with the first packet that comes in: at the host, when the first friend knocks. The friend sees the game all the same (calling out is allowed) and gets no answer. So a join to a game that is heard waits 25 s instead of 5, says after four that the other Mac may be asking, and in the end where the switch is.
- **Several addresses.** The beacon calls into every network the Mac is on. A VPN's is left out, and a cable without a router (169.254) counts only when there is nothing else. A Mac on Wi-Fi and cable may answer from another address than the one that was asked, and addresses change in the middle of a match: a packet that carries our own random number is from the one we know, whatever address it bears (`UdpLink.Moved`).
- **Afterwards.** For every match each Mac writes lines beginning with `[net]` into its log: data, pieces sent again, silences, pings, how late the others were shown, what became of the hits. The test report (Settings, Game) takes them along.
- Every game made with one version of Unity has the same number (LC_UUID) in its main program, and macOS uses that number for this permission. `Tools/dmg/identity.py` gives ours one of its own; `make_dmg.sh` calls it.

## Where the others are
- Everybody who moves an actor sends its pose 60 times a second (30 when more than six people share the Wi-Fi: there every packet goes through the air twice), stamped with the clock at the start of the frame. `PoseClock` (one for each Mac that sends) decides how far behind the clock the others are shown: from how unevenly poses arrive, 35 to 150 ms, about 45 on a good network. `PoseBuffer` (one for each actor) interpolates, coasts for 100 ms when nothing comes, and slides over when a late pose proves it wrong. A step of more than 3 m is a new place.
- The host shows people late in the same way and passes on **what it shows**, stamped with the moment it showed it. So one moment on the clock is one picture on every Mac: a claim carries `NetPoses.Seen`, and `NetPoses.WhereWas` on the host answers for exactly that.
- A climb waits until the shown feet get there; reload, knife and throw are shown at once.
- `python3 -I Tools/app.py play NetTwin <dir> --seconds 60 --fixed 60 -- -hsNetJitter 40 -hsNetLoss 5` puts a twin beside a bot that knows it only through a bad network, measures the two and takes pictures. `-hsNetForce 1`: climbs and stabs.

## The match, step by step
- Every Mac runs a `MultiplayerMatch`. On the host it decides; on a guest (`Guest`) it only does what `NetMatch` hears: `Follow` (phase), `ComeAlive` (spawn), `Decide` (result). Alone `Net` is null and nothing of this runs.
- The host greets a seat as soon as its map is in: roster, phase, score, everybody who is alive. So somebody who loads slowly comes into the running match.
- Phases are moments on the host's clock (`NetMatch.Left`): the countdown ends everywhere at once, without waiting for a message.
- A dead guest asks for its place itself (`WantSpawn`, again every 1.5 s until it stands), when three seconds are over or the player presses the key. The host picks the place.
- Points and medals go only to the Mac of whoever earned them; score and statistics of everybody go to all, ten times a second at most and only when something has changed.
- What killstreaks do to people is done on the host only (`Streaks.Owns`); shells and gunship bullets on guests are for the eye.
- Somebody leaves: a bot with a new number takes the place, team and score (`NetMatch.Replace`).

## What is proven, and what is not (24 December, 13:45)
All of it on one Mac over a made-up network; what the games saw is compared kill by kill. "Pretend guests" are whole guests on the wire without a game round them.
- **Good Wi-Fi (5 ms), four games:** all three modes on all three maps. The same kills in the same order, the same table and winner, every blast on every Mac. Others are shown 60 to 170 ms late and at most 0.11 m beside their real way.
- **Slow Wi-Fi (60 ms, 2 % lost), four games:** everything but Snipers Only on Drydock and Outpost. Snipers Only on Drydock with **eight people** (a host, a guest, six pretend guests): the same on both, but one of the games stood still for 2.7 s, so it does not count.
- **Bad network (120 ms, 5 % lost), five people:** Snipers Only on Highline is the same on both; deaths come 87 ms late as a rule, 0.36 s at worst. Free-for-All on Drydock: not counted, the Mac was overloaded.
- **Twelve people** (a host, a guest, ten pretend guests), 5 ms: Team Deathmatch on Drydock and Free-for-All on Outpost with somebody leaving or falling silent every 15 s and coming in again; all twelve on one side against six bots, with killstreaks. No difference between the two games, no hit of anybody refused, nobody waits longer than 3.4 s for a place, 47 to 58 frames a second, the table fits the screen.
- **The first time on a new Mac:** the guest's macOS turns every packet away for 25 s, says so, and goes on by itself after Allow; then three matches with nothing but the menus.
- Leaving, vanishing, coming late, the host going home or dying, killstreaks, the nuke, spoilt messages: all green. A gunship's wreck may lie up to 3 m apart on two Macs.
- In unit tests only: a Mac with two addresses, a new address in the middle, a firewall that lets nobody in, a Mac that has slept, two clocks that run apart for twenty minutes, seven guests who all fall out and come back into one match.
- What it needs: 8 to 16 KB a second to each guest; out of the host 27 to 50 for four people, about 140 for twelve.
- **Never tried:** two real Macs on a real Wi-Fi. Only they can say what macOS really asks and when, whether its two questions come up over a game in full screen, whether Allow works at once, how much Wi-Fi jitters with AirDrop on, and how twelve Macs share one router. More than two of the games with a window and a graphics chip of their own, above four people, was never tried either.

## Zombies with friends (being built, 26 December 2026)
Open in the menus since 26 December 2026 (`Online.Nights`; `-hsNoNights` shuts it for one run). The Zombies page has "With friends" and the lobby a fourth mode; four people at most (`Online.NightPeople`, watched by NetSession), Blackstone only (`Together.Maps`).
The HUD reads `HudState.Mates`, `NeedsHelp`, `Out`, `Lifted`, `Helper`; `ZmMates` fills them from `ZombiesMode.People`. Nights with friends have records of their own (`Record(map, true)`).
A game started with `-hsNotes` writes down what it believes about a night (`NightWatch`); `Tools/netplay.py --plan "zm@ZM_Blackridge"` and `Tools/netcompare.py` lay the notes of all Macs side by side. Pages and HUD in pictures: scenarios NightLobby, NightHud, ZmFriendsHud.

**What is proven** (26 December, evening; several games on one Mac, a made-up network, never two real Macs): two to four people on Blackstone at 60 ms with 2 % loss and at 120 ms with 5 %, 80 to 230 s each, from round 1, 2, 5, 8 and 10, up to 32 undead at once. Every Mac agrees on rounds, windows, doors, power, crate, Forge, wall guns, tonics, power-ups, points, who is down or out, who died of what, and where the undead are (at most 1.2 m off).
Down, helped up, out and back; everybody down; a guest who goes, one who vanishes, a host who goes or vanishes; a map that is in only after 75 s; spoilt messages. The way through the menus with keys only: `python3 -I Tools/netmenus.py <out> --night [--vanish]`.
**Not proven:** two real Macs; a whole long night (over ten rounds in one piece); the White House with friends.
More switches of `netplay.py` for nights: `--from 5 --mortal [--clumsy] --house --full --falls --drops --slow 3:75 --leave 2:30 --kill 0:30 --rubbish 1 --meter 26`; its head says what they do.

How it travels (`Zombies/Net`; alone `ZombiesMode.Wire` is null and nothing of it runs):
- `NetGame.Night` instead of a match: poses, hits, grenades and glass as in a match, and `NetZombies` for the rest. `OwnLife`: whether a blow lands and what it costs is decided by the Mac of whoever is struck, by its own picture. By the host's picture the hand would still be up to 1.2 m away at 120 ms.
- **The dead** think on the host. A guest has their bodies (`ZombieActor.Puppet`): births, 11 bytes each 30 times a second on a clock of their own, deeds (swing, tear, climb), limbs, and deaths by NetCombat. A sure kill falls at once on the shooter's Mac; if the host has not said so within a second, it stands up again.
- **The house:** a guest says "I use thing 17", the host does it with that friend's purse and hands (`FarHands`, told by their Mac what they hold) and says what has come of it: `ZmUsable.Heard`. `Retell` says it again to somebody whose map was in late. `NetZombies.Picture()` is the whole state in lines, the same on every Mac when nothing is on its way.
- **Life:** `Fell` to the host, `Life` to everybody.
- `NetNight` plays it with test hands: fights, a full house (`-hsFull`), a walk to every machine (`-hsHouse`), falling and helping (`-hsFalls`), a map that is in late (`-hsNetSlow`).
- What it needs: about 12 KB a second to each guest with 21 undead about, 6 with five.

## Try it
`python3 -I Tools/netplay.py` starts one host and several guests on this Mac without windows, with made-up lag and loss, and compares what each of them saw at the end. `--crowd 8` adds pretend guests, whole on the wire but without a game round them, for matches of up to twelve.
`python3 -I Tools/netmenus.py <folder>` starts a host and a guest who have nothing but the menus and a keyboard: finding the game, lobby, three matches, Esc in the middle of one, next map, back to the lobby, the host gone. `--shut 25`: the guest's Mac sees the game for the first time, and macOS asks. Pictures of every step.
