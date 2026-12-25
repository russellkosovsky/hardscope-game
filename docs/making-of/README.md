# How HARDSCOPE was made

HARDSCOPE is a first-person shooter for the Mac, made to be played on a MacBook's trackpad: five modes against bots on three maps, matches with friends on the same Wi-Fi, and nights against the undead, in an abandoned asylum and in the ruins of the White House. One person and a group of AI agents made it, starting from an empty folder on the evening of 22 December 2026.

This page tells how that went, with the ugly pictures beside the good ones. It was written in three pieces: most of it at noon of the next day, the chapter about the first beta that afternoon, and [the second night](#the-second-night) at noon on 24 December. [The session in numbers](session.html) goes on counting (GitHub shows only its source: download it and open it).

The asylum is called Blackstone. Until 24 December 2026, while nearly all of this was made, its name was Blackridge, and one of the pictures still shows it.

![Four pictures out of the game, one from each map](pictures/four_places.jpg)
*The four places of the first beta: a container port, a desert camp, an asylum at night, and a building site above a city.*

## How it began

At six minutes to seven the owner wrote what they wanted: a fast, realistic-looking shooter in which quick sniping is king, with bots and a zombies mode. Half an hour later one agent, the lead (Claude Opus 5.6 in Claude Code), had set up a Unity project, a shared core and the first tools. Then it started others: one for movement, one for guns, one for soldiers, one for sound, one for each map, twelve in all. A second message gave the game its own character: the trackpad comes first.

What they made was grey. A map begins as boxes, because boxes can be walked through and measured long before they look like anything.

![The container port from above, first as coloured boxes, then with ship, cranes and water](pictures/first_evening.jpg)
*The container port from the same camera, about four hours apart. For two of them the session was closed.*

![Two figures made of blocks beside a row of finished soldiers](pictures/stand_ins.jpg)
*The first soldiers were blocks, so that bots could learn to fight before anybody had a body. Right: both teams the next morning.*

A fourth map was the lead's own idea. The owner's answer: “keep highline”.

## How the swarm works

135 agents worked on the first beta, never more than 23 at the same time, all of them sharing one laptop. A few habits keep that from falling apart:

- **A design document** says what the game is, and which goal wins when two collide. The first is "snappy".
- **A task board.** One line is one task for one agent, with a finish line somebody can check.
- **An own copy for everybody.** Each agent works in a full copy of the project and cannot break anybody else's.
- **A landing queue.** `Tools/land.py` puts a change on top of what others have landed, checks that the code compiles, and refuses what has gone wrong before: half-built maps, lamps that would not glow, files that are too large. Until the beta 342 landings got through.
- **Hand-over notes.** One page for each part of the game: how it works, how to test it, where the traps are. The next agent reads the note, not the history.

The first evening had whole departments: one agent for all guns, one for a whole map. But an agent's memory is limited, and after some hours it is full. Two stopped in the middle of their work. The owner suggested the cure: “maybe its better to have a higher number of agents doing smaller things so they can complete their task”. Since half past one that night an agent gets one small task, lands it, writes down what the next one should know, and is gone.

Waiting was the larger problem. Only a few Unity editors fit on one Mac, and trying a change to the code took twenty minutes, most of them in the queue. Just before three a new tool, `Tools/app.py`, began to put changed code straight into the finished game. A whole match then took 35 seconds.

And when the owner starts the game, a small program puts all other work to sleep until they have finished playing.

## How agents see

An agent cannot play. It writes a script that plays the real game, takes pictures and measures. Then it looks at the pictures.

![Hundreds of tiny pictures of one match, in rows](pictures/one_match.jpg)
*One match on the container port as a testing agent photographed it: 540 of 1,080 pictures.*

Most work is judged on contact sheets: the same view before and after, in different light.

![Nine heads of undead, in moonlight and under a lamp, before and after](pictures/undead.jpg)
*Nine of the undead at arm's length. In moonlight: first row before, second after. Under a lamp: third before, fourth after. The eyes were white lamps and are embers now.*

![Friend and enemy side by side in sun, shade and indoors](pictures/teams.jpg)
*Friend or enemy? The blue shone too brightly in the shade and became slate. For a blind test an agent cut single soldiers out of such pictures and sorted them without labels: 33 of 34 right the first time, 40 of 40 the second.*

![Muzzle flashes that bleach gun and soldier, and the same shots repaired](pictures/flash.jpg)
*For hours every shot bleached the player's own gun. An agent with fresh eyes, asked to list what still looked homemade, put it first.*

What cannot be photographed is turned into numbers: how far a standing foot slips, how many pixels jump from one picture to the next, how long a bot stands still. What agents cannot do at all is hear and feel. For that they needed a person.

## The owner's marks

At twenty past four in the morning an agent finished a tool that changed how we worked: a recorder that films the finished game, and a page that plays the films, picture by picture if you like. They have numbers, 252 by now, and always show the same scenes from the same places. Under each stand three buttons, Love it, Fine and Fix it, and one can pin a remark to a spot.

![The film page with marks and earlier remarks](pictures/film_page.jpg)
*The film page. “Shot again” means that a task was finished and the scene filmed once more.*

In an hour and a half the owner marked 178 of them: 73 Love it, 67 Fine, 38 Fix it.

![Four pictures with a red circle each and a remark](pictures/pins.jpg)
*Four of the pins, with the owner's words.*

Every “Fix it” went onto the task board, words included. What was loved had to keep its look; that was a rule too. Some of what came back:

![A mortar strike, first as grey puffs, then as fountains of earth](pictures/mortar.jpg)
*Explosions were soft grey balls. Now the gas is simulated, and a mortar shell throws up earth.*

![A nuclear explosion as a ball of fire and as a mushroom cloud](pictures/nuke.jpg)
*The reward for 25 kills in a row. “looks so fake”, wrote the owner. Now there is light first, then a rising cloud, then a shock wave one can see coming.*

![Three moments of a sprint, before and after](pictures/sprint.jpg)
*“goofy, like hes leaning forward”. The old sprint was a stretched run and leaned 29 degrees. The new one comes from the captured strides of a person and leans 14.*

![A pane of glass that only gets dots, and one that breaks and falls](pictures/glass.jpg)
*“we need more realistic glass physics”. Bullets left dots on a pane. Now safety glass goes white and rains down, and window glass falls in pieces.*

![Six small objects in fog, then with coloured beams](pictures/power_ups.jpg)
*The six things the undead drop, once lost in the fog, now seen from across the yard.*

![A hound seen from inside, and a hound leaping at the player](pictures/hounds.jpg)
*This one an agent had found: the hounds stood inside the player, so one saw a dog's back. Now they leap at the face and land beside you.*

## The trackpad as a gun

One finger looks, a second finger resting on the pad aims, a press fires. The game does not follow the mouse pointer; it reads the fingers, and how hard they press.

![The practice range with a first lesson, and the settings for the trackpad](pictures/lesson.jpg)
*The first lesson on the practice range, and four ways to aim and fire.*

So a gun can have a trigger. A revolver needs a long, heavy press, a sniper rifle a light one, and the pad's own motor answers with a kick that is different for every gun.

![A revolver and a curve of the pressure on the pad](pictures/trigger.jpg)
*The white curve is the pressure of a finger, the orange line the weight of this revolver, the dots are its shots.*

![Rows of small spikes, one row for each gun](pictures/vibrations.jpg)
*What the motor is told to do in the first shots of each gun. Red is the blow, amber a second blow, blue the ring after it.*

All of that had been tuned with simulated hands. Then the owner laid a real one on the pad: “that was awesome! its perfect! for now at least”.

One thing spoiled the feeling: with every press the Mac plays its own click. The lead did not want to switch that off, because the switch works for the whole Mac and stays off when a game crashes. The owner decided otherwise. So a small helper now stands beside the game and gives the click back when the game quits, crashes, freezes or is killed. An early version failed one test on the real pad and stayed out of the game until it passed. It took 249 checks, a second agent whose task was to prove it wrong, and in the end the owner's finger.

## The tools

Nothing in the maps was placed by hand. Models, maps, sounds, effects and tests are made by scripts that can run again, so an agent repairs the recipe and not the dish. Some of them make pictures of their own:

![Forty small mushroom clouds in green, blue and violet](pictures/gas.jpg)
*`Tools/vfx` simulates hot gas on the graphics chip. The colours say from which side light reaches each part, so that the cloud can stand under the sun of any map.*

![Views of the maps with patches in glaring magenta](pictures/flicker.jpg)
*`FaceFight` looks for surfaces that flicker. Magenta is what jumps when the camera moves by a hair: broken container doors, but also water and smoke, which may.*

![Painted signs for tonics with names such as Ironhide and Dead Eye](pictures/signs.jpg)
*`Tools/zombies` paints the labels of the asylum's machines, which sell invented tonics. Bottom right: no refunds to the deceased.*

![Five guns in nine camouflage patterns](pictures/camos.jpg)
*`Tools/weapons` lays nine patterns on every gun and rubs them off where hands and edges would.*

And one without a picture: `Tools/cost` says what the work would have cost through the API, for this project or any other.

## What went wrong

**The disk was full.** Six Unity editors at once pushed the Mac's memory onto the disk until 5 gigabytes were left. Since then a small program decides how many may run.

**The pictures lied.** The test camera cut off all bright light, so agents had judged every lamp as too dim. And 63 of 66 glowing materials did not glow at all, because of one new flag in the engine. Every map still looked plausible, so nobody had noticed.

**Two surfaces in one place.** Where the owner had pinned “lots of jitter and flickering here”, two faces of a container door lay in exactly the same plane. Out of that came the magenta tool above. Jumping pixels on that map went from 6,329 to 42 in a million, and every map is checked now.

**Bullet holes that vanished.** They were there in the editor and missing in the finished game. The reflections were to blame: because of them the engine had thrown away all shaders without reflections, and where those were needed the holes went with them. Nobody had ever seen the reflections anyway. They are gone.

![A brick wall without and with bullet holes](pictures/bullet_holes.jpg)
*The same nine shots at the same wall, before and after.*

**One red pixel.** At nine in the morning a crane glowed like iron in a forge. A single spot in a stored reflection was as bright as a number in it can be. We never found out why that happens. Every bake is now checked and repeated until it is clean, which is not the same as repaired.

![A building site with pink nets, and a crane that glows red](pictures/red_pixel.jpg)
*A bad hour for the fourth map: pink nets, because a shader did not compile, and the glowing crane.*

**A comment that ate a reel.** Code had been joined into long lines. A comment in the middle of one switched off everything behind it: all films of guns, and two limits in tests. The landing script refuses such lines now.

**Waiting is expensive.** The records showed it afterwards: whenever an agent waited more than five minutes for a build, its cached memory had expired and was written again. That alone was a third of what the tokens would have cost.

## From noon to the beta

At half past twelve the owner had been through every menu: “I just finished tweaking all the settings to my liking... are you able to see the one that I have open and save the settings as the default config?” Since then everybody who starts the game for the first time gets the owner's keys, the feel of their trackpad and their five classes. What belongs to one finger or one Mac stayed out: how hard they press, and the picture quality. Soon after came the wish for classes of one's own.

![The loadouts page with a class called Night shift](pictures/classes.jpg)
*Default classes can be changed and put back. A custom one starts as a copy and gets a name.*

No new agents were started any more. The last ones finished what they had and handed it in, one after the other:

![The asylum with two small lamps, and with lit windows and a red sign](pictures/power.jpg)
*When somebody throws the main switch, the whole front of the asylum wakes up, window by window.*

![A sniper scope coming up, four moments, before and after](pictures/scopes.jpg)
*A blue disc became black glass, and the picture opens in it while the gun is still coming up.*

![Hounds running at the player, before and after](pictures/gallop.jpg)
*The hounds gallop like dogs now: hind paws, a stretched flight, front paws. A standing paw used to slip 16 centimetres a step; now it is a millimetre.*

**A reader in the cloud.** By then the laptop had been full for nineteen hours. “would there be a way for us to continue this while gaining back some leeway with my laptop”, asked the owner, and remembered a small Linux machine in the cloud from an earlier experiment. It has no graphics card and cannot start the game. But it can read. It got the code without the art, and a question nobody here could answer by trying: what breaks on somebody else's Mac? Then it read on, through matches, menus, guns and effects.

It brought back 17 findings, each with its cause and a small repair, and 16 of them are built in. After sleep, aiming with two fingers would have been gone until the game was started again. Whoever pressed "swap weapon" twice after a shot skipped the bolt, and a rifle for single shots fired three times a second. A number key pressed a moment after dying chose another class for the next life. No test had met any of these, because a test only asks what somebody has thought of. In the end it read every document against the code, this page too.

**The lorry.** The disk image was done at eight minutes to three. Then the owner asked for an icon on it, and the test that every new image goes through failed: on Outpost the scripted player had jumped at a parked lorry and sat in its closed bed until the match was over. It was the same game as before, byte for byte, and before it had passed. That had been luck. Thrown at the lorry from all sides, 357 of 705 jumps ended inside: the search for a ledge to climb did not see the canvas it started in. An hour later there was a second image, with 0 of 705, and a tool that looks for places without a way out on every map. It begins by digging a pit, to prove that it can find one.

## The second night

At ten past four in the afternoon the whole project lay in a private repository, and the session was closed. Five hours later it began again: “we are all here in the same room can we setup an online server?”

**Friends, in one evening.** In one room nobody needs a server: one Mac hosts, the others join over the Wi-Fi. The lead first wrote down who decides what. Your own Mac sees whom your bullet hits, because what you saw has to count; the host checks it and keeps the score. Then seven agents started at the same time, one each for the connection, the lobby, the soldiers of the others, the shooting, the match, the menus and the tests.

![A list of games on the Wi-Fi, and a lobby with two teams](pictures/together.jpg)
*Finding a game, and the lobby of the one who hosts it. Kestrel, Anna and Ben are made up.*

An agent has no friends to invite. So several copies of the game played each other on this one Mac, over a network made bad on purpose, and afterwards a script laid side by side what each of them had seen. The first match was over 22 minutes after the question. Its three copies disagreed on 112 points, above all on who had killed whom. Four minutes later four copies agreed on every kill, and by twenty past two in the morning they did so in three modes on three maps. What no agent can try is the real thing: two Macs, one Wi-Fi, two people.

**A spoken wish.** In the minute of that first match came the next message, spoken and not typed: a Zombies map of the White House, with wings to unlock, bosses with a bar for their health, and a secret in six or seven steps, “difficult to figure out, but at the same time not impossible”. Eight more agents started. After half an hour one could walk through the house, all of it grey. After another half hour it had white columns, chandeliers and snow on the lawn. And then the owner saw it: “It can't look clean and normal like the current White House. It has to look like the White House during a zombie apocalypse. So redo everything that you can.”

So the gala became the last evening of the world, and the house is what was left three weeks later. Thirteen more agents took it apart. Five furnished a wing each, and every room got a story of its own: camp beds that face the windows, a table tipped over as a last barricade, three rows of graves between the roses. One made bodies, one wrote on the walls, one thought about nothing but frights. And one built nothing at all: it looked at pictures and judged the rooms as the owner would. At ten past two 14 of 31 places had passed, at ten to four 30.

![Three places in the house, clean on the left, in ruins on the right](pictures/white_house.jpg)
*The same three cameras, five hours apart.*

![Three undead in a hall, a butler with a tray, a gardener in the snow](pictures/guests.jpg)
*Some of those who stayed. Each of them has a weakness. Filmed while the house was still clean.*

The secret is in there too, with three small ones beside it. This page keeps quiet about them, as the credits do.

**What went wrong that night.** The game got better by the hour, and from two in the morning on hardly anybody could look at it.

*The disk.* Every agent works in a full copy of the project, and every copy that opened an editor imported the whole new house for itself, up to two gigabytes at a time. At a quarter to ten 105 gigabytes were free, at three in the morning 4.7. Below eight no editor and no game may start. That rule had been made the night before, to protect the owner's Mac. Now it stopped everybody.

*The queue.* Before that the Mac had been so busy that only one editor and one game could run at a time. One long job held the editor for 37 minutes with eleven others behind it. Test games were not even served in order: one waited for over an hour while later ones walked past it.

*A shut lid.* From 23:38 to 00:24 the laptop was closed. It slept, and everybody with it.

*A full memory.* The agent that had made 270 pieces of furniture and rubble stopped at six minutes to one, because its memory was full. Others did not know and wrote to it, and each time it woke up and fell over again. What it had handed in was safe. What it had not, somebody else had to dig out the next day.

*One word.* More and more of what filled the disk belonged to agents who had finished. The lead did not want to delete anything without the owner's word. It asked for a “go” in ninety messages, but it was the middle of the night.

![Two charts: free disk space falls from 105 to 4.7 gigabytes, landings every half hour](pictures/night.jpg)
*The night in the logs. Code could still be written and handed in when nothing could be tried any more.*

So the ruined house was finished before four in the morning, and one agent after the other closed its report with the words that nobody had seen it in the game. The word came at noon. Tidying up took two minutes, building the game five. And then it stood there, dark and burning, without one error in the log.

It is not done. In the first measurements the worst views of nearly every wing took longer than a picture may take. Of 15 test nights with good shopping one in four got past round 25, and most of them should. The house has 526 new sounds, measured in every way, but whether they frighten anybody no agent can hear. The lessons of the night are in [docs/SWARM.md](../SWARM.md), and as this is written the next agents are at work on the rest.

## Who did what

**The owner** had the idea, put the trackpad first, decided, overruled the lead, played the builds and judged the films: 80 messages or so until the beta, most of them one or two sentences long, and 178 marks. One of the messages: “megacook it some more with all of this, then I will test it. swarm it”.

**The agents** wrote the code, the scripts that build the art, the tests and the texts, this page included.

**Other people** made what the game is built from. It runs on Unity 6. The credits name 941 models, scans, recordings and typefaces by 288 authors, under CC0, CC BY, MIT and open font licences. The guns are by DJMaesen, many of the bodies and the soldiers' strides from Microsoft's Rocketbox library. Nothing was taken from a commercial game.

It is not finished. As far as this page knows it has been played on one Mac only, and the list of what still looks homemade is long: [docs/CRITIQUE.md](../CRITIQUE.md).

## In numbers

| The first beta, 23 December 2026, 15:40 | |
|---|---|
| Agents | 1 lead and 134 others, at most 23 at once, and one reader in the cloud |
| Their work, added up | 261 hours, 78 % of it waiting for programs |
| Landings | 342 |
| Code | 64,279 lines that are not empty, 21,666 of them the game itself |
| Checks | 373 unit tests, 127 scripted runs of the real game. The last round: 19 suites, 2,856 checks, none failed |
| Tokens | 6.2 billion, 95 % of them the same memory read again from a cache |
| Through the API that would have cost | 3,186 dollars at list prices. It is not what the owner paid |
| The beta | version 0.1.453, a disk image of 1.7 GB for Intel and Apple silicon |

| The second night, 23 December 21:14 to 24 December 10:28 | |
|---|---|
| Agents | 28, at most 21 at once |
| Their work, added up | 88 hours, 83 % of it waiting for programs |
| Landings | 173 |
| Code | 88,004 lines that are not empty, 29,825 of them the game itself |
| Tokens | 1.7 billion, 89 % of them read again from a cache |
| Through the API that would have cost | 1,323 dollars at list prices |

![Three charts by hour: agents at work, dollars, landings](pictures/hours.jpg)
*The first beta hour by hour, from [the session in numbers](session.html). The gap on the left is the closed session, the notch at six o'clock the closed laptop.*

How to bring the numbers up to date or add a picture: [Tools/making_of/README.md](../../Tools/making_of/README.md).
