using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A night as ZmNight plays it, with pictures of what its player sees: two in each round, as soon as somebody is in view, and one in every part of the map he comes to. For a look at a finished game: is anything missing, pink, white or blurred while it is really played? A picture taken during an event has its name (a Blackout is meant to be dark).
    /// python3 -I Tools/app.py play NightAlbum .swarm/album --seconds 900 -- -hsMap ZM_WhiteHouse -hsShop normal -hsRounds 12 -hsSeed 1 -hsTier 3
    /// </summary>
    public class NightAlbum : ZmNight
    {
        public override IEnumerator Run(ScenarioRunner t) { var album = t.StartCoroutine(Pictures(t)); yield return base.Run(t); if (album != null) t.StopCoroutine(album); }

        static IEnumerator Pictures(ScenarioRunner t)
        {
            while (!ZombiesMode.Current || !ZombiesMode.Current.Hero || ZombiesMode.Current.Phase != MatchPhase.Playing) yield return null; var m = ZombiesMode.Current; var me = m.Hero; var round = 0; var since = 0f; var taken = 0; var been = new HashSet<string>(); var here = ""; var came = 0f;
            void Take(string name)
            {
                // Fog and light probes come in over several pictures, and nothing is drawn between two of them.
                for (var i = 0; i < 4; i++) if (Local.View) Capture.Render(Local.View, 640, 414, false); t.Shot(name);
            }
            while (m && m.Phase == MatchPhase.Playing)
            {
                if (m.Round != round) { round = m.Round; since = Time.time; taken = 0; }
                if (m.HeroZone != here) { here = m.HeroZone; came = Time.time; }
                if (!string.IsNullOrEmpty(here) && !been.Contains(here) && Time.time - came > 1.5f) { been.Add(here); t.AtFrameEnd(() => Take($"zone_{been.Count:00}_{here}")); }
                else if (taken < 2 && Time.time - since > 8 + taken * 22) { var seen = m.Undead.Alive.Count(z => z.IsAlive && (z.BodyCenter - me.EyePosition).magnitude < 14 && Vector3.Angle(z.BodyCenter - me.EyePosition, me.AimDirection) < 38 && NightHands.Sees(me, z)); if (seen >= (Time.time - since > 45 ? 1 : 3)) { taken++; var name = $"round_{round:00}_{taken}{(m.Events.Now is { } e ? "_" + e.Id : "")}"; t.AtFrameEnd(() => Take(name)); } }
                yield return null;
            }
        }
    }
}
