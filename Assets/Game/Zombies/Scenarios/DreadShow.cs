using System;
using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Every piece of the living ruin in a real room, and every fright as a strip of pictures.
    ///   app.py play DreadShow .swarm/show --seconds 400 -- -hsDread $PWD/.swarm/dread.bundle [-hsOnly fire,pane] [-hsPower 1]
    /// </summary>
    public class DreadShow : DreadStage
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; yield return Quiet();
            // ---- things that stand there: a still after three seconds, a second one 0.7 s later, so that one sees what moved
            yield return Look("fire", () => { Put("BarrelFire", -5.2f, 0, 9.2f); Put("EmberHeap", -3.2f, 0, 8.4f); Stand(-1.4f, 0, 5.2f, -42, 8); }); yield return Look("window", () => { Put("CurtainTorn", -19, 0, -10.8f); Put("SnowIn", -19, 0.8f, -10.75f); Put("MoonBeam", -19, 2.2f, -10.8f); Stand(-17.2f, 0, -5.6f, 200, 4); });
            yield return Look("windowside", () => { Put("CurtainTorn", -19, 0, -10.8f); Put("SnowIn", -19, 0.8f, -10.75f); Put("MoonBeam", -19, 2.2f, -10.8f); Stand(-15.2f, 0, -9.4f, 268, 4); }); yield return Look("lampswing", () => { Put("LampSwing", 45, -2.42f, -1); Stand(41.6f, Deep, 1.4f, 125, -2); });
            yield return Look("lampdying", () => { Put("LampDying", -47.5f, 2.78f, -2, 90); Put("CableSparks", -50.4f, 2.78f, -1.2f); Put("Papers", -46.6f, Low, -2); Stand(-42.4f, Low, -2, 270, 2); }); yield return Look("beam", () => { Put("EmberBeam", -10.4f, 0, -6.4f, 28); Put("AshRoom", -10, 0, -6); Put("SmokeThin", -8.2f, 0, -8.6f); Stand(-7.6f, 0, -3, 212, 10); });
            yield return Look("candles", () => { Put("CandleHeap", 1.6f, 0, -8.4f); Put("SheetBody", 0.2f, 0, -8.6f, 80); Put("SheetBody", 0.1f, 0, -7.4f, 84); Put("Flies", 0.2f, 0.2f, -8.6f); Stand(1.4f, 0, -5.2f, 188, 22); }); yield return Look("drip", () => { Put("Drip", 26, Deep, -4, 0, 1, 3.15f); Stand(28.4f, Deep, -4, 270, 14); });
            yield return Look("dust", () => { Put("DustRoom", 19, 0, -4); Put("BarrelFire", 16, 0, 1); Stand(21.6f, 0, 2.4f, 210, 0); }); yield return Look("plastic", () => { Put("PlasticSheet", -9.8f, 0, 0.5f, 90); Stand(-6.8f, 0, 0.5f, 270, 0); }); yield return Look("shapes", () => { Put("SheetStanding", -6, Up, 0.9f, 80); Put("SheetStanding", -8.4f, Up, 0, 95); Put("SheetedMoves", -4.4f, Up, -0.5f, 30); Put("BarrelFire", -14, Up, 0.5f); Stand(1, Up, 0.5f, 270, 0); });
            yield return Look("snow", () => Stand(0, 0, -14.6f, 190, -4)); yield return Look("snowfrominside", () => Stand(-19, 0, -8.8f, 180, -6));
            // ---- frights
            yield return Fright("pane", () => { Put("ShadowPane", -53.82f, Low, -2, 90); Stand(-47.6f, Low, -2, 270); }, 14, 0.42f); yield return Fright("hands", () => { Put("WallHands", 30, Deep, -5.42f, 0); Stand(30.6f, Deep, -2.9f, 190, 4); }, 12, 0.38f);
            yield return Fright("door", () => { Put("DoorAjar", -53.82f, Low, -2, 90); Stand(-48.4f, Low, -2, 270); }, 10, 0.36f); yield return Fright("sheet_breath", () => { Put("SheetBody", -18.4f, 0, 0.1f, 90); Stand(-17.6f, 0, -1.7f, 340, 30); }, 8, 0.6f);
            yield return Fright("figure", () => { M.Zones.Open("dining"); Stand(12.4f, 0, 0.5f, 270); }, 12, 0.33f); yield return Fright("crossing", () => Stand(12.6f, 0, 0.5f, 270), 14, 0.2f); yield return Fright("window", () => Stand(-19, 0, -7.6f, 180), 16, 0.4f); yield return Fright("steps", () => Stand(0, 0, 8.6f, 180, -24), 8, 0.2f);
            yield return Fright("chair", () => { Put("ChairRocks", 9, Up, -8.6f, 20); Put("HorseRocks", 7.6f, Up, -7.4f, 60); Stand(8.8f, Up, -4.4f, 184, 10); }, 8, 0.3f); yield return Fright("coats", () => { for (var i = 0; i < 4; i++) Put("CoatsSwing", 44 + (i % 2) * 0.3f, Low, 8.6f - i * 1.4f, 0); Stand(44, Low, 2.2f, 0); }, 10, 0.35f);
            yield return Fright("edge", () => { M.Zones.Open("east_room"); Stand(16.6f, 0, -3.2f, 98, -34); }, 14, 0.36f); yield return Fright("front_door", () => { Put("DoorPlanks", 0, 0, 10.6f, 180); Stand(1.2f, 0, 5.4f, -10, 0); }, 14, 0.24f); yield return Fright("moved", () => { Put("SheetedMoves", -4.4f, Up, -0.5f, 200); Put("ChairTurns", -3, Up, 1.2f, 180); Stand(0, Up, 0.5f, 90); }, 2, 0.2f);
            if (Wants("painting")) { Clear(); Put("PaintingTurns", 5.2f, 1.9f, -1.33f, 0); Stand(5.2f, 0, 1.7f, 180); yield return new WaitForSeconds(1.5f); T.Shot("painting_before", Eye, 1280, 828); Stand(5.2f, 0, 1.7f, 0); yield return null; T.Expect(D.Do("painting"), "the painting changes behind his back"); yield return new WaitForSeconds(1.2f); Stand(5.2f, 0, 1.7f, 180); yield return new WaitForSeconds(0.6f); T.Shot("painting_after", Eye, 1280, 828); }
            if (Wants("chandelier")) { Clear(); Stand(0, 0, 9.8f, 180, -14); yield return new WaitForSeconds(1); T.Log($"{D.Push(Eye.transform.position, 14, 1)} chandeliers swing"); yield return new WaitForSeconds(2.5f); yield return Strip("chandelier", 8, 0.35f); }
            if (Wants("whiteout")) { Clear(); Stand(12.6f, 0, 0.5f, 270); yield return new WaitForSeconds(1); HouseMood.Happening = HouseMood.Event.Whiteout; yield return Strip("whiteout_in", 8, 0.5f); T.Shot("whiteout_hall", Eye); Stand(0, 0, -14.6f, 190); yield return new WaitForSeconds(1); T.Shot("whiteout_lawn", Eye); HouseMood.Happening = HouseMood.Event.None; yield return Strip("whiteout_out", 8, 0.7f); }
        }
        void Clear() { foreach (var p in DreadPiece.All.ToArray()) UnityEngine.Object.Destroy(p.gameObject); }
        IEnumerator Look(string name, Action set) { if (!Wants(name)) yield break; Clear(); yield return null; set(); yield return new WaitForSeconds(3f); T.Shot(name + "_a", Eye, 1280, 828); yield return new WaitForSeconds(0.7f); T.Shot(name + "_b", Eye, 1280, 828); }
        IEnumerator Fright(string name, Action set, int frames, float gap)
        {
            if (!Wants(name)) yield break; Clear(); while (D.Busy) yield return null; yield return null; set(); yield return new WaitForSeconds(2.5f); var done = false; for (var i = 0; i < 60 && !done; i++) { done = D.Do(name); if (!done) yield return null; } T.Expect(done, $"{name} finds a place"); if (!done) { T.Shot(name + "_noplace", Eye, 1280, 828); yield break; } yield return Strip(name, frames, gap); T.Log($"{name} at {D.LastSpot}"); var end = Time.time + 25; while (D.Busy && Time.time < end) yield return null;
        }
    }
}
