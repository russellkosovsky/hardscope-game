using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One film of everything on HIGHLINE that moves by itself: the loose sheet and the pennants, nets, the crossing under the gap, birds and the skyline, the lamps on the crane. u.py play HighlineWind .swarm/w --seconds 60</summary>
    public class HighlineWind : Scenario
    {
        public override string Scene => "MP_Highline";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var shots = new (Vector3 from, Vector3 at, float fov, float time)[] { (new(-6.4f, 5.9f, 10.0f), new(-17.6f, 9.2f, 0.4f), 46, 4), (new(-20.4f, 1.7f, -13.2f), new(-14.8f, 1.9f, -16f), 60, 4), (new(0.4f, 1.7f, -13.3f), new(0, -128, -160), 26, 6), (new(-2.5f, 1.7f, 13.2f), new(4, -14, 74), 58, 4), (new(-9f, 1.7f, 2.2f), new(-4f, 26, 1), 62, 4) };
            var cam = Reel.Eye(shots[0].from, shots[0].at, shots[0].fov); yield return new WaitForSeconds(0.5f); var film = t.Film("W01", "Highline: wind, traffic, birds", cam: cam);
            foreach (var s in shots) { var side = Vector3.Cross(Vector3.up, s.at - s.from).normalized * 0.5f; for (var end = Time.time + s.time; Time.time < end;) { cam.Aim(s.from + side * ((end - Time.time) / s.time - 0.5f), s.at, s.fov); yield return null; } }
            film.Cut(); yield return new WaitForSeconds(0.5f);
        }
    }
}
