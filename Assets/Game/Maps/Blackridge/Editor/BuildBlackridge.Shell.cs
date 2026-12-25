using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Walls, floors, ceilings and stairs of the south block, the west wing and the boiler room.</summary>
    public static partial class BuildBlackridge
    {
        static void Shell()
        {
            GroundFloor(); UpperFloor(); WestWing(); BoilerRoom(); StairHall();
        }

        static void GroundFloor()
        {
            k.Group("Ground_Outer");
            WX("Facade_N0", ZNorth, -12.4f, 19.4f, 0, Up, 0.4f, mBrick, mHall, Hole_(-10.2f, 1.3f, 2.2f, 0.9f), Hole_(-7.4f, 1.3f, 2.2f, 0.9f), Hole_(-4.6f, 1.3f, 2.2f, 0.9f), Hole_(2f, 2f, 2.5f), Hole_(5.6f, 1.3f, 2.2f, 0.9f), Hole_(8.4f, 1.3f, 2.2f, 0.9f), Hole_(11.2f, 1.3f, 2.2f, 0.9f));
            WX("Facade_S0", ZSouth, -20.6f, 19.4f, 0, Up, 0.4f, mWall, mBrick, Hole_(-18.1f, 1.4f, 1.1f, 2.9f), Hole_(-13f, 1.4f, 1.5f, 0.8f), Hole_(-8.3f, 1.4f, 1.5f, 0.8f), Hole_(-3.6f, 1.4f, 1.5f, 0.8f), Hole_(3.4f, 1.4f, 1.5f, 0.8f), Hole_(11.4f, 1.4f, 1.5f, 0.8f));
            WZ("Stair_W0", XStair, ZSouth, -3.64f, 0, Up, 0.4f, mBrick, mWall);
            WX("Stair_N0", -3.64f, -20.6f, -16f, 0, Up, 0.4f, mBrick, mWall);
            WZ("Kitchen_E0", XKitchen, ZSouth, ZNorth, 0, Up, 0.4f, mKitchen, mBrick);

            k.Group("Ward"); Floor("Ward_Floor", XWest, XDining, ZSouth, ZMid, 0, mBoards);
            WZ("Ward_W", XWest, ZSouth, -3.64f, 0, CeilG, 0.4f, mWall, mWall, Hole_(-5.2f, 2f, 2.4f)); WX("Ward_N", ZMid, -15.6f, -1f, 0, CeilG, 0.24f, mHall, mWall, Hole_(-5f, 2f, 2.4f));
            WZ("Ward_E", XDining, ZSouth, ZNorth, 0, CeilG, 0.4f, mWall, mWall, Hole_(-2f, 2.2f, 2.5f));

            k.Group("Corridor"); Floor("HallA_Floor", XWest, XDining, ZMid, ZNorth, 0, mChecker);
            WZ("HallA_W", XWest, -3.64f, ZBoilerS, 0, Up, 0.4f, mBrick, mHall, Hole_(-2f, 1.4f, 1.5f, 0.8f));

            k.Group("Dining"); Floor("Dining_Floor", XDining, XEast, ZSouth, ZNorth, 0, mParquet);
            WZ("Dining_E", XEast, ZSouth, ZNorth, 0, CeilG, 0.4f, mWall, mKitchen, Hole_(-6.4f, 1.6f, 1.2f, 0.9f)); Floor("Kitchen_Floor", XEast, XKitchen, ZSouth, ZNorth, 0, mTileFloor);
            foreach (var (x, z) in new[] { (7.5f, -3.95f), (7.5f, -8.4f), (1.2f, -10.9f), (12.6f, -4.6f) }) Lathe("Iron_Column", new Vector3(x, 0, z), mGreen, SurfaceType.Metal, 16, P2(0, 0), P2(0.24f, 0), P2(0.24f, 0.08f), P2(0.17f, 0.14f), P2(0.17f, 0.3f), P2(0.115f, 0.36f), P2(0.1f, 3.05f), P2(0.15f, 3.1f), P2(0.12f, 3.16f), P2(0.12f, 3.3f), P2(0.26f, 3.55f), P2(0.26f, 3.7f));
        }

        static void UpperFloor()
        {
            k.Group("Upper"); Floor("Upper_Floor", -16f, XKitchen, ZSouth, ZNorth, Up, mBoardsUp, mCeiling, 0.3f, Hole); Floor("Upper_Ceiling", -20.6f, 19.4f, -13.24f, 0, Eaves, mConcrete, mCeiling);
            WX("Facade_N1", ZNorth, -16f, 19.4f, Up, 3.9f, 0.4f, mBrick, mHallUp, Hole_(-14f, 1.2f, 2f, 0.9f), Hole_(-10.2f, 1.2f, 2f, 0.9f), Hole_(-7.4f, 1.2f, 2f, 0.9f), Hole_(-4.6f, 1.2f, 2f, 0.9f), Hole_(0.2f, 1.5f, 2.6f), Hole_(3.8f, 1.5f, 2.6f), Hole_(8.4f, 1.2f, 2f, 0.9f), Hole_(11.4f, 1.2f, 2f, 0.9f), Hole_(14.4f, 1.2f, 2f, 0.9f), Hole_(17.5f, 2f, 2.4f));
            WX("Facade_S1", ZSouth, -20.6f, 19.4f, Up, 3.9f, 0.4f, mCell, mBrick, Hole_(-18.1f, 1.4f, 1.7f), Hole_(-14.2f, 0.8f, 0.7f, 2f), Hole_(-11.35f, 0.8f, 0.7f, 2f), Hole_(-8.45f, 0.8f, 0.7f, 2f), Hole_(-5.55f, 0.8f, 0.7f, 2f), Hole_(-2.55f, 0.8f, 0.7f, 2f), Hole_(1.6f, 1.2f, 2f, 0.9f), Hole_(5.4f, 1.2f, 2f, 0.9f), Hole_(9.6f, 1.2f, 2f, 0.9f), Hole_(13f, 1.2f, 2f, 0.9f));
            WZ("Stair_W1", XStair, ZSouth, -3.64f, Up, 3.9f, 0.4f, mBrick, mWallUp, Hole_(-4.9f, 1.4f, 1.5f, 0.8f)); WX("Stair_N1", -3.64f, -20.6f, -16f, Up, 3.9f, 0.4f, mBrick, mWallUp);
            WZ("Hall_W1", XWest, -3.64f, ZNorth, Up, 3.9f, 0.4f, mBrick, mHallUp, Hole_(-2f, 1.2f, 2f, 0.9f)); WZ("Kitchen_E1", XKitchen, ZSouth, ZNorth, Up, 3.9f, 0.4f, mHallUp, mBrick, Hole_(-2f, 1.2f, 2f, 0.9f));
            WZ("Lobby_W", XWest, ZSouth, -3.64f, Up, 3.6f, 0.4f, mWallUp, mWallUp, Hole_(-4.9f, 2f, 2.4f));
            // Hall side: open lobby, glazed nurses' station with a counter to vault, wide way into the day room.
            WX("Hall_S", ZMid, -15.6f, 19f, Up, 3.6f, 0.24f, mHallUp, mWallUp, Hole_(-14.2f, 2.8f, 2.7f), Hole_(-10f, 3.4f, 1.4f, 1f), Hole_(-6.6f, 1.9f, 2.3f), Hole_(1.6f, 3f, 2.7f));
            WX("Nurses_S", -6.5f, -12.8f, -1f, Up, 3.6f, 0.2f, mWallUp, mCell, Hole_(-10f, 3.4f, 1.4f, 1f), Hole_(-6.6f, 1.9f, 2.3f)); WZ("Nurses_W", -12.7f, -6.5f, ZMid, Up, 3.6f, 0.2f, mWallUp, mWallUp); WZ("Nurses_E", -5.2f, -6.5f, ZMid, Up, 3.6f, 0.2f, mWallUp, mWallUp);
            // Cells: three stay shut, two in the middle are broken into one with two ways in.
            WX("Cells_N", -9.3f, -15.6f, -1f, Up, 3.6f, 0.2f, mCell, mCell, Hole_(-14.2f, 1f, 2.1f), Hole_(-11.35f, 1.9f, 2.2f), Hole_(-8.45f, 1.9f, 2.2f), Hole_(-5.55f, 1f, 2.1f), Hole_(-2.55f, 1f, 2.1f));
            WZ("Cell_12", -12.8f, ZSouth, -9.3f, Up, 3.6f, 0.16f, mCell, mCell); WZ("Cell_23", -9.9f, ZSouth, -9.3f, Up, 3.6f, 0.16f, mCell, mCell, Hole_(-11f, 2.2f, 2.5f)); WZ("Cell_34", -7f, ZSouth, -9.3f, Up, 3.6f, 0.16f, mCell, mCell); WZ("Cell_45", -4.1f, ZSouth, -9.3f, Up, 3.6f, 0.16f, mCell, mCell);
            WZ("Day_W", XDining, ZSouth, ZMid, Up, 3.6f, 0.4f, mCell, mWallUp, Hole_(-7.9f, 2.6f, 2.7f)); WZ("Day_E", 7.5f, ZSouth, ZMid, Up, 3.6f, 0.16f, mWallUp, mWallUp, Hole_(-11.4f, 1.4f, 1.4f, 0.8f));

            k.Group("Balcony"); Floor("Balcony_Floor", Balcony.xMin, Balcony.xMax, 0, Balcony.yMax, Up, mStone, mStone, 0.28f); Floor("Balcony_Roof", Balcony.xMin - 0.2f, Balcony.xMax + 0.2f, 0, Balcony.yMax + 0.3f, 7.3f, mLead, mCeiling, 0.2f);
            k.Group("Link"); Floor("Link_Floor", 16.2f, 18.8f, ZNorth, 2.1f, Up, mBoardsUp, mStone); Floor("Link_Roof", 16.2f, 18.8f, 0, 1.9f, 7.2f, mConcrete, mCeiling, 0.2f); WZ("Link_W", 16.35f, 0, 2.3f, Up, 3f, 0.3f, mBrick, mWallUp); WZ("Link_E", 18.65f, 0, 2.3f, Up, 3f, 0.3f, mWallUp, mBrick);
        }

        static void WestWing()
        {
            k.Group("LegB"); Block("Corner", -12.415f, -12.39f, 0, CeilG, -0.41f, 0, mHall, 0); Floor("HallB_Floor", XWest, XCourt, ZNorth, ZMorgueS, 0, mChecker); Floor("HallB_Ceiling", -16f, -12f, 0, ZMorgueS, Up, mConcrete, mCeiling);
            WZ("HallB_E", XCourt, ZNorth, ZMorgueS, 0, Up, 0.4f, mHall, mBrick, Hole_(2.4f, 1.3f, 2.2f, 0.9f), Hole_(5.2f, 1.3f, 2.2f, 0.9f), Hole_(8f, 1.3f, 2.2f, 0.9f)); WZ("HallB_W", XWest, ZBoilerS, ZMorgueS, 0, Up, 0.4f, mBoiler, mHall, Hole_(0.7f, 1.8f, 2.3f));
            // The passage to the morgue: 2.4 m square, tiled, home of the trap.
            Block("Passage_W", -15.6f, -15.2f, 0, CeilG, 10.2f, ZMorgueS + 0.2f, mTile); Block("Passage_E", -12.8f, -12.4f, 0, CeilG, 10.2f, ZMorgueS + 0.2f, mTile); Block("Passage_Top", -15.2f, -12.8f, 2.4f, CeilG, 10.2f, ZMorgueS + 0.2f, mTile);

            k.Group("Morgue"); Floor("Morgue_Floor", XMorgueW, XCourt, ZMorgueS, ZMorgueN, 0, mTileFloor); Floor("Morgue_Ceiling", -24.8f, -12f, ZMorgueS - 0.2f, 21f, Up, mConcrete, mCeiling);
            WX("Morgue_S", ZMorgueS, -24.8f, -15.4f, 0, Up, 0.4f, mTile, mBrick); WX("Morgue_N", ZMorgueN, -24.8f, -12f, 0, Up, 0.4f, mBrick, mTile, Hole_(-20.4f, 1.4f, 1.5f, 0.8f), Hole_(-15.4f, 1.6f, 0.7f, 2.4f)); WZ("Morgue_W", XMorgueW, ZMorgueS, ZMorgueN, 0, Up, 0.4f, mBrick, mTile, Hole_(16.6f, 1.6f, 0.7f, 2.4f));
            WZ("Morgue_E", XCourt, ZMorgueS, 21f, 0, Up, 0.4f, mTile, mBrick, Hole_(17.2f, 2f, 2.4f));
        }

        static void BoilerRoom()
        {
            k.Group("Boiler"); Floor("Boiler_Floor", XBoilerW, XWest, ZBoilerS, ZBoilerN, Low, mConcrete); Floor("Boiler_Roof", -30.4f, -16f, -0.8f, 10f, 2.5f, mConcrete, mConcrete);
            WX("Boiler_S", ZBoilerS, -30.4f, -16f, Low, 5.1f, 0.4f, mBoiler, mBrick); WX("Boiler_N", ZBoilerN, -30.4f, -16f, Low, 5.1f, 0.4f, mBrick, mBoiler);
            WZ("Boiler_W", XBoilerW, ZBoilerS, ZBoilerN, Low, 5.1f, 0.4f, mBrick, mBoiler, Hole_(5f, 1.5f, 1.4f, 0.8f), Hole_(1.4f, 1.8f, 0.8f, 3.2f), Hole_(8f, 1.8f, 0.8f, 3.2f)); WZ("Boiler_E", XWest, ZBoilerS, ZBoilerN, Low, -Low, 0.4f, mBoiler, mBoiler, Hole_(7.4f, 2.4f, 2.3f));
            // Way out: steel stair to a landing at corridor level.
            k.Stairs("Boiler_Stair", new Vector3(-16.95f, Low, 5.9f), 180, 1.9f, -Low, 4.2f, mIron, 0.18f, false); Block("Boiler_Landing", -17.9f, -16f, -0.12f, 0, -0.4f, 1.72f, mIron);

            k.Group("Tunnel"); Floor("Tunnel_Floor", XWest, -9.7f, 6.2f, 8.6f, Low, mConcrete); WX("Tunnel_S", 6.1f, -15.6f, -12.4f, Low, 2.3f, 0.2f, mBoiler, mBoiler); WX("Tunnel_N", 8.7f, -15.6f, -12.4f, Low, 2.3f, 0.2f, mBoiler, mBoiler);
            WZ("Areaway_W", XCourt, 1.7f, 8.8f, Low, -Low, 0.4f, mBoiler, mStone, Hole_(7.4f, 2f, 2.25f)); WZ("Areaway_E", -9.7f, 1.9f, 8.8f, Low, 2.72f, 0.2f, mStone, mStone); WX("Areaway_N", 8.7f, -12f, -9.6f, Low, 2.72f, 0.2f, mStone, mStone);
            k.Stairs("Areaway_Stair", new Vector3(-10.9f, Low, 6.2f), 180, 2.2f, -Low, 4.3f, mStone);
        }

        /// <summary>Dog-leg stair from the ward to the upper lobby: up the west side going south, turn, back north on the east side.</summary>
        static void StairHall()
        {
            k.Group("StairHall"); Floor("Stair_Floor", XStair, XWest, ZSouth, -3.64f, 0, mBoards); k.Stairs("Flight1", new Vector3(-19.2f, 0, -6f), 180, 2f, 2f, 3.2f, mWood); Block("HalfLanding", -20.2f, -16f, 1.8f, 2f, -11.2f, -9.2f, mWood);
            k.Stairs("Flight2", new Vector3(-17f, 2f, -9.2f), 0, 2f, 2f, 3.2f, mWood, 0.18f, false); Block("TopLanding", -20.2f, -16f, 3.7f, Up, -6f, -3.84f, mWood); WZ("StairSpine", -18.1f, -9.2f, -6f, 0, 3f, 0.16f, mWall, mWall); Block("StairBack", -20.2f, -16f, 0, 1.8f, -11.3f, -11.2f, mWall);
            Block("StairCupboard", -18.02f, -16f, 0, 2.31f, -8.74f, -8.62f, mWall); // the space behind it is too low for the undead, a player in there would be safe
        }
    }
}
