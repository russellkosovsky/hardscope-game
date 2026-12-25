using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Notices the good ones. Turns kills into points, medals, XP and lifetime counters.</summary>
    public class MedalBook
    {
        const float MultiWindow = 4.5f;
        sealed class Record { public float LastKill = -99f; public int Multi, Streak; public Actor Nemesis; }
        static readonly Dictionary<string, (string title, int points)> Table = new()
        {
            ["headshot"] = ("HEADSHOT", 50), ["quickscope"] = ("QUICKSCOPE", 75), ["noscope"] = ("NO-SCOPE", 100), ["spin360"] = ("360", 150), ["collateral"] = ("COLLATERAL", 100), ["longshot"] = ("LONGSHOT", 50), ["pointblank"] = ("POINT BLANK", 25), ["wallbang"] = ("WALLBANG", 75),
            ["airborne"] = ("AIRBORNE", 50), ["slidekill"] = ("SLIDE KILL", 50), ["revenge"] = ("REVENGE", 25), ["buzzkill"] = ("BUZZKILL", 50), ["firstblood"] = ("FIRST BLOOD", 100), ["melee"] = ("UP CLOSE", 50), ["explosive"] = ("SHRAPNEL", 25), ["capture"] = ("FLAG TAKEN", 200), ["defend"] = ("DEFENDER", 50),
            ["multi2"] = ("DOUBLE KILL", 50), ["multi3"] = ("TRIPLE KILL", 100), ["multi4"] = ("QUAD KILL", 150), ["multi5"] = ("WRECKING CREW", 200), ["multi6"] = ("LANDSLIDE", 250), ["multi7"] = ("CATACLYSM", 300), ["multi8"] = ("LAST ONE STANDING", 400),
            ["streak5"] = ("HOT STREAK", 50), ["streak10"] = ("LOCKED IN", 100), ["streak15"] = ("UNTOUCHABLE", 150), ["streak20"] = ("FORCE OF NATURE", 200), ["streak25"] = ("EXTINCTION", 500)
        };
        readonly MultiplayerMatch _m; readonly Dictionary<Actor, Record> _records = new(); bool _blood;
        /// <summary>How many of each medal have been given out this match.</summary>
        public readonly Dictionary<string, int> Given = new();
        public MedalBook(MultiplayerMatch m) => _m = m;
        Record Of(Actor a) { if (!_records.TryGetValue(a, out var r)) _records[a] = r = new Record(); return r; }

        public void Award(Actor a, string id)
        {
            if (!a || !Table.TryGetValue(id, out var t)) return; Given[id] = Given.TryGetValue(id, out var n) ? n + 1 : 1;
            a.Stats.Score += t.points; if (a.IsLocalPlayer) GameSettings.Data.xp += t.points; GameEvents.RaiseMedal(a, id, t.title, t.points); _m.Net?.Medal(a, id);
        }
        /// <summary>Guest: the host has given the player on this Mac a medal. The points are in the score it sends.</summary>
        public void Show(Actor a, string id) { if (!Table.TryGetValue(id, out var t)) return; Given[id] = Given.TryGetValue(id, out var n) ? n + 1 : 1; GameSettings.Data.xp += t.points; GameEvents.RaiseMedal(a, id, t.title, t.points); }

        public void OnKill(in KillInfo k)
        {
            var dead = Of(k.Victim); var lost = dead.Streak; dead.Streak = 0; dead.Multi = 0; var a = k.Killer; if (!a || a == k.Victim) return; dead.Nemesis = a;
            if (k.Assister) _m.Score(k.Assister, 40, "ASSIST");
            _m.Score(a, (int)MultiplayerMatch.KillPoints, "KILL"); var r = Of(a); var f = k.Final; var w = f.Weapon; var sniper = w && w.IsSniper; bool Has(ShotFlags x) => (f.Flags & x) != 0;
            if (Streaks.IsNuke(w)) return; // everybody at once: the end of the match is medal enough
            if (!_blood) { _blood = true; Award(a, "firstblood"); }
            if (Streaks.Owns(w)) { } else if (f.Type == DamageType.Melee) Award(a, "melee"); else if (f.Type == DamageType.Explosion) Award(a, "explosive");
            else if (f.Type == DamageType.Bullet)
            {
                if (Has(ShotFlags.QuickScope)) Award(a, "quickscope"); if (Has(ShotFlags.NoScope)) Award(a, "noscope"); if (Has(ShotFlags.Spin360)) Award(a, "spin360"); if (Has(ShotFlags.Collateral)) Award(a, "collateral"); if (Has(ShotFlags.Wallbang)) Award(a, "wallbang");
                if (Has(ShotFlags.Airborne)) Award(a, "airborne"); if (Has(ShotFlags.Sliding)) Award(a, "slidekill"); if (k.Headshot) Award(a, "headshot"); if (f.Distance > (sniper ? 60f : 40f)) Award(a, "longshot"); else if (f.Distance < 2.5f) Award(a, "pointblank");
            }
            if (r.Nemesis == k.Victim) { r.Nemesis = null; Award(a, "revenge"); }
            if (lost >= 5) Award(a, "buzzkill");
            r.Multi = k.Time - r.LastKill < MultiWindow ? r.Multi + 1 : 1; r.LastKill = k.Time; if (r.Multi >= 2) Award(a, "multi" + Mathf.Min(8, r.Multi));
            // Kills made after dying (a last grenade) count, but do not start a new streak.
            if (a.IsAlive && ++r.Streak is 5 or 10 or 15 or 20 or 25) Award(a, "streak" + r.Streak);
            Count(k);
        }
        /// <summary>The player's own kills, for good.</summary>
        public void Count(in KillInfo k) { var a = k.Killer; if (!a || a == k.Victim || !a.IsLocalPlayer || Streaks.IsNuke(k.Final.Weapon)) return; var d = GameSettings.Data; d.totalKills++; if (k.Headshot) d.totalHeadshots++; if ((k.Final.Flags & ShotFlags.QuickScope) != 0) d.totalQuickscopes++; }
        /// <summary>Kills since the last death.</summary>
        public int StreakOf(Actor a) => a && _records.TryGetValue(a, out var r) ? r.Streak : 0;
    }
}
