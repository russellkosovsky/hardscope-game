#!/bin/zsh
# Every prop OUTPOST adds, in one place. Usage: props.sh [name-regex]   (then PropBuilder.BuildAll in Unity)
cd ${0:A:h}/../../..; PY=$(python3 -I Tools/where.py python); G=$PWD/.swarm/gen; ONLY=${1:-.}; typeset -i n=0
p() { [[ $2 =~ $ONLY ]] || return 0; $PY Tools/assets/prop.py "$@" --dir Assets/Game/Maps/Outpost/Props 2>&1 | sed "s/^/  /" & (( ++n % 5 == 0 )) && wait; return 0 }
sk() { local u=$1; shift; p sketchfab:$u "$@" }; ph() { local u=$1; shift; p polyhaven:$u "$@" }
# earth walls, whole: skin and shapes are our own
if [[ Hesco =~ $ONLY ]]; then O=Assets/Game/Maps/Outpost; $PY Tools/maps/outpost/hesco_tex.py $O/Props/Hesco && /bin/mv -f $O/Props/Hesco/T_DetailFelt.png $O/Textures/; $S/tools/Blender.app/Contents/MacOS/Blender -b --factory-startup --disable-autoexec -P Tools/maps/outpost/hesco.py -- $O/Props | grep @@; fi
# bags (made by bags.py)
p $G/bags/Bags_Wall2.glb Bags_Wall2 --origin own --tris 11000 --tex 2048 --surface Sand --collider none
wait; for b in Bags_Wall2B:11000 Bags_Wall35:18000 Bags_Low2:8000 Bags_Row2:2000 Bags_Arc:13000 Bags_Pile:3600 Bags_One:330 Bags_Three:980 Bags_Thin2:4600 Bags_ThinLow2:2000; do p $G/bags/${b%:*}.glb ${b%:*} --tris ${b#*:} --share Bags_Wall2 --origin own --surface Sand --collider none; done
# vehicles
sk 5e4b7a1b18c04ac68fcd76036feebfc8 BTR --length 7.65 --tris 16000 --tex 2048 --surface Metal --collider none
sk 7ded7bb56ffc4f8c9a3ab68de876073e TruckBox --length 5.8 --tris 7000 --surface Metal --collider none
sk f953c51a5dbc4a15949f4dcc0905c4e8 TruckUral --length 7.4 --tris 9000 --tex 2048 --surface Metal --collider none
sk fbeafdb305114e4eb331d1b69d5fe094 AmbulanceOld --length 5.3 --tris 2600 --tex 2048 --surface Metal --collider none
p $G/scan/ihvan.glb VanRusty --origin sketchfab:1f23c05032164ab9b0c520ece4cf9a5a --length 5 --tris 10000 --tex 2048 --surface Metal --collider none
sk c25ccc5a116342218d02dd57607e3f71 CarBurnt --length 4.4 --tris 6500 --tex 2048 --surface Metal --collider none
sk bc5604e0a7b341909de1077d0b3bc176 PickupArmed --length 4.9 --tris 11500 --tex 2048 --surface Metal --collider none
sk c07a679eadb64c15b26cb063b8a736ae GeneratorTrailer --length 3.9 --surface Metal
sk 9addea6a4129438b83a1fc3ed4a784ec LightTower --height 4.4 --tris 9000 --surface Metal --collider none
# yard
sk b52246c9611a42a99a03b425535a0237 JerseyBarrier --size 3.05,1.05,0.62 --tris 1800 --tex 2048
sk 5ac257aee23e47e0a0f91a4e07a40692 FuelTanks --length 3.2 --tris 2600 --surface Metal
sk 8083b3d2134f4e98a34d891fa7915dcc PortaToilet --height 2.35 --surface Metal
sk 05cb0187751541f195d8b7cf3c4736ef GeneratorOld --height 1.35 --tris 7000 --surface Metal
sk a221c6525dc24dd89cf86a2967d65148 WaterTote --height 1.75 --tris 5000 --surface Metal
sk 573c8ad93e2d4e7cad73cb6cf0ca1476 Jerrycan --height 0.47 --tris 1200 --tex 512 --surface Metal
sk 1929673829054c2b8085d743e652acab TyreStack --height 1.0 --tris 4800 --surface Fabric
ph old_tyre TyreOld --tris 1500 --tex 512 --surface Fabric
p $G/scan/scrap.glb ScrapPile --origin sketchfab:c04d941a7ff344dd8ddec9a76b772c7e --length 2.6 --tris 14000 --surface Metal --collider convex
sk 4025af156efb4e999e44ae0ed6546a6a SatDish --height 2.2 --tris 2300 --surface Metal
sk 5f0844c0fc704fbea51b34c05c61ee08 AntennaMast --height 16 --tris 9000 --tex 512 --surface Metal --collider none
# crates and stores
sk 6a834e917e4f4194a29e9f66e6915d8a CrateAmmoOld --length 1.05 --tris 1200 --surface Wood
sk 320d935472354cc79590bc35ade9d855 CrateShells --length 0.95 --tris 1700 --surface Wood
sk 4c1ae64a96934083b0250752cac78595 CrateAmmoGreen --length 0.95 --tris 2200 --surface Wood
sk d3049e1b629b4af2a0cc62025cd7eee0 CrateMunition --length 1.15 --tris 3000 --surface Wood
sk aed8b83d10dc4e0bb99b7ac5a2ee6d0b CaseMissile --length 2.1 --tris 2200 --surface Metal
ph old_military_crate CrateMilitary --surface Wood; ph wooden_military_crate CrateMilitary2 --surface Wood; ph ammo_box AmmoCan --tris 1500 --tex 512 --surface Metal; ph old_military_compressor Compressor --surface Metal --tris 6000
ph wooden_crate_01 CrateWood1 --surface Wood --tris 2500; ph wooden_crate_02 CrateWood2 --surface Wood --tris 2500; ph plastic_crate_01 CratePlastic --surface Wood --tex 512 --tris 1500; ph cardboard_box_01 BoxCardboard --surface Wood --tex 512 --tris 800; ph metal_jerrycan_green JerrycanGreen --tex 512 --tris 1200 --surface Metal
# rooms
sk ea60847abaaf4662b5f7c75b44f3ce9d BunkBed --height 1.75 --tris 2400 --surface Metal
sk bd69f5a963714cb2b2c08ee098a03aab HospitalBed --length 2.25 --tris 8000 --surface Metal
sk 3facd48dff0945f7b96f95ad31c4beb5 IVStand --only CurtainDripper --height 1.9 --tris 1500 --tex 512 --surface Metal --collider none
sk 3facd48dff0945f7b96f95ad31c4beb5 MedCabinet --only MedicalCabinet --height 1.8 --tris 4000 --surface Metal
sk 847e08faf97d498da3697b95f7b2c37e RadioSet --length 0.45 --tris 3500 --surface Metal
sk 636b1ae89d9449b8bcd670adbb7eb173 FoldingChairs --length 2.2 --tris 5000 --surface Metal --collider none
sk 999f7b6bb4a44a6e933aeb59e68c38ef WhiteboardStand --height 1.85 --tris 700 --surface Metal
ph metal_office_desk DeskMetal --surface Metal --tris 3000; ph steel_frame_shelves_01 ShelfSteel1 --height 2.0 --surface Metal --tris 3000; ph steel_frame_shelves_02 ShelfSteel2 --surface Metal --tris 3000; ph metal_tool_chest ToolChest --surface Metal --tris 4000; ph metal_toolbox Toolbox --surface Metal --tex 512 --tris 1800; ph drill_press_01 DrillPress --surface Metal --tris 4000; ph bench_vice_01 BenchVice --tex 512 --tris 1500 --surface Metal; ph vintage_radio_transceiver RadioOld --tris 3000 --surface Metal; ph desk_lamp_arm_01 DeskLamp --tex 512 --tris 1800 --surface Metal --collider none; ph plastic_monobloc_chair_01 ChairPlastic --tex 512 --tris 1800 --surface Wood
ph exterior_aircon_unit AirconUnit --surface Metal --tris 3000; ph utility_box_01 UtilityBox1 --surface Metal --tris 1500; ph utility_box_02 UtilityBox2 --surface Metal --tris 2000; ph power_box_01 PowerBox --surface Metal --tris 1500 --collider none; ph korean_fire_extinguisher_01 Extinguisher --tex 512 --tris 1500 --surface Metal; ph small_lpg_tank GasBottle --tex 512 --tris 1500 --surface Metal; ph portable_searchlight Searchlight --surface Metal --tris 5000; ph rusted_spade_01 Spade --tex 512 --tris 800 --surface Metal --collider none; ph sledgehammer_01 Sledgehammer --tex 512 --tris 800 --surface Metal --collider none; ph pipe_wrench PipeWrench --tex 512 --tris 800 --surface Metal --collider none
# desert
for i in 02 03 04 05 06; do ph namaqualand_boulder_$i Boulder$i --tris 5000 --surface Concrete --collider convex; done
p $G/rocks/StonesA.glb StonesA --origin polyhaven:namaqualand_stones_01 --tris 3500 --collider none; p $G/rocks/RocksA.glb RocksA --origin polyhaven:namaqualand_rocks_01 --tris 4000 --collider none; p $G/rocks/RocksC.glb RocksC --origin polyhaven:namaqualand_boulders_01 --tris 3500 --collider none
wait; p $G/rocks/StonesB.glb StonesB --share StonesA --origin polyhaven:namaqualand_stones_01 --tris 2200 --collider none; p $G/rocks/RocksB.glb RocksB --share RocksA --origin polyhaven:namaqualand_rocks_01 --tris 3000 --collider none
ph wild_rooibos_bush ShrubDryA --only bush_a --tris 7000 --surface Grass --collider none; wait; ph wild_rooibos_bush ShrubDryB --share ShrubDryA --only bush_b --tris 6300 --surface Grass --collider none; ph wild_rooibos_bush ShrubDryC --share ShrubDryA --only bush_c --tris 4200 --surface Grass --collider none; ph wild_rooibos_bush ShrubDryD --share ShrubDryA --only bush_d --tris 2700 --surface Grass --collider none
ph searsia_lucida ShrubLeafA --only lucida_e --tris 7000 --surface Grass --collider none; ph searsia_lucida ShrubLeafB --share ShrubLeafA --only lucida_f --tris 5000 --surface Grass --collider none; ph dry_branches_medium_01 BranchDryA --only medium_01_a --tris 1800 --surface Wood --collider none; wait; ph dry_branches_medium_01 BranchDryB --share BranchDryA --only medium_01_b --tris 1400 --surface Wood --collider none
ph dead_quiver_trunk QuiverTrunk --tris 3500 --surface Wood --collider convex
ph barrel_03 Barrel3 --tris 1800 --surface Metal --collider convex; ph Barrel_01 BarrelRust --tris 1500 --surface Metal --collider convex; ph Barrel_02 BarrelBlue --tris 1500 --surface Metal --collider convex
wait
$PY Tools/maps/outpost/paint_out.py
$PY Tools/maps/outpost/weather.py
