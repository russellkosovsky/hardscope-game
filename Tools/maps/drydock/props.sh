#!/bin/zsh
# Rebuilds every prop DRYDOCK uses from the raw downloads. Shared ones land in Assets/Game/Environment/Props.
cd "$(dirname "$0")/../../.."; V=../../venv/bin/python; RAW=../../raw/drydock
p() { [[ -n "$ONLY" && ! " $ONLY " == *" $2 "* ]] && return; $V Tools/assets/prop.py "$@" 2>&1 | grep -E 'size|rror|fail' ; }
for n in PalletDrums PalletTubs PalletStack; do p $RAW/$n.glb $n --tris 6000 --surface Wood; done; for n in PalletCartons PalletCartonsLow; do p $RAW/$n.glb $n --tris 6000 --surface "Fabric packed"; done; p $RAW/PalletSacks.glb PalletSacks --tris 6000 --surface Sand
p sketchfab:d30bd5cc3eeb4052904fd85988402868 Pallet --size 1.2,0.15,1.0 --tris 700 --surface Wood
p sketchfab:060f3f8bc7de4e6ca2f348d414702e9d Forklift --height 2.12 --tris 9600 --tex 2048 --surface Metal --collider convex
p sketchfab:0419ee072fa4427aaadc2afbcae2894d PalletTruck --height 1.22 --tris 3500 --surface Metal --collider none
p polyhaven:concrete_road_barrier_02 RoadBarrier --tris 1800 --surface Concrete --collider convex
p polyhaven:concrete_road_barrier RoadBarrierLow --tris 1800 --surface Concrete --collider convex
p polyhaven:old_tyre Tyre --tris 1400 --tex 512 --surface Fabric --collider convex
p polyhaven:metal_trash_can TrashCan --only rust --tris 2600 --surface Metal --collider convex
p polyhaven:trashbag TrashBag --tris 1100 --tex 512 --surface Fabric --collider none
p polyhaven:portable_generator Generator --tris 5000 --surface Metal --collider box
p polyhaven:industrial_wall_lamp WallLamp --tris 1800 --tex 512 --surface Metal --collider none
p polyhaven:hanging_industrial_lamp HangingLamp --tris 2600 --tex 512 --surface Metal --collider none
p polyhaven:security_light SecurityLight --tris 1500 --tex 512 --surface Metal --collider none
p polyhaven:utility_box_01 UtilityBoxSmall --tris 1800 --surface Metal
p polyhaven:utility_box_02 UtilityBox --tris 2400 --surface Metal
p polyhaven:wooden_military_crate WoodCrateLong --tris 3000 --surface Wood
p polyhaven:old_military_crate MetalCrateOld --only '_a$|_a ' --tris 3000 --surface Metal
p polyhaven:cardboard_box_01 CardboardBox --tris 900 --tex 512 --surface "Fabric packed"
p polyhaven:cement_bag CementBag --tris 700 --tex 512 --surface Fabric --collider none
p polyhaven:industrial_pastic_container PlasticTub --tris 1500 --tex 512 --surface Wood
p polyhaven:hand_truck HandTruck --tris 2800 --surface Metal --collider none
p polyhaven:lifebuoy Lifebuoy --tris 1500 --tex 512 --surface Fabric --collider none
p polyhaven:korean_fire_extinguisher_01 FireExtinguisher --tris 1800 --tex 512 --surface Metal --collider none
p polyhaven:WetFloorSign_01 WetFloorSign --tris 300 --tex 512 --surface Wood --collider none
p polyhaven:metal_office_desk OfficeDesk --tris 2600 --surface Metal
p polyhaven:classic_laptop Laptop --tris 2200 --tex 512 --surface Metal --collider none
p polyhaven:binder_notebook Binder --only closed --tris 500 --tex 512 --surface Wood --collider none
p polyhaven:metal_stool_02 MetalStool --tris 1500 --tex 512 --surface Metal --collider none
p polyhaven:worn_metal_rack MetalRack --tris 2600 --surface Metal
p polyhaven:steel_frame_shelves_01 SteelShelves --height 2.14 --tris 2400 --surface Metal
p polyhaven:mounted_fluorescent_lights TubeLight --only _a --tris 700 --tex 512 --surface Metal --collider none
p polyhaven:exterior_aircon_unit AirconUnit --tris 3800 --surface Metal
p polyhaven:barrel_03 BarrelBlue --tris 1300 --surface Metal --collider convex
p polyhaven:propane_tank PropaneTank --tris 1500 --tex 512 --surface Metal --collider convex
p polyhaven:metal_tool_chest ToolChest --tris 3000 --surface Metal
p polyhaven:ocean_buoy OceanBuoy --tris 3500 --surface Metal --collider convex
p polyhaven:water_manhole_cover ManholeCover --tris 900 --tex 512 --surface Metal --collider none
p polyhaven:plastic_monobloc_chair_01 PlasticChair --tris 1600 --tex 512 --surface Wood --collider none
p polyhaven:security_camera_01 SecurityCamera --tris 1500 --tex 512 --surface Metal --collider none
p polyhaven:metal_jerrycan_green Jerrycan --tris 1500 --tex 512 --surface Metal --collider none
p polyhaven:wall_clock WallClock --tris 900 --tex 512 --surface Metal --collider none
p polyhaven:small_lpg_tank LpgTank --tris 2200 --tex 512 --surface Metal --collider convex
p polyhaven:industrial_storage_cart StorageCart --tris 4000 --surface Metal
p polyhaven:covered_car CoveredCar --tris 5000 --surface Fabric --collider convex
p polyhaven:lateral_sea_marker SeaMarker --tris 4000 --surface Metal --collider none
p polyhaven:weed_plant_02 Weeds --tris 1800 --tex 512 --surface Grass --collider none
