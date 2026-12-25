using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Materials of the house by what they are for. The surfaces are whprops' (PROPS.md); a few are tinted here.</summary>
    public static partial class BuildWhiteHouse
    {
        const string Art = "Assets/Game/Maps/WhiteHouse/";
        // Outside
        static Material mOut, mStone, mRoofing, mSnow, mPath, mHedge;
        // Walls of the state floor and upstairs
        static Material mHall, mBlue, mRed, mGreen, mDining, mBall, mPantry, mUpper, mBed, mNursery, mYellow, mStairs;
        // Walls of the wings and below
        static Material mWing, mOval, mCabinet, mPress, mEastWing, mTheatre, mBunker, mTunnel, mOldBrick, mSituation;
        // Floors and ceilings
        static Material mMarble, mCarpetRed, mCarpetBlue, mParquet, mTiles, mCarpetGrey, mCarpetOval, mConcrete, mBoards, mDirt, mCeiling, mCeilingLow;
        // Joinery, metal, light
        static Material mTrim, mDoor, mIron, mSteel, mGlass, mGlow, mGlowCold, mGlowRed, mGlowOffice, mGlowGreen;

        static string Dir(string sub) { var d = Art + sub; System.IO.Directory.CreateDirectory(d); if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.Refresh(); return d; }
        /// <summary>A surface in another colour, or with other metres to a tile: Materials/M_H_&lt;name&gt;.</summary>
        static Material Tint(string n, string surface, Color c, SurfaceType hit, float smooth = -1) { var from = k.Surface(surface); var m = PropBuilder.Load(Dir("Materials"), "M_H_" + n); m.shader = from.shader; m.CopyPropertiesFromMaterial(from); m.SetColor("_BaseColor", c); if (m.HasProperty("_EmissionColor") && !m.IsKeywordEnabled("_EMISSION")) m.SetColor("_EmissionColor", Color.black); if (smooth >= 0) m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m); k.SetPhysics(m, hit); return m; }
        static Material Own(string n, SurfaceType hit) { var m = k.Surface(n); k.SetPhysics(m, hit); return m; }
        static Material Ready(string n, SurfaceType hit) { var m = AssetDatabase.LoadAssetAtPath<Material>($"{Art}Materials/M_{n}.mat"); if (!m) throw new System.Exception("[HS] no material M_" + n); k.SetPhysics(m, hit); return m; }

        static Material Lit(string n, Color c) { var m = PropBuilder.Load(Dir("Materials"), "M_" + n); m.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f)); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", 0.3f); m.enableInstancing = true; k.SetPhysics(m, SurfaceType.Glass); return m.Glow(c); }

        /// <summary>Two layers: what the wall was, and what shows where it has come off. patches 0 to 2, bias up = more of the second.</summary>
        static Material Worn(string n, string first, Color tint, string second, Color tint2, float patches, float metres, float bias, SurfaceType hit, float smooth = -1, float wet = 0, float puddles = 0, float sharp = 4)
        {
            var b = k.Surface(second); var m = WorldMaterials.Make($"{Dir("Materials")}/M_R_{n}.mat", k.Surface(first), WorldMaterials.Mapping.UV, 2, b, x => { x.SetFloat("_MetersPerTile2", b.GetTextureScale("_BaseMap").x); x.SetColor("_BaseColor", tint); x.SetColor("_BaseColor2", tint2); x.SetFloat("_BlendNoise", patches); x.SetFloat("_BlendNoiseMeters", metres); x.SetFloat("_BlendBias", bias); x.SetFloat("_BlendSharp", sharp); x.SetFloat("_Macro", 0.6f); if (smooth >= 0) x.SetFloat("_Smoothness", smooth); }); if (wet > 0) m.Wet(wet, puddles, 4); m.enableInstancing = true; EditorUtility.SetDirty(m); k.SetPhysics(m, hit); return m;
        }
        /// <summary>Painted plaster that peels, with water stains and dirt (the wall shader of Blackridge). floor and height of the storey place the stains.</summary>
        static Material Peeling(string n, Color paint, float floor, float height, float peel, float rise, float leaks, float grime, float tiles = 0)
        {
            var plain = k.Surface("BarePlaster"); var old = k.Surface("PaintedPlaster"); var masks = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Maps/Blackridge/Shaders/T_AsylumMasks.png"); var m = PropBuilder.Load(Dir("Materials"), "M_R_" + n, "Hardscope/Blackridge/AsylumWall"); m.SetTexture("_SubMap", plain.GetTexture("_BaseMap")); m.SetTexture("_SubBump", plain.GetTexture("_BumpMap")); m.SetTexture("_SubMas", plain.GetTexture("_MetallicGlossMap")); m.SetTexture("_PaintMap", old.GetTexture("_BaseMap")); m.SetTexture("_PaintBump", old.GetTexture("_BumpMap")); m.SetTexture("_Masks", masks); m.SetColor("_SubTint", new Color(0.50f, 0.46f, 0.41f));
            m.SetColor("_Upper", paint); m.SetColor("_Lower", paint * 0.72f); m.SetFloat("_FloorY", floor); m.SetFloat("_Height", height); m.SetFloat("_DadoTop", 0); m.SetFloat("_Peel", peel); m.SetFloat("_Rise", rise); m.SetFloat("_Leaks", leaks); m.SetFloat("_Grime", grime); m.SetFloat("_Tiles", tiles > 0 ? 1 : 0); if (tiles > 0) m.EnableKeyword("_TILES"); else m.DisableKeyword("_TILES"); m.SetFloat("_TileTop", tiles); m.SetColor("_TileColor", new Color(0.60f, 0.61f, 0.55f)); m.SetFloat("_TileLost", 0.2f); m.SetFloat("_Seed", n.Length * 3.7f); EditorUtility.SetDirty(m); k.SetPhysics(m, tiles > 0 ? SurfaceType.Tile : SurfaceType.Plaster); return m;
        }

        static void Surfaces()
        {
            Color C(float r, float g, float b) => new(r, g, b); const SurfaceType wall = SurfaceType.Plaster, stone = SurfaceType.Concrete, wood = SurfaceType.Wood, tile = SurfaceType.Tile, soft = SurfaceType.Dirt; var bare = C(0.52f, 0.47f, 0.42f); var dirt = C(0.34f, 0.31f, 0.28f);
            // What lies under everything
            mBrick = Tint("Brick", "AsylumBrick", C(0.70f, 0.74f, 0.85f), stone) /* at 0.46 0.36 0.31 it gave back 2 % of the light: black holes with steps in every dim wall, black lumps in the heaps */; mSmash = Tint("Smashed", "CutStone", C(0.31f, 0.29f, 0.26f), stone); mScorched = Tint("Scorched", "CutStone", C(0.13f, 0.125f, 0.12f), stone); mTimber = Tint("Timber", "RoughPlanks", C(0.34f, 0.27f, 0.21f), wood); mRubble = Worn("Rubble", "BarePlaster", C(0.25f, 0.225f, 0.20f), "DirtFloor", C(0.24f, 0.21f, 0.19f), 1.7f, 0.8f, 0.1f, soft); mOldBrick = Worn("Brick1814", "Brick1814", C(0.62f, 0.58f, 0.56f), "AsylumBrick", C(0.16f, 0.13f, 0.12f), 1.8f, 2.9f, 0.05f, stone);
            // Outside: smoke has gone over the white stone
            mOut = Worn("Front", "WhiteStone", C(0.52f, 0.52f, 0.51f), "WhiteStoneSoot", C(0.36f, 0.35f, 0.33f), 1.2f, 7.5f, -0.30f, stone); mStone = Worn("Steps", "WhiteStone", C(0.52f, 0.51f, 0.49f), "DirtFloor", dirt, 1.4f, 2.6f, -0.12f, stone); mRoofing = Tint("Roofing", "ConcreteWorn", C(0.42f, 0.44f, 0.47f), stone); mSnow = Worn("Snow", "Snow", C(0.62f, 0.64f, 0.68f), "SnowGrass", C(0.60f, 0.58f, 0.56f), 1.2f, 7, -0.22f, soft, -1, 0, 0, 1.6f); mPath = Own("SnowGrass", soft); mHedge = Tint("Hedge", "MudMoss", C(0.42f, 0.50f, 0.34f), soft);
            // State rooms
            mHall = Peeling("Hall", C(0.33f, 0.31f, 0.25f), 0, StateCeil, 0.34f, 0.32f, 0.85f, 0.85f); mStairs = Peeling("Stairs", C(0.33f, 0.32f, 0.28f), 0, UpCeil, 0.34f, 0.3f, 0.9f, 0.8f); mBlue = Worn("Blue", "SilkBlue", C(0.46f, 0.43f, 0.40f), "BrokenPlaster", bare, 1.7f, 2.4f, -0.10f, wall); mRed = Worn("Red", "SilkRed", C(0.60f, 0.56f, 0.54f), "BrokenPlaster", bare, 1.7f, 2.7f, -0.08f, wall); mGreen = Worn("Green", "SilkGreen", C(0.62f, 0.60f, 0.54f), "BrokenPlaster", bare, 1.7f, 2.5f, -0.08f, wall);
            mDining = Peeling("Dining", C(0.31f, 0.29f, 0.23f), 0, StateCeil, 0.34f, 0.35f, 0.8f, 0.9f); mBall = Worn("Ball", "WhitePaint", C(0.50f, 0.47f, 0.41f), "BrokenPlaster", C(0.50f, 0.44f, 0.39f), 1.8f, 3.4f, -0.02f, wall); mPantry = Peeling("Pantry", C(0.42f, 0.42f, 0.37f), 0, StateCeil, 0.45f, 0.3f, 0.7f, 0.95f, 2.1f);
            // Upstairs
            mUpper = Peeling("Upper", C(0.29f, 0.28f, 0.22f), Up, UpCeil - Up, 0.34f, 0.3f, 0.95f, 0.85f); mBed = Worn("Bed", "WallpaperBedroom", C(0.56f, 0.53f, 0.47f), "BrokenPlaster", bare, 1.7f, 2.2f, -0.05f, wall); mNursery = Worn("Nursery", "WallpaperNursery", C(0.58f, 0.54f, 0.48f), "BrokenPlaster", bare, 1.7f, 2, -0.08f, wall); mYellow = Worn("Yellow", "SilkGold", C(0.50f, 0.45f, 0.38f), "BrokenPlaster", bare, 1.7f, 2.4f, -0.08f, wall);
            // Wings and below
            mWing = Peeling("Wing", C(0.44f, 0.43f, 0.38f), Low, LowCeil - Low, 0.34f, 0.3f, 0.8f, 0.9f); mOval = Tint("OvalWall", "CreamPaint", C(0.40f, 0.36f, 0.27f), wall); /* one layer: patches and large stains are laid out along x or along z, whichever the wall faces more, and on a round wall that shows as a straight step */ mCabinet = Peeling("Cabinet", C(0.42f, 0.36f, 0.25f), Low, LowCeil - Low, 0.34f, 0.3f, 0.8f, 0.9f); mPress = Peeling("Press", C(0.13f, 0.18f, 0.25f), Low, LowCeil - Low, 0.34f, 0.3f, 0.7f, 0.8f); mEastWing = Peeling("Garden", C(0.25f, 0.31f, 0.24f), Low, LowCeil - Low, 0.34f, 0.35f, 0.9f, 0.9f); mTheatre = Worn("Theatre", "VelvetRed", C(0.62f, 0.55f, 0.52f), "BrokenPlaster", C(0.36f, 0.31f, 0.28f), 1.6f, 2.8f, -0.2f, wall);
            mBunker = Worn("Bunker", "BunkerPaint", C(0.72f, 0.72f, 0.68f), "ConcreteBunker", C(0.40f, 0.40f, 0.38f), 1.7f, 3.7f, 0, stone); mTunnel = Worn("Tunnel", "BunkerConcrete", C(0.66f, 0.66f, 0.64f), "ConcreteWorn", C(0.36f, 0.35f, 0.33f), 1.7f, 4.9f, 0.02f, stone, -1, 0.3f); mSituation = Worn("Situation", "WalnutDark", C(0.75f, 0.72f, 0.70f), "ConcreteBunker", C(0.24f, 0.23f, 0.19f), 1.5f, 2.6f, -0.25f, wood, sharp: 30); /* where the panels are gone, dark and with an edge: pale and soft it looked like fog on the wall */
            // Floors
            mMarble = Worn("Marble", "MarbleChecker", C(0.62f, 0.59f, 0.55f), "DirtFloor", dirt, 1.5f, 2.9f, -0.10f, tile, 0.8f, 0.15f, 0.05f); mCarpetRed = Worn("CarpetRed", "CarpetRed", C(0.62f, 0.55f, 0.52f), "DirtFloor", dirt, 1.5f, 2.2f, -0.12f, wood); mCarpetBlue = mParquet = Worn("Parquet", "Parquet", C(0.52f, 0.46f, 0.41f), "DirtFloor", dirt, 1.6f, 3.1f, -0.06f, wood, 0.6f, 0.12f, 0.04f); mTiles = Worn("PantryFloor", "SlabTile", C(0.62f, 0.62f, 0.60f), "DirtFloor", dirt, 1.5f, 2, 0, tile, -1, 0.35f, 0.14f);
            mCarpetGrey = Worn("CarpetOffice", "LinenGrey", C(0.52f, 0.55f, 0.60f), "DirtFloor", dirt, 1.5f, 2.4f, -0.08f, wood); mCarpetOval = Worn("CarpetOval", "LinenWhite", C(0.42f, 0.37f, 0.28f), "DirtFloor", dirt, 1.5f, 2.3f, -0.10f, wood); mConcrete = Worn("BunkerFloor", "ConcreteWorn", C(0.46f, 0.46f, 0.44f), "DirtFloor", dirt, 1.4f, 3, -0.15f, stone, -1, 0.45f, 0.18f); mBoards = Worn("Boards", "WardBoards", C(0.46f, 0.38f, 0.31f), "DirtFloor", dirt, 1.5f, 2.6f, -0.08f, wood); mDirt = Own("Ash", soft);
            mCeiling = Peeling("Ceiling", C(0.44f, 0.41f, 0.35f), 0, 4, 0.24f, 0, 0.55f, 0.8f); mCeilingLow = Peeling("CeilingOffice", C(0.42f, 0.42f, 0.39f), 0, 4, 0.20f, 0, 0.55f, 0.8f);
            // Joinery, metal, light
            mTrim = Worn("Joinery", "WhitePaint", C(0.44f, 0.41f, 0.34f), "PeeledWood", C(1.15f, 0.95f, 0.75f), 1.3f, 0.8f, -0.34f, wood); mColumn = Tint("Column", "WhitePaint", C(0.44f, 0.42f, 0.37f), stone); mDoor = Tint("Door", "MahoganyFlame", C(0.66f, 0.58f, 0.53f), wood); mIron = Own("Iron", SurfaceType.Metal); mSteel = Own("SteelGrey", SurfaceType.Metal);
            mGlow = Lit("H_GlowWarm", new Color(1f, 0.62f, 0.28f) * 6); mGlowCold = Lit("H_GlowCold", new Color(0.72f, 0.95f, 1f) * 3.5f); mGlowRed = Ready("GlowRed", SurfaceType.Glass); mGlowGreen = Ready("GlowGreen", SurfaceType.Glass); mGlowOffice = Lit("H_GlowOffice", new Color(1f, 0.92f, 0.80f) * 3.2f); mGlass = Ready("GlassClear", SurfaceType.Glass);
        }
    }
}
