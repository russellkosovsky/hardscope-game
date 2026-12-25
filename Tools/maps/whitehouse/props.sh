#!/bin/zsh
# Furniture from free models (Poly Haven CC0, Sketchfab CC BY through Objaverse) for the White House map. props.sh [Name ...]
cd ${0:a:h}/../../..; V=$(python3 -I Tools/where.py python); D=Assets/Game/Maps/WhiteHouse/Props; W=" $* "
p() { n=$2; [[ $W = "  " || $W = *" $n "* ]] || return; nice $V Tools/assets/prop.py "$@" --dir $D | tail -1; }
c() { [[ $W = "  " || $W = *" $1 "* ]] || return; $V Tools/maps/whitehouse/recolour.py "$@"; }
# state rooms
for k in Cream Red Blue Green; do p polyhaven:Sofa_01 Sofa$k --length 1.95 --tris 4000 --surface Fabric; p polyhaven:ArmChair_01 Armchair$k --height 1.05 --tris 3600 --surface Fabric; done
c SofaRed cloth .40,.045,.05; c ArmchairRed cloth .40,.045,.05; c SofaBlue cloth .075,.13,.30; c ArmchairBlue cloth .075,.13,.30; c SofaGreen cloth .10,.21,.13; c ArmchairGreen cloth .10,.21,.13
p polyhaven:GreenChair_01 ChairGreen --height 1.06 --tris 3000 --surface Fabric; p polyhaven:GreenChair_01 ChairRed --height 1.06 --tris 3000 --surface Fabric; p polyhaven:GreenChair_01 ChairBlue --height 1.06 --tris 3000 --surface Fabric; c ChairRed green .36,.05,.05; c ChairBlue green .07,.12,.28
p polyhaven:sofa_02 SofaLeather --length 1.95 --tris 2800 --surface Fabric; p polyhaven:Ottoman_01 Ottoman --length .80 --tris 1400 --surface Fabric; p polyhaven:dining_chair_02 ChairLeather --height .98 --tris 3000 --surface Fabric
p polyhaven:GothicCabinet_01 CabinetCarved --height 2.3 --tris 5000 --surface Wood; p polyhaven:GothicCommode_01 Commode --height 1.05 --tris 2600 --surface Wood; p polyhaven:ClassicConsole_01 ConsoleCarved --length 1.5 --tris 4500 --surface Wood; p polyhaven:vintage_cabinet_01 CabinetGlass --height 2.25 --tris 8000 --surface Wood; p polyhaven:round_wooden_table_01 TableRound --length 1.2 --tris 2400 --surface Wood
p polyhaven:Chandelier_01 ChandelierShades --height 1.1 --tris 9000 --surface Metal --collider none; p polyhaven:lantern_chandelier_01 LanternHall --height 1.2 --tris 5000 --surface Metal --collider none; p polyhaven:mantel_clock_01 MantelClock --length .44 --tex 512 --tris 3000 --surface Wood --collider none
p polyhaven:brass_candleholders CandleSingle --only brass_candleholder_01 --height .34 --tris 1000 --surface Metal --collider none --tex 512; p polyhaven:brass_candleholders CandleThree --only brass_candleholder_02 --height .38 --tris 2200 --surface Metal --collider none --tex 512; p polyhaven:brass_candleholders CandleSeven --only brass_candleholder_03 --height .84 --tris 6000 --surface Metal --collider none
p polyhaven:marble_bust_01 BustMarble --size .33,.60,.33 --tris 6000 --surface Tile --collider convex; p polyhaven:horse_head BustHorse --height .55 --tex 512 --tris 4000 --surface Metal --collider convex; p polyhaven:horse_statue_01 HorseRearing --height .46 --tex 512 --tris 5000 --surface Tile --collider convex; p polyhaven:gothic_statue StatueReader --height 1.75 --tris 9000 --surface Concrete --collider convex
p polyhaven:ornate_mirror_01 MirrorTall --height 1.9 --tris 5000 --surface Glass --collider none; p polyhaven:antique_ceramic_vase_01 VaseBlue --height .62 --tex 512 --tris 2200 --surface Tile --collider convex; p polyhaven:brass_vase_01 VaseBrass --height .74 --tris 2400 --surface Metal --collider convex; p polyhaven:brass_vase_03 UrnBronze --height .56 --tex 512 --tris 2000 --surface Metal --collider convex
p polyhaven:potted_plant_02 PlantPot --height .95 --tris 7000 --surface Dirt; p polyhaven:vintage_oil_lamp OilLamp --height .56 --tris 2600 --surface Glass --collider none --tex 512 --drop 'glass|flame'
# upstairs
p polyhaven:GothicBed_01 BedCarved --length 2.15 --tris 6500 --surface Wood; p polyhaven:vintage_day_bed DayBed --length 1.95 --tris 2700 --surface Fabric; p polyhaven:Rockingchair_01 RockingChair --height 1.02 --tris 4200 --surface Wood
p sketchfab:cef5f4c0aece4e8f8d670c0f27114d69 RockingHorse --length 1.05 --tris 4000 --surface Wood; p sketchfab:f7f6c575184e4b95b43f2e5fd9cebe4c TeddyBear --length .38 --tris 2000 --surface Fabric --collider none --tex 512; c TeddyBear all .34,.21,.11; p sketchfab:603e2997eaa24f8283ac7692e47e71f5 ToyTrain --length .52 --tex 256 --tris 3000 --surface Wood --collider none
p sketchfab:5e892fc786db4ca1b36738ab5e40e64d Gramophone --height .78 --tris 3600 --surface Wood; p sketchfab:30eb1bb7c1ae48fa97a500fe4e8faf66 Harp --height 1.72 --tris 5500 --surface Wood
[[ $W = "  " || $W = *" Gramophone "* ]] && $V Tools/maps/whitehouse/label.py $D/Gramophone/T_Gramophone_BC.jpg # its record had a real company's label
# wings
p sketchfab:22536ec10cc2462db661e5279d83ab7e Typewriter --length .40 --tex 512 --tris 3500 --surface Metal --collider none; p sketchfab:7818b79c9c87488287c9a1cf62bf1548 CoatStand --height 1.90 --tris 5000 --surface Wood --only 'Object_2|Object_3|Object_4'; p sketchfab:a5986b39102f47c5b32b212365dd7276 Microphone --height .34 --tris 1800 --surface Metal --collider none --tex 512
p sketchfab:87815e72aa35450198e1cd98e888d68f CinemaSeat --height 1.00 --tris 2400 --surface Fabric; p sketchfab:20522093ca104af39e00fcdcaa400e0b FilmProjector --height .46 --tris 2000 --surface Metal --collider none --tex 512; p sketchfab:7a3386def79e4c728f077907a9a27a71 LockerRow --height 1.95 --tris 2600 --surface Metal
# outside
p sketchfab:89cc764f02d6475f909c7dd7a41990ce StatueTorso --height 2.2 --tris 7000 --surface Concrete --collider convex
O=$(python3 -I -c "import sys; sys.path.insert(0,'Tools'); from where import RAW; print(RAW)")/whitehouse
p $O/heli_crash.glb HeliCrash --scale 1 --tris 15000 --tex 2048 --surface Metal --collider mesh --origin sketchfab:91366449ce6842f784748a914e29d641; p $O/heli_blade.glb HeliBlade --scale 1 --tris 900 --lods 1 --tex 512 --surface Metal --collider box --origin sketchfab:91366449ce6842f784748a914e29d641; c HeliCrash heli .105,.125,.165; c HeliBlade heli .10,.10,.10
p sketchfab:f1c1e890de674fccabcad59e16e8e4d5 XmasTree --height 7.2 --tris 12000 --surface Wood --collider none --drop 'plane|nder_0'
# the train calls itself see-through and glowing, with nothing in either picture: solid, half the bytes, no wrong order of its sides
[[ $W = "  " || $W = *" ToyTrain "* ]] && $V Tools/maps/whitehouse/solid.py $D/ToyTrain
