using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The best moments of the dread where they really happen: in the dressed house, with the pieces the scene has. One short film each; look at them with Tools/review/film sheet [film] [jpg] 8.
    ///   app.py play DreadFilm .swarm/films --seconds 600 [-- -hsOnly hands,figure] [-hsPower 1]
    /// </summary>
    public class DreadFilm : DreadStage
    {
        int _n;
        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; yield return Quiet(); foreach (var g in M.Gates.ToList()) if (!g.Zones.Contains("lawn")) g.Open(H.transform.position); yield return new WaitForSeconds(2.5f); T.Log($"{DreadPiece.All.Count} pieces in the scene: " + string.Join(", ", DreadPiece.All.GroupBy(p => p.what).Select(g => $"{g.Count()} {g.Key}")));
            yield return At("hands", "Hands through the wall", DreadPiece.What.Hands, 2.6f, 5.5f); yield return At("pane", "A shadow behind frosted glass", DreadPiece.What.Pane, 5f, 8f); yield return At("door", "A door that opens by itself, and shuts", DreadPiece.What.Door, 4.5f, 5f); yield return At("front_door", "Something outside wants in", DreadPiece.What.Planks, 5.5f, 5.5f); yield return At("sheet_breath", "One of them breathes", DreadPiece.What.Body, 2.2f, 7f); yield return At("chair", "Who sat here?", DreadPiece.What.Chair, 3.6f, 6f); yield return At("coats", "Somebody walks behind the coats", DreadPiece.What.Coats, 4.5f, 6f); yield return At("candles", "Blown out by nobody", DreadPiece.What.Candles, 2.6f, 4f);
            yield return From("figure", "Somebody at the end of the hall", 6f, (12.6f, 0, 0.5f, 270), (6, Up, 0.5f, 270), (-2, Up, 0.5f, 90), (-42, Low, -2, 270)); yield return From("crossing", "Somebody runs across", 4.5f, (12.6f, 0, 0.5f, 270), (-12.6f, 0, 0.5f, 90), (-41.4f, Low, -2, 270)); yield return From("window", "Somebody passes outside", 7f, (-22.4f, 0, -7.4f, 180), (-15.6f, 0, -7.4f, 180), (22.4f, 0, -7.4f, 180), (15.6f, 0, -7.4f, 180), (-60, Low, 4, 270), (56, Low, -5, 90)); yield return From("edge", "Somebody looks down through the hole", 7f, (17.2f, 0, -3.4f, 95), (20, 0, 0.4f, 180), (23, 0, -3.4f, 270), (-20.4f, 0, 3.4f, 0));
            yield return From("steps", "Feet on the floor above", 4.5f, (0, 0, 9, 180)); yield return From("lamps_behind", "The lamps go out behind you", 8f, (30, Deep, -4, 90), (-26, Deep, -6, 270));
            if (Wants("painting") && Find(DreadPiece.What.Painting, 2.8f)) { yield return Clip("painting", "She was in it a moment ago", 1.5f); var yaw = H.transform.eulerAngles.y; var at = H.transform.position; Stand(at.x, at.y, at.z, yaw + 180); yield return null; T.Expect(D.Do("painting"), "painting changes"); yield return new WaitForSeconds(0.5f); Stand(at.x, at.y, at.z, yaw); yield return Clip("painting_after", "and now she is not", 3f); }
            if (Wants("boss")) { Stand(0, 0, 9.6f, 180, -8); yield return new WaitForSeconds(1.5f); D.Push(Eye.transform.position, 16f, 1f); D.Sink(4f, 1.1f); yield return Clip("boss", "Before the Butler: the lamps begin to swing", 7f); }
            if (Wants("whiteout")) { Stand(12.6f, 0, 0.5f, 270); yield return new WaitForSeconds(1f); HouseMood.Happening = HouseMood.Event.Whiteout; yield return Clip("whiteout", "The storm comes into the house", 7f); HouseMood.Happening = HouseMood.Event.None; yield return new WaitForSeconds(6f); }
        }
        IEnumerator Clip(string name, string title, float seconds) { yield return T.Film($"D{++_n:00}_{name}", title, seconds, Eye); }

        DreadPiece _at;
        /// <summary>Puts him before one of these, where there is floor and nothing in between.</summary>
        bool Find(DreadPiece.What what, float away)
        {
            foreach (var p in DreadPiece.All.Where(p => p.what == what)) foreach (var k in new[] { 1f, 0.8f, 1.25f, 0.6f }) for (var turn = 0; turn < 5; turn++)
            {
                var way = Quaternion.Euler(0, new[] { 0, 20, -20, 40, -40 }[turn] + (what is DreadPiece.What.Body or DreadPiece.What.Chair or DreadPiece.What.Candles or DreadPiece.What.Coats ? turn * 72 : 0), 0) * p.transform.forward; if (!NavMesh.SamplePosition(p.transform.position + way * (away * k), out var hit, 0.6f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - p.transform.position.y) > 1f) continue; var eye = hit.position + Vector3.up * 1.68f; var aim = what == DreadPiece.What.Coats ? p.Over : p.Middle + p.transform.forward * 0.3f; if (Physics.Linecast(eye, aim, Layers.SightMask, QueryTriggerInteraction.Ignore)) continue;
                H.Teleport(hit.position, 0); H.Aim(p.Middle); _at = p; return true;
            }
            return false;
        }
        IEnumerator At(string kind, string title, DreadPiece.What what, float away, float seconds)
        {
            if (!Wants(kind)) yield break; if (!Find(what, away)) { T.Fail($"{kind}: no piece of this kind can be stood before ({DreadPiece.All.Count(p => p.what == what)} in the scene)"); yield break; } yield return new WaitForSeconds(2f); while (D.Busy) yield return null; yield return Go(kind, title, seconds);
        }
        IEnumerator From(string kind, string title, float seconds, params (float x, float y, float z, float yaw)[] stands)
        {
            if (!Wants(kind)) yield break; foreach (var s in stands) { Stand(s.x, s.y, s.z, s.yaw, kind == "edge" ? -34 : kind == "steps" ? -22 : 0); yield return new WaitForSeconds(2f); while (D.Busy) yield return null; for (var i = 0; i < 40; i++) { if (D.Do(kind)) { T.Log($"{kind} at {D.LastSpot}, seen from {H.transform.position}"); yield return Clip(kind, title, seconds); yield break; } yield return null; } } T.Fail($"{kind}: no place from {stands.Length} stands");
        }
        IEnumerator Go(string kind, string title, float seconds) { for (var i = 0; i < 40; i++) { if (D.Do(kind)) { T.Log($"{kind} at {D.LastSpot}, seen from {H.transform.position}"); yield return Clip(kind, title, seconds); yield break; } yield return null; } T.Fail($"{kind}: does not want to at {_at.transform.position}"); }
    }
}
