using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Sounds of the White House map. Clips in Audio/Clips/wh and /quest, levels in Audio/Cues.txt, made by Tools/audio/whitehouse.py.
    /// (loop) = Services.Audio.PlayLoop, keep the handle and Stop it. (2D) = Play2D. Everything else: PlayAt. Seconds in brackets are how long it takes to the point that matters, so that picture and sound can meet.
    /// Beds of the rooms, single sounds and music of the map start by themselves; tell HouseMood when the night changes.
    /// </summary>
    public static class WhCues
    {
        /// <summary>Goes into MapInfo.ambienceCue of ZM_WhiteHouse.</summary>
        public const string Ambience = "amb/wh";

        public const string
            // ---- the house answers. (2D) or at the thing itself
            Right = "quest/right",                     // a right move: warm, clear, rising
            Wrong = "quest/sigh",                     // a wrong one: the house sighs
            StepDone = "quest/step_done",              // a whole step is done (2D)
            HintLamp = "quest/hint_lamp",              // lamps flicker near the next thing
            HintPortrait = "quest/hint_portrait",      // the portrait changes: paint creeps, canvas tightens
            Paper = "quest/paper", Glass = "quest/glass", // the letter; a finger on the glass over the watch
            // ---- 1 clocks
            ClockTurn = "quest/clock_turn",            // the hands go a quarter of an hour on
            ClockTick = "quest/clock_tick",            // (loop) a clock that is right
            ClockStrike = "quest/clock_strike",        // one stroke of one clock
            ClocksTogether = "quest/clocks_together",  // all four strike together, once for the whole house (2D, 9 s)
            PortraitBurn = "quest/canvas_burn",      // (loop) the canvas burns
            // ---- 2 lantern and hearths
            LanternTake = "quest/lantern_take", LanternSet = "quest/lantern_set",
            LanternFlame = "quest/lantern_loop",      // (loop) full flame. Play both and cross-fade with Set as it shrinks
            LanternLow = "quest/lantern_low",          // (loop) small, starved, spitting
            LanternFeed = "quest/lantern_feed", LanternOut = "quest/lantern_out",
            HearthLight = "quest/hearth_light",        // the fireplace takes the flame; then Cues.FireLoop
            KeyTake = "quest/key",
            // ---- 3 the call
            PhoneRing = "quest/phone_ring",            // (loop) heard through walls all over the West Wing
            PhonePickUp = "quest/phone_pick", PhoneHangUp = "quest/phone_down",
            PhoneStatic = "quest/phone_static",        // (loop) in the receiver
            PlugIn = "quest/plug_in", PlugOut = "quest/plug_out",
            LineOpen = "quest/line_open",              // the right four: relays run through the house
            MapLamp = "quest/map_lamp",                // a lamp behind a picture on the wall map
            // ---- 4 eagles
            EagleWake = "quest/eagle_wake",            // stone eyes open
            EagleFeed = "quest/ash_in",            // ash flies in
            EagleWings = "quest/eagle_wings",          // the wings rise a little
            EagleFull = "quest/eagle_full",            // full, it holds out the feather
            FeatherTake = "quest/feather",
            // ---- 5 the desk
            DeskOpen = "quest/desk_open", DeskSlot = "quest/desk_slot",
            WallGrind = "quest/wall_grind",            // the wall in the vault grinds open, heard through the whole house (2D, 6 s)
            Lever = "quest/lever",                     // one of the two levers
            LampGreen = "quest/lamp_green",         // the lamp over the blast door changes
            BlastDoor = "quest/blast_door",            // the blast door opens (5 s)
            // ---- 6 the oath
            LanternStone = "quest/oath_begin",      // the lantern goes onto the stone, the braziers wake
            BrazierLight = "quest/brazier_light",
            BrazierBurn = "quest/brazier_burn",        // (loop) alight and well
            BrazierDying = "quest/brazier_low",      // (loop) somebody is putting it out: a warning
            BrazierOut = "quest/brazier_out", OathDone = "quest/oath_done", OathFailed = "quest/oath_failed",
            // ---- 7 the night of the fire
            Era1814 = "quest/era_1814",             // the night turns back (2D)
            FountainGurgle = "quest/valve_gurgle",  // (loop) the valve that works now
            FountainBurst = "quest/valve_burst",    // it is hit, water comes
            Douse = "quest/douse",                  // the water goes over him
            StandardPlant = "quest/standard_plant",
            StandardBurn = "quest/standard_loop",      // (loop) calls the dead
            StandardPull = "quest/standard_pull",
            SkyClears = "quest/dawn",            // (2D) after the General
            EmberReady = "quest/ember_ready", EmberWave = "quest/ember",
            // ---- traps
            ChandelierFall = "wh/chandelier_fall",  // lets go, falls, hits the floor (0.9 s until it hits)
            ChandelierWinch = "wh/chandelier_winch",// (loop) goes up again
            // ---- special undead
            DetailStep = "wh/detail_step", DetailRadio = "wh/detail_radio",
            DetailPlate = "wh/detail_plate",        // a bullet in the vest
            DetailBreak = "wh/detail_break",        // the vest breaks: now he is open
            BursterHiss = "wh/burster_hiss",        // (loop) pitch 1 at rest, up to 1.8 close to bursting
            BursterFuse = "wh/burster_fuse",        // about to burst: faster and faster (1.2 s)
            BursterBurst = "wh/burster_burst",
            BursterGas = "wh/burster_gas",          // (loop) the cloud
            WailerHum = "wh/wailer_hum",            // heard before she is seen
            WailerBreath = "wh/wailer_breath",      // breathes in (1.5 s, Wh.BreathIn)
            WailerScream = "wh/wailer_scream",
            WailerChoke = "wh/wailer_choke",        // hit while she breathes in
            LampBurst = "wh/lamp_burst",
            LampsBack = "wh/lamps_back",            // they catch again: one quiet sound for the whole group (1.2 s)
            // ---- every boss
            BossVanish = "wh/boss_vanish",          // falls into soot (0.5 s)
            BossAppear = "wh/boss_appear",          // soot and embers gather where he will step out: a warning (0.9 s)
            // ---- THE BUTLER
            ButlerComes = "wh/butler_comes", ButlerStep = "wh/butler_step", ButlerVoice = "wh/butler_voice",
            ButlerWarn = "wh/butler_warn",          // before every blow (0.7 s)
            ButlerBlow = "wh/butler_blow",
            TrayBlock = "wh/tray_block",            // a bullet on the tray: it rings
            TrayThrow = "wh/tray_throw",
            TrayFly = "wh/tray_fly",                // (loop) follows the tray
            TrayCatch = "wh/tray_catch",
            ButlerBell = "wh/butler_bell",          // calls waiters
            ButlerOpen = "wh/butler_open",          // without his tray: shoot now
            ButlerDeath = "wh/butler_death", ButlerPart = "wh/butler_part",
            TrayKnocked = "wh/tray_knocked",        // shot out of his hands: heavy metal, spinning on the floor
            ButlerSlam = "wh/butler_slam",          // the tray with both hands on the floor
            // ---- THE GARDENER
            GardenerComes = "wh/gardener_comes", GardenerStep = "wh/gardener_step", GardenerVoice = "wh/gardener_voice",
            GardenerDrag = "wh/gardener_drag",      // (loop) the sack
            GardenerWarn = "wh/gardener_warn",      // the shears open (0.7 s)
            GardenerShears = "wh/gardener_shears",  // and close
            RootsWarn = "wh/roots_warn",            // the ground works where they will come (0.8 s)
            Roots = "wh/roots",
            GardenerDeath = "wh/gardener_death", GardenerPart = "wh/gardener_part",
            GardenerGround = "wh/gardener_ground",  // the shears rammed into the ground, stuck
            GardenerFurrow = "wh/gardener_furrow",  // the ground tears open in a line away from him (1 s)
            // ---- THE GENERAL
            GeneralComes = "wh/general_comes", GeneralStep = "wh/general_step", GeneralVoice = "wh/general_voice",
            GeneralFire = "wh/general_fire",        // (loop) his coat of fire
            GeneralDeflect = "wh/general_deflect",  // the fire takes a bullet
            GeneralWarn = "wh/general_warn",        // the sabre goes back and sings (0.7 s)
            GeneralSabre = "wh/general_sabre",
            GeneralSteam = "wh/general_steam",      // near the fountain
            GeneralDoused = "wh/general_doused",    // open for 8 seconds
            GeneralRelight = "wh/general_relight",  // the coat takes fire again
            GeneralDeath = "wh/general_death", GeneralPart = "wh/general_part",
            GeneralLunge = "wh/general_lunge",      // five metres with the sabre ahead (0.6 s)
            GeneralBrand = "wh/general_brand",      // a handful of fire in the air (0.9 s)
            BrandLands = "wh/brand_lands",          // then Cues.FireLoop
            GeneralSlam = "wh/general_slam",        // the sabre into the ground, a wave of embers
            GeneralBurnt = "wh/general_burnt",      // the fire leaves him, he falls to a knee (2.5 s)
            // ---- the ruin. Loops for things that stand there
            PaneWind = "wh/pane_wind",              // (loop) wind through a broken window, sings and stops
            Curtain = "wh/curtain",                 // (loop) a curtain that blows into the room
            Drip = "wh/drip",                       // (loop) a leak into a puddle
            BarrelFire = "wh/barrel_fire",          // (loop) fire in an oil barrel, hollow
            Sparks = "wh/sparks",                   // a torn cable, now and then
            PlasterFall = "wh/plaster_fall",        // a piece of ceiling comes down
            LampSwing = "wh/lamp_swing",            // (loop) a lamp or chandelier swings on its chain
            EngineStart = "wh/engine_start",        // the generator: three coughs of the starter at 0, 0.4 and 0.75 s, at 1.07 s it catches, runs up and settles (7 s; the bed of the bunker goes on from there)
            HouseSiren = "wh/house_siren",          // the old siren on the roof turns once, wound up by hand: up, a breath on the top, down (7 s)
            // ---- scares that belong to something one can see. Never as loud as a warning. Whoever plays one sets HouseMood.LastScare
            ScareShadow = "wh/scare_shadow",        // something passed at the edge: a breath of low strings (2D)
            ScareHands = "wh/scare_hands",          // hands through a gap, nails on wood
            ScareDoor = "wh/scare_door",            // a door shuts, far off
            ScareKnock = "wh/scare_knock",          // three knocks in the wall
            ScareBreath = "wh/scare_breath",        // somebody breathes behind the wall paper
            ScareScratch = "wh/scare_scratch",      // nails along the inside of the wall
            ScareRun = "wh/scare_run",              // bare feet run across the floor above
            ScareFall = "wh/scare_fall",            // something falls over in the next room
            Dread = "wh/dread",                     // everything goes quiet before hounds or a boss (2D, 4 s; with HouseMood.Hold)
            // ---- how an event starts (2D, 3 to 5 s) and goes on (loop, 2D). All end with EventOver
            Blackout = "wh/blackout", BlackoutLoop = "wh/blackout_loop", Siege = "wh/siege", SiegeLoop = "wh/siege_loop", Whiteout = "wh/whiteout", WhiteoutLoop = "wh/whiteout_loop",
            DinnerBell = "wh/dinner_bell", DinnerLoop = "wh/dinner_loop", EventOver = "wh/event_over",
            Wave = "wh/wave",                       // the next wave of a Blackout is on its way: a low swell (2D, 2.5 s)
            // ---- the round before or the moment before a boss: far off, in the house (2D, about 4 s)
            BossNears = "wh/boss_nears",             // 7 s before one enters by himself, at the place, 2.5 m high: a servants' bell in the wall, chandelier glass, a held breath (6 s)
            ButlerDrinks = "wh/butler_drinks",      // a waiter brings him wine and it heals him (1 s)
            GardenerHedge = "wh/gardener_hedge",    // a wall of roots grows across the room (1.2 s)
            ButlerNear = "wh/butler_near", GardenerNear = "wh/gardener_near", GeneralNear = "wh/general_near",
            // ---- the Forge, second step (WeaponDef stays, the shot gets one of these on top)
            ForgeAgain = "wh/forge_again",          // the second time in the fire: longer, white hot (as long as zm/forge)
            ForgeDraw = "wh/forge_draw",            // the effect is drawn: four signs run past and one stays (2 s)
            ShotFire = "wh/shot_fire", ShotLightning = "wh/shot_lightning", ShotFrost = "wh/shot_frost", ShotBurst = "wh/shot_burst",    // where the effect strikes
            FrostBreak = "wh/frost_break",          // a frozen one falls to pieces
            // ---- Good Boy: a real, friendly dog, nothing of the hounds in him
            CollarTake = "quest/collar", BowlSet = "quest/bowl_down", BoyComes = "quest/boy_come", BoyBark = "quest/boy_bark", BoyPant = "quest/boy_pant",     // pant: (loop)
            BoyGrowl = "quest/boy_growl", BoyBite = "quest/boy_bite", BoyDig = "quest/boy_dig", BoyWhine = "quest/boy_whine", BoySleep = "quest/boy_sleep",
            // ---- The Last Dance. Each box alone has one voice of the waltz: quest/box_1 the tune, box_2 the step, box_3 the answer (loops, faint)
            BoxWind = "quest/box_wind", Box1 = "quest/box_1", Box2 = "quest/box_2", Box3 = "quest/box_3",
            Waltz = "quest/waltz",                  // all three and more, through the whole house (2D, about 60 s; the dance is its first ten seconds)
            DanceEnd = "quest/dance_end",
            // ---- Eyes in the paintings
            EyeMove = "quest/eye_move", EyeBurst = "quest/eye_burst", PaintingOpens = "quest/painting_open";

        /// <summary>The twelve bells of the switchboard, quest/bell_0 to _11, told apart by what they are and not by their pitch: 0 church, 1 ship, 2 sleigh, 3 bicycle, 4 cow, 5 shop door, 6 school hand bell, 7 long case clock, 8 fire engine, 9 hotel desk, 10 boxing ring, 11 wind chimes.</summary>
        public static string Bell(int i) => Bells[i];
        /// <summary>The same bell as the telephone brings it: quest/line_0 to _11.</summary>
        public static string BellOnTheLine(int i) => Line[i];
        static readonly string[] Bells = Twelve("quest/bell_"), Line = Twelve("quest/line_");
        static string[] Twelve(string s) { var a = new string[12]; for (var i = 0; i < 12; i++) a[i] = s + i; return a; }

        /// <summary>Music of the map. It chooses by itself: from the round, from HudState.Boss.Name and from HouseMood. Nobody has to play these.</summary>
        public const string MusicHouse = "music/wh_house", MusicButler = "music/wh_butler", MusicGardener = "music/wh_gardener", MusicGeneral = "music/wh_general", MusicFinale = "music/wh_finale", MusicMorning = "music/wh_morning";
        /// <summary>Seconds the sounds are made for.</summary>
        public const float BreathIn = 1.5f, BlowWarning = 0.7f, RootsWarning = 0.8f, Fuse = 1.2f, ChandelierDrop = 0.9f;
    }

    /// <summary>What kind of night it is in the White House. ZmEra sets it, sound (and light, if it likes) follows.</summary>
    public static class HouseMood
    {
        public enum Kind { Gala, Fire1814, Morning }
        public static Kind Now;
        /// <summary>The round's event. Whoever starts one sets it and sets it back; the rooms' ambience and the music follow, the start and the end have cues of their own.</summary>
        public enum Event { None, Blackout, Siege, Whiteout, DinnerBell }
        public static Event Happening;
        /// <summary>Time.time of the last scare. Nobody scares again before 12 s are over, and nobody while Holding.</summary>
        public static float LastScare = -99f;
        public static bool MayScare => Time.time - LastScare > 12f && !Holding && HudState.Boss.Name == null;
        /// <summary>The house holds its breath: ambience and music sink away and come back when the seconds are over. Before hounds and bosses, together with WhCues.Dread.</summary>
        public static void Hold(float seconds) => HoldUntil = Time.time + seconds;
        public static float HoldUntil = -99f; public static bool Holding => Time.time < HoldUntil;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Clear();
        /// <summary>A new night. MapInfo calls it.</summary>
        public static void Clear() { Now = Kind.Gala; Happening = Event.None; LastScare = HoldUntil = -99f; }
    }
}
