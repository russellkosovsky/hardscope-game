using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>
    /// Who wins when somebody on a trackpad meets a bot? The real player prefab and the real trackpad code, worked by synthetic fingers with a person's limits (the trackpad module's Marksman), against one bot,
    /// over and over at 14 to 38 m, both alert at the same moment. "average" sees later and flicks more loosely than "experienced". A match is harder than a duel (backs, corners, numbers), so an even match needs duels won a little more often than lost.
    /// </summary>
    public class PadDuel : Scenario
    {
        static int Rounds => int.Parse(ScenarioRunner.Arg("-hsRounds", "40")); public override string Scene => "MP_Outpost";
        /// <summary>Other places and other luck. 40 rounds with one gun are three to four minutes of game; for more duels start again with another seed.</summary>
        static int Seed => int.Parse(ScenarioRunner.Arg("-hsSeed", "11"));
        PlayerActor _p; DuelHand _h; Keyboard _kb; readonly List<(Vector3 a, Vector3 b)> _places = new(); static WaitForSeconds W(float s) => new(s);
        void Keys(params Key[] k) => InputSystem.QueueStateEvent(_kb, new KeyboardState(k));

        public override IEnumerator Run(ScenarioRunner t)
        {
            var data = GameSettings.Data; data.trackpadScheme = TrackpadScheme.TwoFinger; data.trackpadAssist = 2; data.quickscopeBuffer = 0.12f; data.autoSprint = true; GameSettings.Save(); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _kb = InputSystem.AddDevice<Keyboard>(); _kb.MakeCurrent(); Random.InitState(Seed); Places(); t.Expect(_places.Count >= 24, $"{_places.Count} pairs of places with a clear line"); if (_places.Count == 0) yield break;
            _p = Object.Instantiate(Resources.Load<GameObject>("Player")).GetComponent<PlayerActor>(); _p.Team = Team.Alpha; yield return null; var driver = HandDriver.Attach(5); driver.enabled = false; _h = driver.gameObject.AddComponent<DuelHand>(); _h.Hand = driver.Hand; Haptics.Current = new HapticTape();

            var who = ScenarioRunner.Arg("-hsHands", "new:Recruit,average:Recruit,average:Regular,average:Hardened,expert:Regular,expert:Hardened,expert:Veteran").Split(','); var guns = ScenarioRunner.Arg("-hsGuns", "longbow,carbine").Split(',');
            // Recoil help of the trackpad: 1 as new players get it, 0 as with a mouse; "0,1" fights the same duels with both.
            foreach (var help in ScenarioRunner.Arg("-hsRecoil", "1").Split(',')) { data.trackpadRecoil = int.Parse(help); foreach (var w in who) { var x = w.Split(':'); if (x[0] == "bots") yield return Bots(t, x[1], System.Enum.Parse<BotDifficulty>(x[2])); else foreach (var gun in guns) { _still = x[1] == "Range"; yield return Series(t, gun, System.Array.Find(Person.All, y => y.Name == x[0]), _still ? BotDifficulty.Recruit : System.Enum.Parse<BotDifficulty>(x[1])); } } }
        }

        /// <summary>Spots of the map that see each other at fighting distance.</summary>
        void Places()
        {
            var all = new List<Vector3>(); var w = BotWorld.Instance; foreach (var l in new[] { w.Lanes, w.Covers }) foreach (var s in l) all.Add(s.Position);
            for (var n = 0; n < 6000 && _places.Count < 40; n++)
            {
                var a = all[Random.Range(0, all.Count)]; var b = all[Random.Range(0, all.Count)]; var d = Vector3.Distance(a, b); if (d is < 14f or > 38f || Mathf.Abs(a.y - b.y) > 2.5f) continue; var used = false; foreach (var (x, y) in _places) used |= (x - a).sqrMagnitude < 4f && (y - b).sqrMagnitude < 4f; if (used) continue;
                if (BotSenses.Clear(a + Vector3.up * 1.6f, b + Vector3.up * 1.6f) && BotSenses.Clear(a + Vector3.up * 1.6f, b + Vector3.up * 0.9f) && BotSenses.Clear(a + Vector3.up * 0.9f, b + Vector3.up * 1.6f)) _places.Add((a, b));
            }
        }

        /// <summary>"Range": the target stands still and does not shoot, as on the training range where the owner's hand was measured.</summary>
        bool _still;
        IEnumerator Series(ScenarioRunner t, string gun, Person who, BotDifficulty level)
        {
            var bot = BotActor.Create(level.ToString(), Team.Bravo, BotTuning.Instance.For(level), BotPersona.Make(level.ToString(), BotStyle.Objective, 1), null); int won = 0, lost = 0, open = 0, shots = 0; var times = new List<float>(); var mine = new List<float>(); var theirs = new List<float>(); var guns = new[] { "carbine", "ak", "smg45", "smg9" };
            var first = -1f; void OnShot(ShotEvent e) { if (e.Shooter == bot && first < 0) first = Time.time; } GameEvents.ShotFired += OnShot;
            for (var r = 0; r < Rounds; r++)
            {
                var (a, b) = _places[r % _places.Count]; var line = b - a; var yaw = Mathf.Atan2(line.x, line.z) * Mathf.Rad2Deg; _h.Rest(); Keys(); bot.Despawn();
                _p.Spawn(a, yaw + Random.Range(5f, 22f) * (r % 2 == 0 ? 1 : -1), new Loadout { primary = gun, secondary = "p9", lethal = LethalType.None, tactical = TacticalType.None }); _p.SetFrozen(true); _p.Invulnerable = false;
                bot.Frozen = true; bot.Spawn(b, yaw + 180f + Random.Range(-28f, 28f), new Loadout { primary = guns[r % guns.Length], secondary = "p9", lethal = LethalType.None, tactical = TacticalType.None }, 0f); yield return W(1f);
                _p.SetFrozen(false); bot.Frozen = _still; bot.Brain.Reset(); first = -1f; _h.Fight(who, new Marksman(_h.Hand, TrackpadService.Instance.Aim, Seed * 1000 + r * 7), bot, WeaponCatalog.Get(gun)); var start = Time.time; var step = 0f;
                while (_p.IsAlive && bot.IsAlive && Time.time - start < (_still ? 20f : 12f))
                {
                    // The left hand: a person keeps shuffling sideways, not very cleverly.
                    if (Time.time > step) { step = Time.time + Random.Range(0.4f, 0.9f); var k = Random.value; if (k < 0.35f) Keys(); else Keys(k < 0.67f ? Key.A : Key.D); }
                    yield return null;
                }
                if (_p.IsAlive && bot.IsAlive) open++; else if (_p.IsAlive) { won++; times.Add(Time.time - start); } else lost++; shots += _h.Shots; if (_h.FirstShot > 0) mine.Add(_h.FirstShot - start); if (first > 0) theirs.Add(first - start); Keys();
            }
            GameEvents.ShotFired -= OnShot; _h.Rest(); t.Log($"DUEL {who.Name} hands, {gun}, recoil help {GameSettings.Data.trackpadRecoil}, against {(_still ? "a target" : level)}: won {won / (float)Mathf.Max(1, won + lost):P0} ({won} to {lost}, {open} open), {(won > 0 ? shots / (float)won : 0):0.0} shots a win, first shot {Mid(mine):0.00} s, the bot's {Mid(theirs):0.00} s");
            t.Log($"  hands: sights to shot {At(_h.SightsToShot, 0.25f):0.00} / {At(_h.SightsToShot, 0.5f):0.00} / {At(_h.SightsToShot, 0.75f):0.00} s, finger {At(_h.Finger, 0.5f):0} / {At(_h.Finger, 0.9f):0} / {At(_h.Finger, 0.99f):0} mm/s, view {At(_h.View, 0.5f):0} / {At(_h.View, 0.9f):0} / {At(_h.View, 0.99f):0} deg/s"); _h.SightsToShot.Clear(); _h.Finger.Clear(); _h.View.Clear(); Object.Destroy(bot.gameObject); yield return null;
        }
        static float At(List<float> l, float share) { if (l.Count == 0) return 0; l.Sort(); return l[Mathf.Min(l.Count - 1, (int)(l.Count * share))]; }
        /// <summary>The same duels, with a bot of these hands in the player's place: that is how TrackpadBalance's hands are fitted to the real ones.</summary>
        IEnumerator Bots(ScenarioRunner t, string hands, BotDifficulty level)
        {
            var skill = TrackpadBalance.Hands(hands); var a = BotActor.Create(hands, Team.Alpha, skill, BotPersona.Make(hands, BotStyle.Objective, 1), null); var b = BotActor.Create(level.ToString(), Team.Bravo, BotTuning.Instance.For(level), BotPersona.Make(level.ToString(), BotStyle.Objective, 1), null);
            foreach (var gun in new[] { "longbow", "carbine" })
            {
                int won = 0, lost = 0; var guns = new[] { "carbine", "ak", "smg45", "smg9" }; var sights = new List<float>(); var ads = -1f; void OnShot(ShotEvent e) { if (e.Shooter == a && ads >= 0) { sights.Add(Time.time - ads); ads = -2f; } } GameEvents.ShotFired += OnShot;
                for (var r = 0; r < Rounds; r++)
                {
                    var (x, y) = _places[r % _places.Count]; var line = y - x; var yaw = Mathf.Atan2(line.x, line.z) * Mathf.Rad2Deg; a.Despawn(); b.Despawn(); a.Frozen = b.Frozen = true;
                    a.Spawn(x, yaw + Random.Range(5f, 22f) * (r % 2 == 0 ? 1 : -1), new Loadout { primary = gun, secondary = "p9", lethal = LethalType.None, tactical = TacticalType.None }, 0f); b.Spawn(y, yaw + 180f + Random.Range(-28f, 28f), new Loadout { primary = guns[r % guns.Length], secondary = "p9", lethal = LethalType.None, tactical = TacticalType.None }, 0f); yield return W(1f);
                    a.Frozen = b.Frozen = false; a.Brain.Reset(); b.Brain.Reset(); var start = Time.time; while (a.IsAlive && b.IsAlive && Time.time - start < 12f) { if (a.Gun.Ads < 0.02f) ads = -1f; else if (ads == -1f) ads = Time.time; yield return null; }
                    if (a.IsAlive && !b.IsAlive) won++; else if (!a.IsAlive) lost++;
                }
                GameEvents.ShotFired -= OnShot; t.Log($"BOTS {hands} hands, {gun}, against {(_still ? "a target" : level)}: won {won / (float)Mathf.Max(1, won + lost):P0} ({won} to {lost}), sights to shot {At(sights, 0.25f):0.00} / {At(sights, 0.5f):0.00} / {At(sights, 0.75f):0.00} s");
            }
            Object.Destroy(a.gameObject); Object.Destroy(b.gameObject); yield return null;
        }
        static float Mid(List<float> l) { if (l.Count == 0) return 0; l.Sort(); return l[l.Count / 2]; }
    }
}
