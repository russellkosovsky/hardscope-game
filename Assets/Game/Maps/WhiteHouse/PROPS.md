> Spoiler: the list "Things of the secret" further down names what the secret of this map is made of.

# Living ruin (whscare): fire, wind, snow, drips, frights
In your file: `D("BarrelFire", x, y, z, yaw)` (BuildWhiteHouse.Dread.cs), at any time: a piece that is not made yet is left out without an error and appears as soon as it has landed. Nothing here costs anything while nobody sees it. They bring their own light, sound and movement; do not add lamps to them.
Not more in one room (what one sees at once): 2 fires, 1 swinging lamp, 2 dying lamps, 2 windows with snow, 1 dust or ash, 2 drips, 1 papers. One fright for a room, not in every room, and never within 5 m of a ZmQuest marker.
**Fire and light**
| D(...) | Origin, size | Use |
|---|---|---|
| BarrelFire | floor, 0.6 wide, 0.9 high, solid | where people lived: camps, garden, colonnades. The best pool of light there is. 1 m free around it, nothing above it below 3 m |
| EmberBeam | floor, 2.6 along X, 0.3 high, solid | a fallen beam that still glows and smokes, below a ceiling that came down |
| EmberHeap | floor, 1 m across | ashes with fire in them: burnt corners, in front of a hearth |
| CableSparks | ceiling, hangs 1.3 down | torn cable, sways, spits sparks every few seconds and lights the room for a blink (only once the power is on). Not over a way at less than 2.2 m |
| LampSwing | ceiling, hangs 1.1 down | bare lamp that swings by itself; its light and the shadows swing with it. Corridors, bunker, pantry |
| LampDying | ceiling, 1.2 along X | tube lamp that hangs on one end and stutters, dark until the power is on. Offices, below |
| CandleHeap | floor or table, 0.5 across | candles burnt down in their wax: camps, altars of the missing, bodies |
**Wind and snow**
| D(...) | Origin, size | Use |
|---|---|---|
| CurtainTorn, CurtainTornLow | wall at the floor, 1.4 wide window, 3.6 / 3.0 high, +Z into the room | torn white net that blows into the room at a broken window. Together with or instead of our heavy curtains. Torn differently: CurtainTornB, CurtainTornC (and Low). CurtainTornRed, CurtainTornLowRed: with a bloody hem, two in the whole house |
| PlasticSheet | floor, 1.7 wide, 2.5 high, across Z | hung in a doorway or round a triage bed; one walks through it, it moves |
| SnowIn | middle of the sill of a broken window, +Z into the room | snow that blows in, 3.5 m deep, and the drift below it. Sill about 0.8 above the floor |
| SnowHole | in a hole in the ceiling, middle | snow that falls straight down from there, 4.2 m; put a drift of whprops below. (SnowIn is only for windows: it brings its own drift 0.8 below) |
| MoonShaft | in a hole in the ceiling, middle | shaft of moonlight with dust down through the hole, 2.2 x 2; `scale` for other holes |
| MoonBeam | middle of a window, +Z into the room | pale shaft of light with dust in it. Only south and west windows, one or two in a room |
**In the air**
| D(...) | Origin, size | Use |
|---|---|---|
| DustRoom, AshRoom | floor, middle, 8 x 4 x 8 (scale for smaller rooms) | dust that hangs in the light; ash that falls in burnt rooms |
| Drip | floor below the spot, `tall:` = height of the ceiling | drops from the ceiling, ring and wet spot on the floor |
| Papers | floor, 3 x 3 | sheets that stir and lift now and then: offices, press room, triage |
| Flies | floor at a body or bad food | small swarm, one hears it when near |
| SmokeThin | floor or thing, 2.5 high | thin smoke out of something burnt |
**Frights** (quiet until the house decides to use one; look plain until then)
| D(...) | Origin, size | Use |
|---|---|---|
| SheetBody | floor, 1.9 along Z, 0.6 wide | body under a sheet, in a row with others. Once in a night it is not where it was |
| PaintingTurns | middle on the wall, 1.0 x 1.3, +Z into the room | an old portrait between others (hang it 1.9 up). Turns when nobody looks |
| WallHands | wall at the floor, 1.5 x 1.7, +Z into the room | hole in the wall behind nailed boards; hands come through it. At least 1.6 m to where one must walk |
| ShadowPane | wall at the floor, 1.2 x 2.4, +Z into the room | frosted glass door with weak light behind it; a shadow passes. End of a corridor, offices, below |
| DoorPlanks | floor at a shut double door, 2.7 wide, +Z into the room | five nailed planks and a prop; struck three times from outside, a suitcase tips over. For the great north door (0, 0, 10.7, 180) in or beside the barricade |
| DoorAjar | wall at the floor, 1.2 x 2.5, +Z into the room | dark door that stands ajar (goes nowhere). Closes by itself |
| ChairRocks, HorseRocks | floor, 0.8 x 0.9 | rocking chair, rocking horse: nursery, bedroom. Rocks by itself, stops when one comes |
| ChairTurns | floor | leather desk chair; stands a little differently when one looks again: Oval Office, offices |
| SheetedMoves, SheetStanding | floor | chair under a dust sheet; a shape as high as a person under a sheet. They have turned when one comes back: Centre Hall, landing window |
| CoatsSwing | floor, 1.83 along X | rail of coats; three or more within 10 m swing one after the other: cloakroom |

# What the White House is furnished with
Made by whprops. Surfaces: `k.Surface("Name")`, UVs in metres. Props: `k.Prop("Name", pos, yaw)`. Origin: bottom centre, front +Z, unless a line says otherwise.
Make again: `Tools/maps/whitehouse/*.py`, then `python3 -I Tools/u.py method Hardscope.EditorTools.WhiteHouseProps.Build`; pictures of everything: `...WhiteHouseProps.Sheets -- -hsOut <dir> [-hsOnly regex]`.

## Surfaces
| Name | For |
|---|---|
| MarbleChecker | Entrance Hall, Cross Hall: black and white slabs of 60 cm. Turn the UVs by 45 degrees for a net of diamonds |
| MarbleWhite, MarbleBlack | columns, chimney pieces, skirting, stairs |
| WhiteStone, WhiteStoneSoot | the house from outside; Soot above windows and doors in 1814 (streaks go up) |
| WhitePaint, CreamPaint, YellowPaint | panelling, doors, mouldings, ceilings; plain walls (West Wing cream, Yellow Oval Room yellow) |
| SilkRed, SilkBlue, SilkGreen, SilkGold | wall covering of the Red, Blue and Green Room, gold for the Yellow Oval Room. SilkBlueGold: chairs, curtains |
| WallpaperBedroom, WallpaperNursery | upstairs |
| Parquet | East Room, state rooms, Oval Office |
| MahoganyFlame, Mahogany, WalnutDark | doors, table tops; frames and legs; darker panelling |
| CarpetRed | runners, stairs, the cinema |
| VelvetRed, VelvetBlue, VelvetGreen, VelvetGold | curtains, seats |
| LinenWhite, LinenGrey | table cloths, dust sheets; office chairs, partitions |
| LeatherOxblood, LeatherBlack | desk tops, office sofas |
| GoldLeaf, Brass, Bronze, Silver, Iron, SteelGrey | frames, fittings, statues, lockers |
| Brick1814 | tunnel and vault, black with soot |
| BunkerConcrete, BunkerPaint | bunker, situation, tunnel: bare; pale green paint, blistered |
| Snow, SnowGrass, FrozenSoil, Ash | lawn; trodden edges; flower beds; 1814 and the vault |
| **Ruined**, same metres as the whole ones | |
| PlasterLath, PlasterBrick, CeilingRuin, WhitePaintRuin | walls burst to lath or brick, ceilings, panelling and doors |
| SilkRedTorn, SilkBlueTorn, SilkGreenTorn, SilkGoldTorn, WallpaperBedroomTorn | wall covering in rags, lath behind |
| MarbleCheckerRuin, MarbleWhiteDirty, ParquetRuin, CarpetRedFilthy, CarpetGreyFilthy, RubbleFloor | floors: cracked, wet, burnt, under rubble |
| WhiteStoneHit, WoodBurnt, PlasterGrey, BrickBare, LathWood, PlankRaw, LinenBlood, OakOld, BarkWood, BarrelRust, Fur | the front after the siege; what broken things are made of |
Plain colours, glass and glowing things are in `Materials/M_*.mat` (list: Tools/maps/whitehouse/palette.json).

## Props
Size: width (X) x height x depth (Z) in metres. Tris: LOD0, larger ones have three levels. Colliders are on the prefab unless it hangs or lies flat. Also yours through `Borrow = Blackridge`: Bookshelf, BookRow, FilingCabinet, Piano, LongcaseClock, DeadTreeA-C, Lantern and so on.

### Halls and state rooms
| P_ | Size | Tris | Use |
|---|---|---|---|
| FireplaceRed | 2.05 x 1.35 x 0.86 | 4784 | Red Room. wall: origin on the wall at the floor, opening 1.2 x 1.0; hearth marker = the same spot |
| FireplaceGreen | 2.05 x 1.35 x 0.86 | 5452 | Green Room |
| FireplaceBlue | 2.05 x 1.35 x 0.86 | 5508 | Blue Room |
| FireplaceGold | 2.05 x 1.35 x 0.86 | 5508 | State Dining Room, black marble |
| ChandelierState | 1.49 x 2.13 x 1.49 | 11642 | 18 candles, glass. hangs: origin at the ceiling. Bulbs: M_GlowBulb, own slot |
| ChandelierStateDark | 1.49 x 2.13 x 1.49 | 11642 | the same, out |
| ChandelierSmall | 0.77 x 1.32 x 0.77 | 7376 | upstairs, Red and Green Room |
| ChandelierCrashed | 2.54 x 1.43 x 2.98 | 19810 | East Room: the third one, on the floor |
| ChandelierShades | 1.03 x 1.10 x 1.12 | 9000 | Oval Office, bedrooms (free model, shades) |
| LanternHall | 0.79 x 1.20 x 0.79 | 5000 | Cross Hall, corridor |
| LanternPortico | 0.60 x 1.60 x 0.60 | 2388 | North door, South Portico. hangs: origin at the ceiling |
| SconceState | 0.40 x 0.41 x 0.23 | 1323 | origin = its middle on the wall, about 2.0 m up |
| TrapChandelier | 1.70 x 2.43 x 1.70 | 11642 | Resources/Zm: the falling one of the ball room, loaded by ZmTrap |
| CandelabraFloor | 0.54 x 1.80 x 0.60 | 2671 | beside doors, piano |
| CandelabraTable | 0.37 x 0.59 x 0.35 | 2098 | tables, mantels |
| CandleSingle | 0.09 x 0.34 x 0.09 | 1000 | small |
| CandleThree | 0.25 x 0.38 x 0.09 | 2199 | small |
| CandleSeven | 0.41 x 0.84 x 0.37 | 6000 | tables |
| CurtainRed | 2.24 x 4.12 x 0.24 | 6942 | window 1.4 wide, floor to 4.05 m. wall: origin on the wall at the floor |
| CurtainBlue | 2.24 x 4.42 x 0.24 | 6942 | Blue Room, 4.35 high |
| CurtainGreen | 2.24 x 4.12 x 0.24 | 6942 | Green Room |
| CurtainGold | 2.24 x 4.12 x 0.24 | 6942 | State Dining Room, East Room, Yellow Oval Room |
| CurtainLow | 2.24 x 3.52 x 0.24 | 5436 | wings, 3.45 high, plain |
| CurtainLowBlue | 2.24 x 3.52 x 0.24 | 6942 | Oval Office, Cabinet Room |
| DadoPanel | 1.20 x 0.95 x 0.04 | 106 | 1.2 m of white panelling, 0.95 high. wall: origin on the wall at the floor |
| WallFrameTall | 1.32 x 3.12 x 0.03 | 192 | gilt frame on silk, 1.12 x 3.0; origin = lower edge on the wall, put it at 1.1 m |
| RunnerRed | 2.00 x 0.01 x 4.00 | 30 | 4 m along Z, 2 m wide |
| RunnerRedEnd | 2.00 x 0.01 x 1.17 | 710 | 1 m, fringe towards +Z |
| CarpetOval | 6.42 x 0.01 x 5.22 | 216 | Oval Office, 6.4 x 5.2, eagle upright seen from the +Z side |
| CarpetState | 6.02 x 0.01 x 4.01 | 12 | 6 x 4 m |
| Pedestal | 0.36 x 1.12 x 0.36 | 452 | for busts and vases, top at 1.12 |
| RopeStand | 1.66 x 0.98 x 0.32 | 660 | rope reaches 1.5 m to -X, to the next post |
| BannerStand | 0.62 x 2.62 x 0.34 | 2034 | our flag, both sides of the desk |
| DoorLeafMahogany | 1.00 x 2.60 x 0.21 | 1148 | 1.0 x 2.6, knob at +X |
| DoorLeafWhite | 1.00 x 2.60 x 0.21 | 1112 | French window 1.0 x 2.6 |
| DoorLeafSteel | 1.15 x 2.40 x 0.23 | 2964 | bunker, 1.1 x 2.4 |
| CapitalIonic | 0.94 x 0.45 x 0.94 | 6740 | for shafts of 0.32 m radius |

### Seats, tables, cupboards
| P_ | Size | Tris | Use |
|---|---|---|---|
| SofaCream | 1.95 x 0.99 x 0.82 | 4000 | sofa of the state rooms |
| SofaRed | 1.95 x 0.99 x 0.82 | 4000 | sofa of the state rooms |
| SofaBlue | 1.95 x 0.99 x 0.82 | 4000 | sofa of the state rooms |
| SofaGreen | 1.95 x 0.99 x 0.82 | 4000 | sofa of the state rooms |
| ArmchairCream | 0.84 x 1.05 x 0.75 | 3600 | goes with the sofa |
| ArmchairRed | 0.84 x 1.05 x 0.75 | 3600 | goes with the sofa |
| ArmchairBlue | 0.84 x 1.05 x 0.75 | 3600 | goes with the sofa |
| ArmchairGreen | 0.84 x 1.05 x 0.75 | 3600 | goes with the sofa |
| ChairGreen | 0.67 x 1.06 x 0.67 | 2999 | arm chair with a high back |
| ChairRed | 0.67 x 1.06 x 0.67 | 2999 | the same, red |
| ChairBlue | 0.67 x 1.06 x 0.67 | 2999 | the same, blue |
| ChairGala | 0.41 x 0.95 x 0.48 | 1008 | gilt ball room chair, gala table |
| ChairGalaFallen | 0.82 x 0.58 x 0.97 | 1008 | the same, lying |
| ChairLeather | 0.44 x 0.98 x 0.58 | 2999 | Cabinet Room, pantry |
| SofaLeather | 1.95 x 0.77 x 0.88 | 2728 | West Wing |
| Ottoman | 0.80 x 0.56 x 0.56 | 1400 |  |
| TableRound | 1.20 x 0.86 x 1.20 | 2400 | side table, for lamps and vases |
| ConsoleCarved | 1.50 x 0.92 x 0.57 | 4500 | against walls, below mirrors |
| Commode | 1.04 x 1.05 x 0.50 | 2599 |  |
| CabinetCarved | 1.67 x 2.30 x 1.09 | 5000 | Red Room, upstairs |
| CabinetGlass | 2.04 x 2.25 x 0.67 | 8000 | china, pantry |
| SheetedSofa | 2.24 x 0.93 x 1.19 | 2992 | under a dust sheet, upstairs |
| SheetedChair | 1.04 x 1.05 x 1.06 | 2992 | the same |
| SheetedTable | 1.84 x 1.08 x 1.14 | 2992 | the same |

### The gala
| P_ | Size | Tris | Use |
|---|---|---|---|
| GalaTable | 2.45 x 1.38 x 1.66 | 11881 | middle piece 2.4 m along X, eight places; put them in a row |
| GalaTableEnd | 1.81 x 0.96 x 1.66 | 5887 | round end, straight side at x = +0.5: turn it by 180 for the other end |
| GalaTableWreck | 2.50 x 0.81 x 1.66 | 6692 | middle piece, broken down at one end |
| ServingTrolley | 1.05 x 1.05 x 0.50 | 3008 | pantry, dining |
| Cloche | 0.38 x 0.23 x 0.38 | 434 | silver dish cover |
| PlateStacks | 0.77 x 0.16 x 0.42 | 7524 | shelf, pantry |
| Bottles | 0.51 x 0.32 x 0.17 | 2268 | nine, on shelves |
| RangeStove | 1.66 x 1.50 x 0.79 | 2056 | pantry. wall: origin on the wall at the floor |
| PianoGrand | 1.55 x 1.66 x 2.64 | 13827 | concert grand, lid up, keys to +Z |
| Cello | 1.56 x 0.34 x 0.66 | 2066 | on its side, no collider |
| Violin | 0.73 x 0.08 x 0.26 | 2034 | with bow, no collider |
| PlatterRoast | 0.64 x 0.15 x 0.36 | 2380 | gala table, no collider |
| PlatterFruit | 0.64 x 0.19 x 0.36 | 3752 | gala table, no collider |
| CoatHeapA | 1.25 x 0.27 x 0.96 | 2832 | on the floor, no collider |
| CoatHeapB | 1.31 x 0.25 x 1.21 | 1888 | on the floor, no collider |
| HatTop | 0.29 x 0.15 x 0.33 | 540 | lost |
| Harp | 0.52 x 1.72 x 0.98 | 5499 | East Room |
| Gramophone | 0.49 x 0.78 x 0.51 | 3599 | Yellow Oval Room, bedroom |

### Works of art, small things
| P_ | Size | Tris | Use |
|---|---|---|---|
| BustMarble | 0.33 x 0.60 x 0.33 | 5999 | on Pedestal; nobody real |
| BustHorse | 0.28 x 0.55 x 0.44 | 4000 |  |
| HorseRearing | 0.34 x 0.46 x 0.23 | 4999 | mantels, desks |
| StatueReader | 1.49 x 1.75 x 1.57 | 9000 | 1.75 m, halls, garden |
| StatueTorso | 0.96 x 2.20 x 1.15 | 7000 | 2.2 m with its plinth, garden |
| MirrorTall | 1.24 x 1.90 x 0.07 | 4999 | over mantels and consoles; origin: lower edge |
| VaseBlue | 0.36 x 0.62 x 0.36 | 2200 |  |
| VaseBrass | 0.24 x 0.74 x 0.24 | 2399 |  |
| UrnBronze | 0.23 x 0.56 x 0.23 | 2000 |  |
| MantelClock | 0.44 x 0.21 x 0.16 | 3000 | mantels |
| OilLamp | 0.26 x 0.56 x 0.26 | 2600 | bedside |
| PlantPot | 0.79 x 0.95 x 0.74 | 7000 |  |
| Telephone | 0.42 x 0.19 x 0.23 | 3184 | offices |

### Upstairs
| P_ | Size | Tris | Use |
|---|---|---|---|
| BedFourPoster | 2.13 x 2.58 x 2.44 | 10150 | head at the wall (origin side), 2.13 x 2.43 |
| BedCarved | 1.57 x 1.62 x 2.15 | 6500 | second bedroom |
| DayBed | 1.95 x 1.11 x 0.85 | 2699 |  |
| RockingChair | 0.73 x 1.02 x 0.85 | 4200 | nursery |
| RockingHorse | 1.05 x 0.60 x 0.47 | 4000 | nursery |
| TeddyBear | 0.38 x 0.20 x 0.27 | 1999 | nursery |
| ToyTrain | 0.52 x 0.13 x 0.08 | 2999 | nursery |
| DollsHouse | 1.52 x 1.07 x 0.56 | 3824 | the house as a toy, one window lit. wall: origin on the wall at the floor |
| Cot | 1.38 x 1.73 x 0.84 | 2532 | nursery, with net |
| ScreenFolding | 1.60 x 1.70 x 0.42 | 732 | dressing room |
| TrunkOld | 1.06 x 0.60 x 0.53 | 1020 |  |
| DressingTable | 1.15 x 1.43 x 0.49 | 2306 | with mirror. wall: origin on the wall at the floor |

### West Wing
| P_ | Size | Tris | Use |
|---|---|---|---|
| TableCabinet | 5.20 x 0.76 x 1.60 | 1364 | 5.2 x 1.6 |
| ChairExecutive | 0.67 x 1.18 x 0.66 | 1380 |  |
| ChairOffice | 0.67 x 0.98 x 0.65 | 1380 |  |
| MonitorOff | 0.56 x 0.51 x 0.18 | 178 | on desks |
| MonitorOn | 0.56 x 0.51 x 0.18 | 178 | shows the list of the night shift |
| MonitorNoise | 0.56 x 0.51 x 0.18 | 178 |  |
| DeskSet | 0.75 x 0.10 x 0.52 | 3044 | keyboard, papers, mug: on a desk |
| Lectern | 0.72 x 1.38 x 0.53 | 1030 | Press Room, seal to +Z |
| Microphone | 0.15 x 0.34 x 0.15 | 1800 |  |
| TvCamera | 1.15 x 1.60 x 1.38 | 1468 | Press Room, lens to +Z |
| StudioLight | 0.73 x 2.20 x 0.84 | 782 | Press Room |
| ChairPress | 0.56 x 0.95 x 0.51 | 556 | Press Room, rows 0.56 apart |
| Blinds | 1.38 x 2.23 x 0.05 | 384 | window 1.4 wide; origin: top middle |
| Typewriter | 0.37 x 0.21 x 0.40 | 3499 |  |
| CoatStand | 0.53 x 1.90 x 0.53 | 5000 |  |
| ShieldGuard | 0.57 x 0.97 x 0.13 | 1259 | last stand; origin: lower edge |
| HelmetGuard | 0.27 x 0.29 x 0.29 | 1352 | no collider |
| VestGuard | 0.58 x 0.14 x 0.67 | 1194 | lies flat, no collider |
| GuardSpill | 0.94 x 0.04 x 0.78 | 3328 | casings, magazines, radio, no collider |

### Below
| P_ | Size | Tris | Use |
|---|---|---|---|
| TableSituation | 5.60 x 0.76 x 1.50 | 1364 | 5.6 x 1.5 |
| ScreensWall | 4.62 x 2.42 x 0.36 | 1304 | 4.6 wide, six screens. wall: origin on the wall at the floor |
| MapBoard | 3.10 x 1.90 x 0.07 | 86 | 3.0 x 1.8, glows; the marker wallmap is its middle. origin = its middle on the wall |
| BunkSteel | 2.00 x 1.81 x 0.87 | 6768 | 2.0 along X |
| GeneratorBunker | 3.43 x 1.91 x 1.11 | 5420 | 3.4 long, panel to +Z: at the power switch |
| ServerRack | 0.60 x 2.00 x 0.97 | 4332 |  |
| HazmatRail | 2.18 x 2.10 x 0.36 | 4488 | three yellow suits, masks. wall: origin on the wall at the floor |
| LockerRow | 2.71 x 1.95 x 0.83 | 2340 |  |
| DeconShower | 1.96 x 2.43 x 1.20 | 1798 | arch to walk through along Z, 1.7 wide inside |
| BlastLeafL | 1.32 x 2.50 x 0.37 | 2336 | left leaf seen from the front: put it at x = +0.65, its bolts look to the middle; the pair fills 2.6 x 2.5 |
| BlastLeafR | 1.32 x 2.50 x 0.37 | 2336 | the other one, at x = -0.65 |
| AlarmLampRed | 0.18 x 0.18 x 0.17 | 460 | origin = its middle on the wall |
| PipeManifold | 2.09 x 2.20 x 0.37 | 3608 | wall: origin on the wall at the floor |
| TubeCaged | 1.30 x 0.14 x 0.16 | 678 | 1.3 m along X. hangs: origin at the ceiling |

### East Wing
| P_ | Size | Tris | Use |
|---|---|---|---|
| CoatRailFull | 1.83 x 1.70 x 0.64 | 7342 | 1.83 wide, thirteen coats |
| CoatRailHalf | 1.83 x 1.70 x 0.63 | 3464 | six coats |
| CloakCounter | 2.50 x 1.11 x 0.68 | 592 | 2.5 wide |
| CinemaSeat | 0.86 x 1.00 x 0.60 | 2400 | rows 0.80 apart |
| CinemaScreen | 5.04 x 3.14 x 0.54 | 5620 | 5.0 wide, screen glows. wall: origin on the wall at the floor |
| FilmProjector | 0.22 x 0.46 x 0.46 | 2000 | on a table at the back |

### Outside
| P_ | Size | Tris | Use |
|---|---|---|---|
| Fountain | 7.48 x 3.34 x 7.48 | 9174 | 7.5 m across; sixteen boxes around it, one can climb in |
| HedgeStraight | 2.10 x 1.14 x 0.86 | 358 | 2 m along X, 1.14 high |
| HedgeLow | 2.10 x 0.52 x 0.57 | 310 | 2 m, knee high, beds |
| HedgeBall | 1.08 x 1.20 x 1.09 | 566 |  |
| TopiaryCone | 0.95 x 2.40 x 0.91 | 2094 | in a white tub, 2.4 m |
| BenchGarden | 1.55 x 1.02 x 0.58 | 1680 |  |
| RoseBush | 0.64 x 0.91 x 0.69 | 1041 | beds, no collider |
| UrnStone | 0.74 x 1.74 x 0.74 | 1596 | 1.74 with twigs |
| SnowDriftA | 2.81 x 0.38 x 1.40 | 616 | no collider |
| SnowDriftB | 4.75 x 0.66 x 2.16 | 616 | no collider |
| SnowDriftWall | 3.00 x 0.41 x 0.65 | 304 | against walls |
| GardenLamp | 0.53 x 2.95 x 0.38 | 854 | 2.95 m, M_GlowBulb |
| Snowman | 1.72 x 1.83 x 0.93 | 2200 |  |
| XmasTree | 5.01 x 7.20 x 3.53 | 10828 | 7.2 m |
| XmasTreeLights | 4.64 x 5.65 x 4.47 | 6388 | 200 bulbs, same place as XmasTree |
| Wreath | 0.73 x 0.87 x 0.25 | 2264 | doors. origin = its middle on the wall |
| GarlandRail | 2.15 x 0.32 x 0.24 | 1828 | 2 m with lights, over doors and mantels |
| HeliCrash | 10.77 x 4.91 x 8.89 | 14999 | South Lawn: put it 0.28 m into the ground, nose to one side of X |
| HeliBlade | 0.43 x 0.96 x 6.59 | 44 | the torn blade, 6.6 m along Z, stick it into the snow |

### Ruin: openings, what came down
| P_ | Size | Tris | Use |
|---|---|---|---|
| ShellHoleBed | 3.13 x 3.38 x 2.13 | 14336 | the thickness of the wall in the hole upstairs: origin in the middle of hole and wall, +Z outside; placed by .Breach, which cuts the wall to its skin.json |
| ShellHoleDining | 3.00 x 3.38 x 2.30 | 15082 | the same over the Rose Garden |
| BrickHeap | 3.13 x 0.71 x 1.40 | 5872 | what came down, against a wall behind it (origin on the wall, at the floor) |
| WindowJagged | 1.50 x 2.80 x 0.31 | 1668 | origin: sill, middle of the wall; no collider |
| WindowEmpty | 1.50 x 2.80 x 0.26 | 548 | the same, frame only |
| BoardsWindow | 2.15 x 2.29 x 0.07 | 828 | planks over 1.6 x 2.2. origin = its middle on the wall |
| DoorSplintered | 1.00 x 2.60 x 0.18 | 1174 | in its frame, like DoorLeafMahogany |
| DoorFallen | 1.60 x 0.21 x 2.76 | 1606 | lies |
| CeilingHole | 2.89 x 0.44 x 2.26 | 1946 | hangs: origin at the ceiling; no collider |
| CeilingFallen | 2.91 x 1.19 x 3.00 | 1868 | slab and beams on a heap |
| BeamsFallen | 2.88 x 0.66 x 1.77 | 540 | charred joists |
| CablesHanging | 1.05 x 1.40 x 0.78 | 1716 | hangs: origin at the ceiling |
| PipesTorn | 2.40 x 0.96 x 0.30 | 367 | hangs: origin at the ceiling |
| RubbleS | 0.90 x 0.29 x 0.97 | 852 |  |
| RubbleM | 2.17 x 0.65 x 1.89 | 1500 |  |
| RubbleL | 3.57 x 1.24 x 3.73 | 2292 | with beams |
| PlasterSlabs | 1.50 x 0.10 x 2.12 | 628 | no collider |
| GlassShards | 1.64 x 0.04 x 1.47 | 768 | no collider |
| SnowFloorA | 2.52 x 0.33 x 1.85 | 840 | back edge at the wall under a window, reaches to +Z; no collider |
| SnowFloorB | 3.99 x 0.48 x 3.43 | 840 | the same, larger |

### Ruin: people were here
| P_ | Size | Tris | Use |
|---|---|---|---|
| BarricadeA | 2.77 x 1.97 x 1.54 | 4974 | furniture piled up, front +Z |
| BarricadeB | 3.09 x 2.40 x 1.68 | 4974 |  |
| SandbagWall | 1.96 x 1.06 x 0.59 | 3864 |  |
| SandbagEnd | 1.89 x 0.61 x 0.59 | 1596 | slopes down to -X |
| SandbagHeap | 1.67 x 0.44 x 1.28 | 1316 |  |
| BarbedWire | 2.07 x 0.77 x 0.78 | 1690 | along X |
| FloodStand | 1.41 x 1.97 x 0.95 | 844 | lamp: M_GlowBulb, towards +Z |
| FireBarrel | 0.60 x 1.12 x 0.60 | 1152 | fire at y 0.95, coals M_GlowEmber |
| CampBed | 1.96 x 0.55 x 0.71 | 2040 | along X |
| StretcherBlood | 2.20 x 0.17 x 0.58 | 1816 | along X |
| TriageTable | 1.80 x 0.95 x 0.83 | 2936 |  |
| MedicalWaste | 1.16 x 0.06 x 1.15 | 1354 | no collider |
| BodyBag | 1.95 x 0.22 x 0.73 | 1682 | along X, no collider |
| SuitcaseOpen | 1.11 x 0.25 x 1.27 | 4320 |  |
| SuitcaseShut | 0.95 x 0.51 x 0.98 | 1012 | two |
| ClothesPile | 1.29 x 0.23 x 1.06 | 4716 | no collider |
| CoatHeap | 1.36 x 0.37 x 1.21 | 4142 | no collider |
| ShoesPile | 1.19 x 0.18 x 0.96 | 2975 | no collider |
| PapersScatter | 1.91 x 0.09 x 1.66 | 452 | no collider |
| TinsScatter | 1.12 x 0.12 x 0.88 | 1740 | no collider |
| CandlesFloor | 0.31 x 0.20 x 0.41 | 1484 | no collider |
| WaterCans | 1.13 x 0.47 x 0.55 | 810 |  |
| OakBarrel | 0.60 x 0.90 x 0.62 | 1232 |  |
| ChainShackle | 0.16 x 1.07 x 0.07 | 2230 | origin = its middle on the wall |
| FilmReels | 0.72 x 0.11 x 0.56 | 1050 | no collider |
| GunCage | 1.60 x 0.80 x 0.42 | 524 | Resources/Zm, child Door |
| AmmoLocker | 1.10 x 1.70 x 0.51 | 4510 | Resources/Zm |
| GunStand | 1.73 x 2.06 x 0.44 | 1452 | Resources/Zm, lawn |

### Ruin: under sheets, upstairs, floors and walls (upstairs.py, the dead: covered.py)
| P_ | Size | Tris | Use |
|---|---|---|---|
| SheetedStanding | 1.85 x 1.76 x 1.35 | 5029 | a dust sheet over somebody who stands; front +Z |
| SheetedBowed | 1.54 x 1.53 x 1.53 | 3900 | the same, head bowed |
| SheetedSeated | 1.71 x 1.27 x 1.70 | 3899 | an arm chair under a sheet, and something in it |
| SheetedMirror | 1.45 x 1.92 x 1.03 | 3899 | tall mirror under a sheet |
| BodySheetA | 1.38 x 0.30 x 2.00 | 5522 | a man under a frozen sheet, one arm outside, soles to +Z, head to -Z; 1.3 x 2.0 |
| BodySheetB | 1.25 x 0.37 x 2.19 | 5172 | the same, hands on the belly, one knee up, bare feet |
| BodySheetRow | 3.67 x 0.37 x 2.22 | 11614 | three side by side, 3.7 wide |
| SheetThrown | 1.74 x 0.16 x 1.92 | 3000 | a sheet pushed back, nobody in it; no collider |
| SheetRope | 0.53 x 3.17 x 1.99 | 1692 | sheets knotted round a bed post, over the sill, down outside. Origin: floor at the wall below the middle of the window; no collider |
| BookcaseHall | 2.30 x 2.77 x 0.47 | 3388 | white, two bays of books. wall: origin on the wall at the floor |
| BookcaseSpilled | 2.42 x 2.85 x 1.38 | 4672 | the same, one shelf down, books before it |
| RunnerRucked | 2.06 x 0.18 x 3.19 | 4720 | 4 m of RunnerRed pushed into folds, lies in its place; no collider |
| BanisterPiece | 1.90 x 0.14 x 0.90 | 792 | 1.7 m of the hand rail, along X; no collider |
| TeaForSix | 1.02 x 0.20 x 0.78 | 5066 | on TableRound; origin: the table top; no collider |
| TeaFloor | 0.80 x 0.11 x 0.82 | 956 | what fell from that table; no collider |
| DressForm | 0.52 x 1.69 x 0.60 | 1278 | dressing room |
| DressFormGown | 1.12 x 1.69 x 1.24 | 3554 | with the red gown |
| DressFormWhite | 1.12 x 1.69 x 1.26 | 3554 | with the white gown |
| ToyBlocks | 0.69 x 0.39 x 0.34 | 1808 | nursery; no collider |
| BedSnow | 2.82 x 2.54 x 2.90 | 3644 | on BedFourPoster, same origin; no collider |
| CanopyTorn | 1.85 x 1.03 x 2.25 | 2688 | rags of the canopy of BedFourPoster, same origin; no collider |
| Icicles | 1.51 x 0.39 x 0.08 | 1318 | 1.5 m; origin: the edge they hang from; no collider |
| LeavesDrift | 1.96 x 0.12 x 0.76 | 1280 | thickest at the back, against a wall; no collider |
| FloorTorn | 1.80 x 0.08 x 1.34 | 3232 | boards torn out, joists below; lies on the floor, nothing to fall into; no collider |
| LathPatchA | 1.93 x 1.17 x 0.03 | 1616 | plaster off the wall down to the laths; origin = its middle on the wall; no collider |
| LathPatchB | 1.04 x 1.73 x 0.03 | 2246 | the same, tall; no collider |
| LathPatchC | 0.73 x 0.51 x 0.03 | 776 | the same, small; no collider |
| FlareLit | 0.35 x 0.04 x 0.05 | 282 | burns red; bring a lamp; no collider |
| FlaresSpent | 1.72 x 0.03 x 0.28 | 2964 | nineteen burnt out, 1.7 m along X; no collider |
| FieldGlasses | 0.21 x 0.06 x 0.21 | 770 | balcony; no collider |

### Ruin: the dead
| P_ | Size | Tris | Use |
|---|---|---|---|
| BodyGuestMan | 2.02 x 0.27 x 1.11 | 5200 | black tie, on his back, head to +X. No collider, like all bodies |
| BodyGuestWoman | 1.78 x 0.37 x 1.03 | 5998 | red gown, on her side, head to +X |
| BodyGuard | 2.06 x 0.35 x 0.98 | 5200 | dark suit, on his face, head to +X |
| BodyGuestManB | 2.15 x 0.33 x 1.27 | 5200 | musician, on his face, a knee drawn up |
| BodyGuestWomanB | 1.76 x 0.41 x 1.25 | 5999 | green gown, on her back |
| BodyGuardB | 1.89 x 0.34 x 1.47 | 5199 | dark suit, on his back |
| BodySeatedB | 0.85 x 0.86 x 1.14 | 5198 | ivory dinner jacket, sunk to his left |
| BodySeatedC | 0.92 x 0.72 x 1.16 | 5199 | secretary, legs to one side |
| BodySeated | 0.66 x 0.89 x 1.20 | 5199 | waiter, slid down a wall: back edge at the wall, legs to +Z |
| BodyChairA | 0.63 x 1.43 x 0.91 | 5200 | clerk, sits in ChairExecutive, chin on the chest: origin and front of the chair |
| BodyChairB | 0.55 x 0.99 x 0.94 | 5200 | secretary, fallen forward from the same chair onto a table 0.76 high |
| ArmUnder | 0.17 x 0.15 x 0.56 | 1046 | only an arm, palm down: origin where it comes out from under something, hand to +Z |
| BodySeatA | 0.70 x 1.36 x 1.09 | 5488 | sits in CinemaSeat under a blanket, head fallen to the side: origin and front of the seat |
| BodySeatB | 0.70 x 1.47 x 0.86 | 5789 | the same seat, head hanging forward |
| BodySeatC | 0.68 x 1.51 x 0.87 | 5000 | the same seat, no blanket: black tie, head to the side |
| BodySeatD | 0.65 x 1.41 x 1.09 | 5760 | the same, green gown, head forward |
| BodyKneelingFrozen | 0.79 x 1.06 x 0.88 | 6130 | on the knees in the snow, arm round a suitcase, snow on back and head; front +Z |

### Ruin: fine things broken
| P_ | Size | Tris | Use |
|---|---|---|---|
| ChairGalaBroken | 1.08 x 0.47 x 0.96 | 1842 | seat on its side, back torn off |
| SofaTorn | 2.08 x 1.09 x 1.48 | 9026 | red sofa, seat burst open, three claws, one leg gone; front +Z |
| GalaTableHalf | 1.91 x 0.79 x 2.07 | 7201 | stands at the +X end, broken edge on the floor at -X |
| PaintingSlashed1 | 1.17 x 1.40 x 0.09 | 2752 | the general, four claws. origin = its middle on the wall |
| PaintingSlashed2 | 1.05 x 1.23 x 0.08 | 3524 | the bride, face cut out. origin = its middle on the wall |
| PaintingSlashed3 | 1.79 x 1.39 x 0.18 | 2070 | river, hangs askew, frame apart. origin = its middle on the wall |
| PaintingFallen | 1.59 x 0.14 x 1.72 | 2654 | lies face up, head of the picture to -Z; no collider |
| BustHeadless | 0.33 x 0.41 x 0.29 | 2539 | on Pedestal, or lying |
| BustHead | 0.56 x 0.26 x 0.67 | 2687 | its head on the cheek, chips; no collider |
| PianoWreck | 2.08 x 1.06 x 3.57 | 12077 | down on its right front corner, lid slid to the floor at -X, keys to +Z |
| CabinetSmashed | 2.11 x 2.25 x 1.52 | 11147 | glass in teeth, a door open, china on the floor in front. Origin in the middle of the case like CabinetGlass: stand it 0.35 m off the wall |
| DresserLooted | 1.61 x 1.30 x 1.58 | 6384 | drawers torn out, linen; back at the wall |
| CurtainFallen | 2.00 x 3.35 x 1.70 | 8606 | gold, over a sill of 0.8 m and 1.2 m into the room, gilt pelmet hangs by one end; no collider. wall: origin on the wall at the floor |

### Pictures and signs
Origin = middle, on the wall. All people are invented. The big one of the Cross Hall is Quest_Portrait.
| P_ | Size |
|---|---|
| PaintingBride | 1.08 x 1.28 |
| PaintingBurning | 2.06 x 1.50 |
| PaintingCaptain | 0.98 x 1.18 |
| PaintingDoctor | 0.86 x 1.04 |
| PaintingEnvoy | 1.12 x 1.36 |
| PaintingFalls | 1.56 x 1.16 |
| PaintingGeneral | 1.22 x 1.46 |
| PaintingGoverness | 0.76 x 0.91 |
| PaintingHarbour | 1.46 x 1.05 |
| PaintingJudge | 1.22 x 1.46 |
| PaintingMerchant | 0.98 x 1.18 |
| PaintingPoet | 0.86 x 1.03 |
| PaintingRiver | 1.76 x 1.29 |
| PaintingSenator | 1.08 x 1.28 |
| PaintingSinger | 1.08 x 1.28 |
| PaintingStill | 1.06 x 0.85 |
| PaintingStorm | 1.46 x 1.06 |
| PaintingWidow | 0.86 x 1.04 |
| PaintingWinter | 1.26 x 0.92 |
| NewspaperFramed1 | 0.49 x 0.65 |
| NewspaperFramed2 | 0.49 x 0.65 |
| NewspaperFramed3 | 0.49 x 0.65 |
| NewspaperFramed4 | 0.49 x 0.65 |

Brass plates 0.47 x 0.13, enamel 0.81 x 0.21: SignBunks, SignCabinetRoom, SignCloakRoom, SignDanger, SignDecontamination, SignExchange, SignExit, SignExitLeft, SignExitRight, SignGallery, SignGardenRoom, SignGeneratorRoom, SignNoEntry, SignOvalOffice, SignPower, SignPressRoom, SignResidence, SignShelter, SignSilence, SignSituation, SignStaffOnly, SignStateFloor, SignTheatre, SignTunnel.

### What one can read
P_Paper<Name>, origin = middle of the sheet, on the wall; about 0.35 x 0.38. Hung by zone with `Read("hall");` (BuildWhiteHouse.Papers.cs: places; words: Tools/maps/whitehouse/papers.json; check and pictures: `u.py method Hardscope.EditorTools.WhitePapers.Look -- -hsOut dir`). Balcony, BlueFloor, Bunker, Cabinet, Cloak, Ella, Exchange, Gate, HallGuard, HallPicture, Heat, Host, Lamps, Levers, Menu, Music, Nursery, Pantry, Pilot, Press, Rose, Theatre, Triage, Vault. Wall writings: `Materials/M_WallStory`, 2 x 2, and `M_WallCalls`, one picture.

### Things of the secret (Resources/Zm, loaded by name in Zombies/Quest; do not place them by hand)
| Prefab | Size | Tris | Children |
|---|---|---|---|
| Quest_Bowl | 0.26 x 0.07 x 0.26 | 1023 |  |
| Quest_Brazier | 0.78 x 1.01 x 0.77 | 5922 | Bowl |
| Quest_Clock | 0.65 x 2.38 x 0.40 | 4730 | Hour, Minute, Pendulum |
| Quest_Collar | 0.15 x 0.04 x 0.17 | 2022 |  |
| Quest_Cord | 0.03 x 0.32 x 0.12 | 536 |  |
| Quest_Desk | 1.84 x 0.78 x 0.90 | 2740 | Front, House, Slot1, Slot2, Slot3 |
| Quest_Eagle | 0.80 x 1.79 x 0.80 | 5154 | Eyes, Beak, WingL, WingR |
| Quest_EyePortrait1 | 1.24 x 1.49 x 0.07 | 132 | Canvas, EyeL, EyeR |
| Quest_EyePortrait2 | 1.16 x 1.41 x 0.05 | 108 | Canvas, EyeL, EyeR |
| Quest_EyePortrait3 | 1.16 x 1.41 x 0.04 | 100 | Canvas, EyeL, EyeR |
| Quest_EyePortrait4 | 1.24 x 1.49 x 0.07 | 132 | Canvas, EyeL, EyeR |
| Quest_EyePortrait5 | 1.16 x 1.41 x 0.05 | 108 | Canvas, EyeL, EyeR |
| Quest_EyePortrait6 | 1.06 x 1.24 x 0.07 | 202 | Door, EyeL, EyeR, Shelf |
| Quest_Feather | 0.07 x 0.30 x 0.03 | 638 |  |
| Quest_Kennel | 1.34 x 1.05 x 1.26 | 9028 | Mouth |
| Quest_Key | 0.29 x 0.02 x 0.08 | 1006 |  |
| Quest_Lantern | 0.14 x 0.34 x 0.12 | 2650 | Flame, Glass |
| Quest_Lever | 0.36 x 1.03 x 0.30 | 820 | Mover |
| Quest_MusicBox | 0.24 x 0.15 x 0.15 | 2144 | Lid, Crank, Dancer |
| Quest_Oathstone | 1.89 x 0.95 x 1.89 | 6652 | Rest, Ring |
| Quest_Phone | 0.38 x 0.18 x 0.23 | 2576 | Handset |
| Quest_Portrait | 2.25 x 2.90 x 0.12 | 4080 | Canvas |
| Quest_Standard | 0.95 x 2.88 x 0.24 | 3150 |  |
| Quest_Switchboard | 1.71 x 1.98 x 0.52 | 6552 | Socket0..11, Plate0..11, Lamp0..11 |
| Quest_Valve | 0.42 x 0.99 x 0.52 | 1943 | Wheel, Spout |
| Quest_Watch | 0.36 x 1.47 x 0.36 | 2480 | Dial, Hour, Minute |

## Decals
Atlases of 4 x 4 (first cell top left): `p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(i % 4 / 4f, 0.75f - i / 4 / 4f)` as in BuildBlackridge.Decals.cs.
- `Materials/M_Decals`: soot tongue, tongue, round, corner | blood hand, smear, pool, spray | ash heap, ash drift, wet boots, snow blown in | frost corner, corner, edge, star.
- `Materials/M_AshPrints` (white, tint it; for what only the lantern shows, texture T_AshPrints_BC): four hands | bare foot left, right, shoe left, right (toes up) | drag, smear, two small hands, scratches | arrow, circle, our eagle, key.
- `Materials/M_RuinDecals` (Tools/maps/whitehouse/ruin_decals.py): 0, 1 blood pools | 2, 3 drag trails, bottom to top, ends run out: let them overlap | 4 hand prints | 5 hand slid down | 6 spray, from the lower left | 7 burn mark | 8, 9 bullet rows | 10 group of shots | 11 claw marks | 12 water from the cornice (upper edge at the ceiling) | 13 dried puddle, ceilings | 14 leaves | 15 boot prints in blood. Sizes that look right: pools, trails, burn 1.2 to 2 m; hands 0.8 (4) and 0.6 (5); shots 1.4 to 1.8; claws 0.9 to 1.3; leaves 1.4; boots 1.3.
- `Materials/M_SnowBlood`, 2 x 2, only for snow (half transparent edges turn mauve there): 0 pool | 1 trail | 2 spray, from the lower left | 3 boot prints. `Stain` in Grounds.cs takes it by itself on the lawn.
- `Materials/M_Scrawls`: 0 to 3 tallies (17 days charcoal, 21 scratched light, 11 red with DAY 11, 20 chalk) | 4 arrow right | 5 cross | 6 DO NOT SLEEP HERE | 7 THEY HEAR THE CLOCKS | 8 NO MORE ROOM | 9 WATER BELOW, arrow down | 10 DEAD INSIDE | 11 WE WAITED | 12 QUIET | 13 STILL BURNING | 14 DO NOT OPEN | 15 9 LEFT. Black (0, 6, 12, 15) on light walls only; chalk and white (1, 3, 9, 10, 13) on silk, brick, concrete, dark doors; red (2, 4, 5, 7, 8, 14) anywhere but on red.
- Seal: `Materials/M_Seal`. Dials, screens, map: pictures.json.
