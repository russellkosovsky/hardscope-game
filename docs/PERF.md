# What a frame costs
*Commits named here are those of the private history in which the game was made. A published history may begin later; the dates still tell the order. The map Blackstone was called Blackridge until 24 December 2026, and still is in the code and in the commands.*

Measured 23 December 2026, 05:46 to 05:55, on the owner's M3 Pro, in the built app (this commit). Target: 8.3 ms on High (120 pictures a second).

## 24 December: Ultra, and the White House
Measured 24 December 2026, 14:21 to 14:38 (after) and 13:11 to 13:29 (before), on the same M3 Pro, 3456 x 2234, mains power, load 4 to 8, no other game or editor running, windowless. GPU milliseconds, typical picture / slowest 1 %; the GPU decides on every tier but Performance. Matches: 11 bots, or 24 undead alive around the player, who turns round once.

| | Performance | Balanced | High | Ultra | Ultra before |
|---|---|---|---|---|---|
| Drydock | 3.8 / 7.2 | 5.0 / 9.3 | 7.0 / 11.3 | 11.5 / 17.2 | 25.2 / 29.6 (23 Dec) |
| Outpost | 4.3 / 7.1 | 6.2 / 10.9 | 8.8 / 14.2 | 11.1 / 17.1 | 21.3 / 27.3 (23 Dec) |
| Highline | 4.0 / 6.7 | 4.6 / 8.1 | 6.1 / 8.7 | 9.1 / 13.5 | - |
| Blackstone, start ward | 4.1 / 7.1 | 6.1 / 9.8 | 7.9 / 14.1 | 12.0 / 20.6 | 33.6 / 38.5 (23 Dec) |
| Blackstone, seven zones | - | - | 7.3 to 10.2 / 13 to 24 (busy Mac) | 11.1 to 14.8 / 19.8 to 39.6 | 27.0 to 30.9 / 36.5 to 46.2 |
| White House, fifteen zones | 3.6 to 4.2 / 6.3 to 7.2 (four zones) | 4.9 to 5.9 / 9.0 to 10.3 (four zones) | 5.5 to 7.8 / 8.6 to 13.3 | 8.8 to 11.4 / 12.9 to 16.7 | 21.0 to 26.6 / 29.1 to 37.0 |

**What Ultra gave up, on every map**: ambient occlusion at full size, finer fog, 64 bit colour. In one view of the White House's hall they took 10.2, 5.7 and 2.7 ms of 26, each switched off alone; together 29.2 ms became 14.7 in the same moment. Compared as an eye at the screen sees it (`PairLook -hsTier 3 -hsPairs ultra`, `Tools/edges.py`, eight places on each map): worst single spots 1.8 steps on Blackstone, 2.7 on Drydock, 3.1 on Outpost, 3.2 on Highline, 2.4 in the house, all of it soft shade along poles, under steps and in corners. Fog and colour alone: 0.0 to 0.1. **What Ultra kept**: 4.2 million pixels, 4x MSAA (with 32 bit colour it costs hardly more than 2x), 110 m of sun shadow, the finest detail levels. Five lamps with live shadows became three in the evening: on Blackstone that cannot be told from no limit at all at 18 places, and it saves about 2 ms in its dearest views (four views, seven pairs each on a busy Mac: 2.5, 5.8, -1.2 and 1.0).

**Whole props drawn as glass** were the dearest single things in the game: the medicine cabinet (Blackstone, Outpost) took 54 to 88 ms from one metre on Ultra, and one looked through its steel. Its solid part is now drawn first and the glass over it: 21 to 33 ms, the morgue's dearest view 21.7 instead of 37.7. The same cure for the ward's curtains, Outpost's light tower and old generator (`"body"` or `"alpha": "OPAQUE"` in prop.json, PropBuilder). How to find such a thing: `HouseCost -hsParts morgue -hsClear 1 -hsRepeat 5`.

**The White House** (a map of many rooms, `GraphicsApplier.Rooms`) also ends the moon's shadow maps at 40 m in three steps: one cannot see it, and it saves up to 2,400 draws in a view. Its 1,218 smaller things throw a shadow only while they or their shadow can be seen (`ShadowSight`): 169 at a time instead of all, half the draws in every zone. **On the clock that is 0.6 ms**: draws are cheap here, pixels are not. An earlier note blamed the moon's shadows for 7 to 12 ms; that was measured in an editor on a busy Mac, quiet they cost 1.8. That nobody sees it is proven by `SightWalk`: 5,116 pictures on a walk through all zones, with opening doors, the power coming on and a scope, each drawn with and without in the same moment, worst spot 2.6 of 255.

**The ninth bake** (candles over the wall guns, five tubes and a red lamp in the bunker, shell holes of 15,000 triangles, bodies under sheets: 18 live lamps, 134 meshes and 25 decals more). 24 December, 18:08 to 18:28, game of 26623df2 beside that of 043e5fe8 at the same time, Ultra, load 40 to 75. **The Mac was busy: only counts and ratios hold, the milliseconds of the table above were not measured again.** Typical view, sum of the fifteen zones: draws +1.3 %, triangles -1.0 %, things in the shadow maps +4 % (vault +32 %, Rose Garden +19 %, elsewhere 0 to 5), lamps that reach a pixel as before (Entrance Hall 6.3 instead of 5.8, nowhere more than 12). GPU time new / old, middle of the zones: 0.94 typical, 0.95 dearest; the two rooms with the most new lamps three times more, started in the same second: Entrance Hall 12.4 against 12.6 ms, East Room 11.5 against 10.4 with a scatter of 1 to 11. So nothing that can be told from the noise; whoever has a quiet window measures again with `HouseCost -hsTier 3 -hsPlaces 1`.

## In short
- **High reaches 120 pictures a second on Drydock (6.3 to 6.8 ms) and just about on Outpost (8.3 to 8.4 ms). Blackstone takes 9.9 to 11.8 ms** with 24 undead around the player; before today's changes it was 12.4 in the same match, Drydock 8.6.
- What changed: no screen space reflections (first below Ultra, since 8b37ff1f on no tier), 2x instead of 4x MSAA, coarser fog, each judged on pictures (below), and 32 bit colour since the night. **The fog came after the measurement**: it saves 0.5 to 0.9 ms on Outpost, which brings that map to about 7.7, and perhaps 1 ms on Blackstone.
- **The graphics chip decides on High and Balanced**; on Performance it is as quick as the main thread. Ultra took 21 to 34 ms then; since 24 December 9 to 15, see above.
- **The processor is not the brake.** The main thread needs 3.8 to 4.8 ms.
- Earlier numbers in our notes (13 to 18 ms, of which 7 to 15 ms main thread) came from a busy Mac, and from windowless runs without render thread, MSAA and 16-bit colour. Do not use them.

## The four tiers
| | Performance | Balanced | High | Ultra |
|---|---|---|---|---|
| typical frame, Drydock / Outpost / Blackstone (24 December) | 3.8 / 4.3 / 4.1 ms | 5.0 / 6.2 / 6.1 ms | 7.0 / 8.8 / 7.9 ms | 11.5 / 11.1 / 12.0 ms |
| pixels drawn, then scaled up to the screen | 1.0 million | 1.5 | 2.3 | 4.2 |
| smooth edges (MSAA) | none | 2x | 2x | 4x |
| sun shadow | 1024, 2 cascades to 40 m | 2048, 3 to 60 m | 4096, 4 to 80 m | 4096, 4 to 110 m |
| point lamps with live shadows | 1 | 2 | 3 | 3 (5 until 24 December) |
| fog (share of the picture's size, slices) | 6 %, 32, sun only | 8 %, 48 | 8 %, 48 | 8 %, 48 (16 %, 96 until 24 December) |
| ambient occlusion | half size, 4 samples | half size, 8 | half size, 8 | half size, 8 (full size, 16 until 24 December) |
| colour | 32 bit | 32 | 32 | 32 (64 until 24 December) |

**What the game picks on its first start** (`GraphicsApplier.Detect`, tested in GraphicsTests; new since 24 December): the graphics chip limits, so it decides. **All of this is an estimate**, this Mac's frame times divided by rough graphics power (M3 Pro = 1: M1 0.4, M2 0.55, M3 0.6, M4 0.7, M1 Pro 0.8, M2 Pro 0.95, M4 Pro 1.3, M1 Max 1.4, M2 Max 1.8, M3 Max 2.1, M4 Max 2.5, from memory of public benchmarks); nobody has run the game on another Mac.
- The rule: the best tier whose slowest 1 % should stay under 16.7 ms on the dearest map (Blackstone): 60 pictures a second even in the dearest places, not only typically.
- M1, M2, M3: **Performance** (Balanced would take 18 to 28 ms in the dearest places). An M1 may still miss 60 there, 18 ms.
- M4, M5, M1 Pro: **Balanced**. M2 Pro and M3 Pro, the owner's among them: **High**. M4 Pro, every Max, the Ultra chips: **Ultra**. Less than 9 GB of memory never gets more than Balanced.
- As long as a match runs below 57 pictures a second (seven of ten pictures), the game steps down, one tier after the other, and in the end to three quarters of the resolution; it never touches a tier the player chose.

## What High gave up, and how it was judged
Pairs of pictures from the same frozen match, 14 to 18 places on each of the three maps (`PairLook`), and the ten spots with the most fragile edges in motion (`EdgeLook`: the camera walks past at 1.5 m/s, 120 pictures a second). Both are compared by `Tools/edges.py` the way an eye 60 cm from a 16 inch screen sees them, in steps of lightness from 0 (black) to 100 (white); side by side people begin to notice about 2.
- **Reflections (SSR): gone on every tier.** The feature is out of the renderer since 8b37ff1f, not only switched off: as long as it is in, URP builds the world shader for "reflections on" only and drops the variants without them, so wherever they were off (Outpost always, Drydock on High) bullet holes, stains and contact shadows were missing in the finished game. `PreviewCheck` shoots at walls and fails when no hole shows. Why they went off in the first place: at 27 places on Drydock and Blackstone, Drydock's puddles among them, 0.0 % of the pixels differ by more than 12 of 255 (Outpost never had them). The pass ran and cost its 2.2 ms, but nothing of it reached the picture, not even with its smoothness limit at 0, full resolution and 128 steps; the mirror image in the puddles comes from the baked reflection probe. Why is open, see "Proven".
- **MSAA 2x instead of 4x.** Distance to a far finer picture at the worst spots: 4x 3.6, 2x 3.8, none 4.8 steps; crawling edges in motion: 2.5, 2.8, 3.8. The largest loss at a single spot is 0.9 steps (the wire mesh of Outpost's earth walls), far below what people notice side by side; without MSAA thin lines visibly break up. What does show is the number of pixels: 2x with 2.7 million is as good as 4x with 2.3. Through the sights of the carbine it is the same: 2.5, 2.7 and 4.4 steps, no crawling.
- **Shadows stay: 4 cascades to 80 m.** 2 to 40 m saves less than could be measured, and one sees it on Drydock: the crane's trolley far off stands in full light, shadows on the barrels in the shed change their shape (up to 14 steps, 3 % of the picture).
- **Fog as on Balanced** (8 % and 48 slices, was 12.5 % and 64): nothing differs by more than 2 steps at 24 places on the three maps, stills only. Finer fog costs 0.5 and 0.9 ms on Outpost (forty pairs in turn on a busy Mac, `-hsRepeat`; the method's own error there 0.03) and about 1 ms on Blackstone, where the error was just as large.
- **Lamp shadows stay: three point lamps.** With two, up to 8.7 steps over 3 % of the picture on Blackstone (start ward).
- **Ambient occlusion, bloom, shadow map: untouched.** Half the shadow map changes 1 to 3 % of Outpost's pixels by more than 12 of 255.

## Real matches
Milliseconds, typical frame / slowest 1 %, two matches of each kind, 8 seconds per line. GPU and threads from the first one.

| match, quality | frame | 2nd match | GPU | main thread | render thread |
|---|---|---|---|---|---|
| Drydock, High | 6.8 / 11.9 | 6.3 / 9.5 | 6.7 / 9.2 | 4.3 / 11.9 | 2.1 / 4.2 |
| Drydock, High with reflections and 4x MSAA | 8.6 / 11.9 | - | 8.5 / 11.8 | 4.6 / 5.9 | 2.3 / 3.3 |
| Drydock, High with 2.7 million pixels | - | 6.6 / 9.2 | 6.5 / 9.1 | 3.8 / 5.0 | 1.8 / 2.7 |
| Drydock, Balanced | 4.2 / 8.2 | 4.4 / 5.8 | 3.8 / 6.6 | 4.1 / 8.2 | 1.8 / 2.9 |
| Drydock, Performance | 4.1 / 5.2 | 4.3 / 5.4 | 3.2 / 5.3 | 4.1 / 5.0 | 1.8 / 2.2 |
| Drydock, Ultra | - | 25.2 / 29.6 | 25.0 / 29.5 | 4.4 / 5.8 | 2.2 / 3.3 |
| Outpost, High | 8.3 / 22.9 | 8.4 / 11.7 | 8.2 / 12.7 | 4.5 / 22.9 | 2.2 / 3.6 |
| Outpost, High with reflections and 4x MSAA | 8.4 / 12.3 | - | 8.3 / 12.2 | 4.2 / 5.3 | 2.0 / 2.8 |
| Outpost, High with 2.7 million pixels | - | 8.6 / 12.2 | 8.5 / 12.2 | 4.4 / 5.9 | 2.0 / 2.8 |
| Outpost, Balanced | 5.0 / 9.3 | 6.1 / 9.1 | 4.9 / 9.2 | 4.1 / 5.8 | 2.0 / 2.6 |
| Outpost, Performance | 4.3 / 6.0 | 4.6 / 6.1 | 3.8 / 6.0 | 4.2 / 5.8 | 1.8 / 2.3 |
| Outpost, Ultra | - | 21.3 / 27.3 | 21.2 / 27.3 | 4.2 / 5.6 | 1.9 / 3.0 |
| Blackstone, High | 9.9 / 15.5 | 11.8 / 16.2 | 9.8 / 15.3 | 4.3 / 5.2 | 2.8 / 3.3 |
| Blackstone, High with reflections and 4x MSAA | 12.4 / 18.3 | - | 12.3 / 18.2 | 4.9 / 5.8 | 3.4 / 3.9 |
| Blackstone, High with 2.7 million pixels | - | 12.2 / 16.5 | 12.1 / 16.4 | 4.7 / 6.2 | 2.8 / 3.6 |
| Blackstone, Balanced | 6.9 / 11.1 | 7.9 / 11.8 | 6.8 / 11.0 | 4.1 / 5.2 | 2.6 / 3.0 |
| Blackstone, Performance | 4.3 / 7.2 | 5.6 / 8.3 | 4.3 / 7.1 | 3.8 / 5.1 | 2.1 / 2.7 |
| Blackstone, Ultra | - | 33.6 / 38.5 | 33.5 / 38.3 | 5.8 / 6.7 | 3.0 / 3.7 |

**Highline** came later (23 December, 10:07, build of 8e3f9334, load 14 to 19, Drydock in the same window for comparison): High **7.3 / 11.7 ms** (GPU 6.8 / 12.0, main thread 7.2, render thread 2.8), Balanced 6.2 / 8.2, Performance 5.4 / 8.1; Drydock 7.6 / 13.2, 5.7 / 9.2, 4.4 / 6.6. So its city of 95,000 triangles in one shader, the nets and the traffic cost no more than Drydock's harbour, and here the main thread is as slow as the GPU.

Main thread, render thread and GPU work side by side, so a frame lasts as long as the slowest of the three.
- **Drawn** (read back from the renderer): 3456 x 2234 from 1886 x 1219 with 2x MSAA in 11-bit colour on High, from 1523 x 984 with 2x on Balanced, 1382 x 893 without on Performance, 2549 x 1647 with 4x in 16-bit colour on Ultra. Up to 4,900 draw calls and 3.4 M triangles on Drydock, 3,600 and 3.3 M on Outpost, 4,000 and 10.6 M on Blackstone.
- **What was played**: Drydock and Outpost are Team Deathmatch seen through the eyes of the living bots in turn; Blackstone is round 16, the player surrounded by the horde, turning round once.
- **Conditions**: mains power, no heat warning, load 11 before and 7 after, no other game or editor running. The owner's normal desktop programs were open.
- **Not in it**: drawing the HUD (nothing measurable on the GPU, at most 0.4 ms of main thread), waiting for the screen, sound output, and the first use of a shader (see "The first match on a new Mac").
- The one frame of 22.9 ms on Outpost was the main thread and did not come back in the second match.

## Blackstone's lamps
Measured lamp by lamp at the two places where they cost most (start ward, middle of the horde; `LampCost`, High). All live lamps together 2.6 and 3.4 ms, at the weapon crate upstairs 3.3 (5.2 in the night, before the lighting of c9f29b9c); **nearly all of it is shadow: 1.9 and 2.2 ms**. In the fog they cost 0.0 to 0.7 ms.

| lamp (all `Lamps_Working/Lamp/Light`, Mixed, with shadow) | costs | of it its shadow |
|---|---|---|
| pendant in the start ward (-8.3, 2.6, -8.2) | 0.8 to 1.1 ms | up to 1.2 |
| sodium lamp in the back yard (-6.0, 3.4, -16.4) | 0.6 | 0.5 |
| sodium lamp in the back yard (7.4, 3.4, -16.4) | 0.4 | 0.7 |

A lamp without shadow costs 0.2 ms at most: baking those gains nothing. Shadows of things that stand still are baked for all three, so taking the live shadow of a yard lamp only takes the moving shadows of the undead at the boarded windows. That would bring about 1 ms for both; the ward's pendant should keep its own.

**The lit front** (`P_BlackridgeFront`: windows, beams, globes, lantern, sign; only with power). High, 3456 x 2234, whole front on and off in turns, 24 pairs, quiet window of 23 December 13:51, load 12. The middle half of the pairs spreads by 0.5 to 1.2 ms, so read these as about half a millisecond, not to the tenth:

| seen from | whole frame | of it the front |
|---|---|---|
| the fence (Z28) | 9.8 ms | 0.25 |
| beside the arcade | 9.3 | 0.54 |
| the middle of the yard | 10.9 | 0.70 |
| 5 m from the dining room's windows | 8.8 | 0.54 |
| the hall upstairs | 13.2 | 0 |

What made it cheap: beams and halos are tested against the depth first (drawn through walls they cost 1 to 2 ms, in rooms too), light on the ground is a flat sheet and no volume, no halo where a beam already glows, three real lamps without shadows and with a short reach.

## What each feature costs on High
From the night of 23 December, when High still had reflections, 4x MSAA and 64 bit colour; Outpost was not part of it. GPU milliseconds saved when it is switched off, in the dearest and in a usual place of each map. The threads gain at most 1 ms from any of them.

| feature | Drydock dear | Drydock usual | Blackstone dear | Blackstone usual | mean |
|---|---|---|---|---|---|
| everything as it was | 12.9 | 11.2 | 17.6 | 13.8 | |
| 2.3 instead of 1.0 million pixels | 4.9 | 4.0 | 6.2 | 4.7 | **4.9** |
| SSAO, reflections and decals together, with their depth pass | 4.4 | 3.7 | 3.3 | 3.3 | **3.7** |
| 4x MSAA instead of none | 2.7 | 2.3 | 5.3 | 1.7 | **3.0** |
| 2.3 instead of 1.5 million pixels | 2.8 | 2.3 | 3.9 | 2.7 | **2.9** |
| gun and hands, by a camera of their own as it was then (see "Landed") | 2.6 | 2.4 | 3.6 | 2.9 | **2.9** |
| of it: shadow maps drawn a second time for the gun | 0.9 | 0.5 | 1.4 | 1.6 | **1.1** |
| reflections (SSR) | 2.9 | 2.7 | 1.5 | 1.9 | **2.2** |
| volumetric fog | 2.2 | 1.5 | 2.3 | 1.8 | **1.9** |
| live lamps with their shadows | none | none | 5.2 | 2.2 | |
| sun or moon shadows | 1.1 | 0.7 | 2.2 | 2.8 | **1.7** |
| 4x instead of 2x MSAA | 0.7 | 1.6 | 3.1 | 0.8 | **1.5** |
| scaling up to the screen | 2.1 | 1.7 | 1.2 | 0.7 | **1.4** |
| 64 instead of 32 bit colour | 1.6 | 1.2 | 0.9 | 0.9 | **1.2** |
| ambient occlusion (SSAO) | 1.0 | 0.8 | 0.7 | 0.9 | **0.9** |
| all bodies | 0.2 | 0.4 | 0.6 | 1.7 | **0.7** |
| all post-processing | 0.1 | 0.9 | 0.9 | 0.6 | **0.6** |

Too small to measure (mean below 0.6): 4 instead of 2 shadow cascades, sun shadows beyond 40 m, 4096 instead of 2048 shadow map, bloom, particles, finer detail levels, the picture copy for haze and glass.

**How far to trust a row**: steps that changed nothing in the picture still gave between -0.7 and +1.2 ms at a single place. A mean over four places is good to about 0.3 ms.

## What a crowd costs
Measured 23 December 2026, 05:55 to 06:20, in the app of c37b1596 (High, 3456 x 2234, graphics jobs on, mains power, load 6 to 9). Bodies walk on the spot in front of the player, with and without them in turn, four times each; the middle of the differences, in milliseconds. Near = 3 to 7 m, far = 14 to 24 m. "Game" and drawing are part of the main thread.

| | GPU | main thread | of it game | render thread | triangles |
|---|---|---|---|---|---|
| Blackstone, 24 undead near | 1.0 | 1.2 | 0.6 | 0.5 | 1.1 M |
| Blackstone, 24 undead far | 1.0 | 1.1 | 0.5 | 0.4 | 0.7 M |
| Blackstone, 11 soldiers with guns near | 1.6 | 0.8 | 0.5 | 0.6 | 1.3 M |
| Blackstone, 11 soldiers far | 0.8 | 0.7 | 0.5 | 0.4 | 0.6 M |
| Drydock, 24 undead near | 1.4 | 1.2 | 0.6 | 0.4 | 1.1 M |
| Drydock, 24 undead far | 0.7 | 1.1 | 0.5 | 0.3 | 0.7 M |
| Drydock, 11 soldiers near | 1.8 | 0.9 | 0.6 | 0.5 | 1.3 M |
| Drydock, 11 soldiers far | 0.5 | disturbed | | | 0.6 M |

The same places without bodies: GPU 12.9 ms on Blackstone, 10.4 on Drydock. **Bodies are not the brake, and nothing cheap is left in them.** Tried:
- **Shadows from a coarser mesh**: 0 to 0.4 ms less on the GPU, 0.3 ms more on the main and 0.2 on the render thread, because every body then has a second skin. All shadows of the bodies together are only 0.1 to 0.4 ms.
- **The next coarser mesh twice as early**: 0.2 to 0.4 ms on the GPU, visible on faces and hands. Not done.
- **Feet on steps** (two rays per body): 0.07 ms for the whole crowd. **Telling the engine only the animation weights that changed**: 0.02 ms, not worth the code.
- Skinning runs on the processor (player settings), which suits a game whose limit is the GPU.

Again: `python3 -I Tools/app.py make`, then in a quiet window `HS_APP=.swarm/app/HARDSCOPE.app HS_SCENARIO=CrowdCost Tools/perf.sh .swarm/crowd ZM_Blackridge MP_Drydock` (about 6 minutes).

## The first match on a new Mac
macOS compiles every GPU program the first time a game uses it, once per Mac and game. Here they were all there already, so nobody saw what a friend would have seen: 18 to 24 seconds of compiling spread over loading and play. Now they are made at the menu and behind the loading card, in the order of need (`ShaderWarmup.cs`, `ShaderTexts.cs`). The White House is in the lists since 24 December (game of 5eff85a0).
**Again**: `python3 -I Tools/coldstart.py <map>` (three minutes, empties only the cache of its own test copy). **After changes to shaders, materials or tiers**: `python3 -I Tools/warmup.py record <finished app>`; `warmup.py check` says when that is due, and `make_dmg.sh` asks it.

23 December 2026, 13:58 to 14:27, load 5 to 12, game of 11313e5f with an empty shader cache, High, 3456 x 2234, 40 s of play (Drydock after: 60 s) with guns, grenades, killstreaks, blood, death and kill cam; on Blackstone doors, power, perks and the box. Pictures later than 30 ms:

| map | in play, before | in play, now | countdown, before / now | longest stop behind the card, before / now |
|---|---|---|---|---|
| Drydock | 16, worst 1519 ms | 1, 30 ms | 1588 / 56 ms | 4503 / 189 ms |
| Outpost | 11, worst 446 ms | **none** | 1193 / 45 ms | 4265 / 130 ms |
| Highline | 23, worst 1495 ms | 3, worst 204 ms | 512 / 52 ms | 3814 / 129 ms |
| Blackstone | 20, worst 531 ms | **none** | - | 4786 / 449 ms |

- The menu keeps running while it works, not quite smoothly: 25 to 32 of about 550 pictures later than 30 ms (before 2), longest 135 ms (before 135). The first picture of a new Mac's first start comes after 5.6 to 7.8 s (before 5.3 to 5.6).
- **The very first start, 24 December, final build of 0.1.743, empty cache, quiet Mac, High**: all 459 shared programs ready 11 s after the launch, while the menu stands; whoever presses Start as fast as he can sees the White House's card for 3.1 s (longest without a new picture 0.6), Blackstone's for 1.6 s (0.4). At load 40 to 64 the same card stood 21 s. In the first night after it one picture came late because of a missing program (43 ms).
- From the second start on it costs nothing one could notice: loading card up for 0.90 s with the lists, 0.87 s without.
- **Left**: on Highline 0.2 s when the first kill cam begins, a compute program of the fog (`VolumetricLighting`), which such lists cannot hold; on Blackstone 0.45 s behind the card, not a shader: the mode builds its undead and machines in one frame.
- **Not proven**: a window (the numbers come from a game that draws into a texture with a window's formats), other Macs. Metal translates about 18 shader texts a second here, however many ask, and a map needs 180: on an M1 whoever starts a match within the first 15 seconds may see "Preparing this map. Only the first time." for some seconds, at most 25.
- **The game's own code** (`CodeWarmup.cs`, 24 December): Mono compiles each method when it is first called, in the middle of a match. Now all 11,084 are compiled before, 3 ms of every picture at the menu and 24 behind the loading card: 0.9 to 1.0 s in all, done 4 to 5 s after the start. `RuntimeHelpers.PrepareMethod` does nothing in the finished game; asking for a method's address does it. **It wins little here**: over the 67 first moments of a night in the White House (`HouseFirsts`) the longest work for one picture was 15 and 16 ms with it and 17 without; the 45 ms of an earlier note came from a busier Mac. It stays because it costs nobody anything and a slower Mac compiles more slowly; that is a guess.
- **Large, not done**: the player setting `metalCompileShaderBinary` (hidden, off) might put compiled shaders into the build, which would save the texts altogether; it makes every shader compile anew in every copy.

## Landed
- **The gun in the main picture** (`GunPass`, `GunShade`; 23 December, load 11 to 15, both ways in one app, High, 3456 x 2234). It had a camera of its own, which drew all shadow maps a second time. Milliseconds less than with that camera:

  | | GPU | main thread | render thread |
  |---|---|---|---|
  | Drydock, dearest / usual place | 0.6 / 0.0 | 0.7 / 0.6 | 0.4 / 0.2 |
  | Blackstone, dearest / usual place | 2.9 / 2.7 | 0.5 / 0.8 | 0.5 / 0.6 |

  Gun and hands now cost 0 to 0.9 ms on the GPU and 0.1 to 0.2 on the main thread. Metal's list of render passes is the same with and without a gun, but for one small shadow map: the picture is not stored and loaded again for it. Compared in pairs of the same moment on three maps, the gun looks as before; what differs: it no longer shades itself from lamps, and with a wall within 0.9 m toward the sun the part of it that the player's own body hides from the sun is all lit or all dark.
- **Limit on lamp shadows** (`ShadowBudget`): live shadows for three point lamps on High, one on Performance. Blackstone (measured together with baked occlusion, which by itself gains nothing): High 14.5 to 13.7 ms, slowest 1 % 21.1 to 19.3; Performance 6.1 to 4.7 ms. Drydock has no such lamps. Pictures from 14 places: no difference on High; on Performance some warm light comes through a wall in the dining room and in the boiler room.
- **32 bit colour on High**: 0.9 to 1.6 ms at the four places. No banding in the darkest smooth areas of Blackstone, also not brightened eight times; blue is up to 3 of 255 darker in glowing fog.
- **Heat haze** without torn edges; on Performance, which has no copy of the picture to bend, it is simply not drawn.
- **Not landed: baked occlusion.** Up to 790 draws less, no measurable gain on GPU or main thread, 6 to 12 minutes per bake on Drydock.

## Proven, and what is not
- Proven: the tables above, for this Mac. Two matches of the same kind differ by up to 0.5 ms on the multiplayer maps and by up to 1.9 on Blackstone, where the horde stands differently each time.
- A guess: other Macs. Nobody has measured an M1, an Intel Mac or a Mac on battery. The numbers for other Macs in "The four tiers" are the owner's frame times divided by rough graphics power.
- The lines for High in "Real matches" were taken with the finer fog (12.5 %, 64 slices).
- Did not work: splitting the 2 ms of game logic by module. The error was as large as the parts.

## Measure again
`python3 -I Tools/u.py method Hardscope.EditorTools.GameBuild.Mac`, then on a quiet Mac `Tools/perf.sh .swarm/perf` (about 7 minutes for both maps; `HS_ARGS="-hsLive 3 -hsPictures 1"` for a quick look with a picture of every step). Look at the pictures before you believe a number: in three versions of this tool the world, the MSAA or half of the colour bits were missing, and it was always too cheap. Pictures with a setting on and off: `HS_SCENARIO=PairLook HS_ARGS="-hsPairs msaa,fog,cascades -hsTier 2" Tools/perf.sh .swarm/pairs ZM_Blackridge`, then `$(python3 -I Tools/where.py python) -I Tools/edges.py pairs`. All tiers in a match without the feature table: `HS_SCENARIO=MatchPerf HS_ARGS="-hsTiers 2,1,0"`. Lamp by lamp: `HS_SCENARIO=LampCost`.


## GPU Resident Drawer, GPU occlusion culling, static batching: no
Tested on 23 December 2026 in one built app (High, 3456x2234, graphics jobs on, mains power, load 5 to 8, no HUD). Same match, same 18 or 19 views with time almost stopped, each method on every view, ordinary drawing once more at the end. The table shows the middle difference to ordinary drawing in milliseconds; plus = slower. Two runs of ordinary drawing differ by 0.1 or less (GPU on Outpost 0.25).

| | main thread | render thread | GPU | frame | processor, all threads | draw calls, middle view |
|---|---|---|---|---|---|---|
| Drydock, Drawer | +0.95 | -0.08 | +0.48 | +0.30 | +1.6 | 1702 to 1359 |
| Drydock, Drawer + GPU occlusion | +1.44 | +0.50 | +0.68 | +0.75 | +3.2 | 1702 to 1456 |
| Blackstone, Drawer | +1.20 | -0.09 | +0.25 | +0.19 | +2.0 | 2203 to 2146 |
| Blackstone, Drawer + GPU occlusion | +1.78 | +0.53 | +0.55 | +0.66 | +3.8 | 2203 to 2223 |
| Outpost, Drawer | +0.80 | -0.13 | +0.93 | +0.96 | -0.9 | 3195 to 1663 |
| Outpost, Drawer + GPU occlusion | +1.22 | +0.30 | +2.15 | +2.03 | +1.0 | 3195 to 2013 |

The main thread was slower in every single view on all three maps. Live, five seconds each, the slowest 1 % got no better either: main thread on Drydock 6.4 to 7.2 ms ordinary, 8.6 with the Drawer, 14.7 with occlusion; Blackstone 6.6 to 7.3, 8.7, 8.4; Outpost 5.6 to 6.5, 6.8, 9.8. Pictures from 8 places per map were equal on Drydock and Outpost; on Blackstone the lamps flicker, and no difference went beyond what two ordinary runs show by much (worst 32-pixel tile 22 of 255 against 17).

Why (measured unless marked):
- There is little to gather. The maps have 1,300 to 4,000 mesh renderers with 640 to 820 different meshes, so one Drawer draw replaces only 1.1 (Blackstone) to 1.9 (Outpost) ordinary ones.
- Draw calls are cheap here. Baked occlusion took 1,100 of 2,800 draws away on Drydock: 0.1 ms less on the render thread, nothing on the main thread or the GPU.
- The main thread's own computing time hardly changes with the Drawer, its wall time grows by about 1 ms: it waits, probably for the Drawer's culling jobs (guess).
- GPU occlusion does hide things (triangles on Outpost 3.4 to 1.6 million) but costs every camera a second depth pass and a depth pyramid, and triangles are not what limits this GPU, pixels are.

Static batching is off (Unity's default for this project) and stays off: on Drydock 1,891 of 2,094 renderers went into batches, the main thread stayed at 4.6 ms, the render thread won about 0.2 ms (another app, so not paired), and the app grew from 1.50 to 2.07 GB.

Nothing of this is in the game. The Drawer would also need its shader variants in every build, 907 instead of about 400, and the first build took 17 instead of 7 minutes. To test again, for example with a new Unity or a map of many equal parts: `git fetch origin refs/wip/drawer`, commit 686b65bd has the settings, the shaders, the stripper, `DrawerCheck` and `Tools/drawer.py`.
Traps for whoever does: render one picture per Unity frame, the Drawer keeps its books per frame; do not trust the editor, which said 45 % more main thread where the app says 21 %; leave out extra cameras such as one for the HUD, GPU occlusion charges each of them; compare in one app and one match, and always with `-force-gfx-jobs native`.
