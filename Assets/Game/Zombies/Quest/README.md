# THE HOUSE REMEMBERS: how the secret of the White House works

> **STOP. This page tells everything.** If you want to find the secret yourself, close it now. Nothing in it is needed to play the map. If you are stuck, play on for a round: the house helps by itself (lamps sink and a warm light swells over the next thing after one round without progress; after two the big portrait in the Cross Hall turns into a picture of it, and one is told so wherever one is).
>
> &nbsp;
>
> Three small hints without giving anything away: 1. everything on this map that looks odd has a reason; 2. things that belong together are never far apart; 3. a wrong try costs next to nothing.

&nbsp;

&nbsp;

&nbsp;

&nbsp;

&nbsp;

&nbsp;

# The way through

Times, orders and pictures are drawn anew every night. Each step pays 500 points. The two threads (clocks and hearths; telephone and eagles) can be done in any order, they meet at the desk.

## Act I: The house wakes (from round 1, no power)
1. **Clocks.** Four tall clocks stand still: Entrance Hall, Blue Room, State Dining Room, East Room. The charred watch under glass in the Entrance Hall shows the moment the house stopped; the half burnt letter in the Red Room says it in words, and on its back somebody tells what it has to do with the clocks. Hold the use key at a clock to run its hands forward (a quarter of an hour a step) and let go at that time. Right: it ticks. Wrong: a sigh and ten points; until the first is right, the watch flares up and strikes in answer. When all four are right the big portrait in the Cross Hall burns, and a lantern stands behind it.
2. **Hearths.** The flame has the colour of the room it wants: red (Red Room), green (Green Room), blue (Blue Room), gold (State Dining Room; a brass plate over each fire names its room). Hold it to that fireplace, then look at the next colour: its embers wake as soon as the flame is in the room. It shrinks as you walk; the dead who fall near you feed it. With the lantern only a pistol fits the other hand; reaching for a bigger gun puts it down. Out, or left behind: it is back behind the portrait. A wrong hearth drinks a third of it. After the fourth **the Butler** steps out of the last hearth. Where he falls lies a **silver key**.

## Act II: The line (needs power)
3. **The call.** The telephone in the Oval Office rings. In the receiver are four bells, three times over. On the switchboard in the East Wing every socket has a picture and its own bell. Plug in the four in the order heard. (The operator's headset on the right of the board plays them again.) A wrong line falls out and bites a little; the right ones stay. Who cannot tell bells apart: the wall map in the situation room shows the same four pictures in order, then a dark moment.
4. **Eagles.** Three stone eagles open their eyes: Rose Garden, theatre, Centre Hall upstairs. (The photograph on the switchboard shows them; its back says what they want.) Let ten of the dead fall within twelve metres of each. Take the feather it holds out.
5. **The desk.** The silver key opens the front of the desk in the Oval Office. In it is a model of the house with three slots. Lay the feathers in: far away a wall sinks. In the light of the lantern foot prints of ash lead there, to the back of the vault. (The vault itself: throw the lever in the bunker and the one in the situation room, in any order; the lamps over the blast door turn green.)

## Act III: 1814
6. **The oath.** In the walled-in room set the lantern on the stone and keep the four fires burning. Twelve marks on the stone are the clock, 90 seconds with all four fires, slower with fewer. Three blows of the dead put a fire out; hold the use key to light it again. At half time **the Gardener** breaks in. All four out, knocked down, or away for a quarter of a minute: try again next round. Afterwards a stair leads straight up to the lawn.
7. **The night of the fire.** On the South Lawn **the General** comes in a coat of flame that takes every bullet. Near the fountain he steams (the newspaper in the walled-in room says why). One of three valves has pressure: it gurgles, shakes and drips. Shoot it (or turn it) while he is near the basin: he is open for eight seconds. Pull out the burning standards, they call the dead. At last he burns out, slow and hard hitting. Leave the lawn for a minute and he goes, and comes back as wounded as he was. Whoever knows nothing is told in between what has just happened: that his fire takes every bullet but hisses near the fountain, that a valve shakes, that he stood too far away.

**Reward:** morning; all six tonics for the rest of the night; **the Ember** on the tactical key (Q): a wave of fire, once a minute; 2,500 points and a medal; a golden lantern on the map's card in the menu for good.

# Three small ones
They need nothing from each other nor from the large one, and pay 250 points each.
- **Good Boy.** A collar in the nursery upstairs, a bowl in the pantry, a kennel in the Rose Garden in which somebody whines. Bring him both. A pale dog comes out, runs with you for five rounds, bites whoever comes near you and digs out one power-up a round. Then he sleeps; two rounds later he can be called again.
- **The Last Dance.** Three music boxes play one voice each: ball room, bedroom upstairs, cinema. Wind up all three: the waltz of the last evening goes through the house, and the dead dance for ten seconds. Once a night.
- **Eyes in the paintings.** Somebody watches out of five portraits (Cross Hall, State Dining Room, East Room, corridor of the West Wing, Centre Hall upstairs) and looks away when you aim. Shoot out all ten eyes: in the Cross Hall a sixth painting opens, behind it a tonic you do not have yet.

# For whoever works on it
- `ZmSecret` is the engine (made by ZombiesMode when the map has ZmQuest markers), `SecretPlan`/`SecretState` the pure numbers (tests: `SecretTests`), `*Part` the seven steps, `Quest*` the things. `ZmBlastDoor` with its levers belongs to the map and works without the secret. `ZmSecret.Asleep` switches everything else off.
- Things are found by marker id; a missing marker logs a warning and stands somewhere near. Models: `Resources/Zm/Quest_<Name>`, else plain shapes. Materials, type: `BuildZmQuest.Build`; pictures: `Tools/zombies/quest_art.py`.
- Whatever goes wrong, nothing is lost: key and feathers are pockets, the lantern goes back to its niche, a boss that is gone for any reason counts as gone, a step that throws is logged once and the others go on.
- Checks: `app.py play ZmLevers`, `ZmQuest` (whole, `-hsShots 1` for every clue as the player sees it, `-hsWalk 1` on foot with the horde), `ZmQuestWrong` (every wrong thing, and a death in each step); `ZmSmallSecrets` (the three small ones, `-hsOnly boy,dance,eyes`), all of them in `ZmQuestSuite`; `-hsMap`, `-hsSeed`, `-hsBlind 1` (draws nothing, several times faster). `ZmFinale`: the General alone, by hands like a person's and with the horde about, as often as wanted (`-hsHands new,average,good -hsKnows 0,1 -hsRuns 3`), then the reward and the next round; `-hsLook 1` only pictures. `ZmQuestBreaks` (`-hsParts`): everything that was wrong once; `ZmMonkey`: every key and step at random moments. Every line the player reads is in the report (SAID).
- Oath and finale have the night to themselves: no Whiteout, Blackout or other event (`ZmEvents.Hold`), no boss of the round.
- What has happened is said in two short lines (`ZmSecret.Say`; `Once`: only the first time in a night), never what to do. They stay as long as one needs to read them in a fight (`AnnounceEvent.Seconds`). What helps: `SecretPart.Nearby` = everywhere lamps may flicker, `Next` = what the portrait shows, one picture a round.
- Small secrets: `SmallSecret`, one class each, there only when the map has their markers (`Needs`).
