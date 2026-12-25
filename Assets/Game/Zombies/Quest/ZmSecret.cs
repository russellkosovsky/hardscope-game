using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// THE HOUSE REMEMBERS: the secret of the White House, seven steps in three acts. This is the engine: it knows the places (ZmQuest markers), what the night has drawn (SecretPlan), how far it has come (SecretState), pays, and helps whoever is stuck.
    /// The steps are the *Part classes. There is no objective text, ever: the house itself says yes and no.
    /// A marker that is missing is replaced by a place nearby, and one broken step does not cost the player the night.
    /// </summary>
    public class ZmSecret : MonoBehaviour
    {
        public static ZmSecret Current { get; private set; }
        /// <summary>Not 0: the same night every time, for tests.</summary>
        public static int Seed;

        public ZombiesMode Mode { get; private set; }
        public SecretPlan Plan { get; private set; }
        public SecretState State { get; } = new();
        public QuestLantern Lantern { get; private set; }
        public QuestPortrait Portrait { get; private set; }
        public QuestEmber Ember { get; private set; }
        /// <summary>The wall of 1814 stands also when the secret sleeps: the floor behind it is baked as if it were not there.</summary>
        public QuestDoor Wall { get; private set; } public ZmBlastDoor Vault { get; private set; } /// <summary>The forgotten stair from the walled-in room up to the lawn. Opens when the oath is kept.</summary>
        public QuestDoor Stair { get; private set; }
        /// <summary>The house is only a house: levers and blast door work, everything else of the secret is not there.</summary>
        public static bool Asleep;
        /// <summary>The silver key and the feathers in the pocket.</summary>
        public bool Key; public int Feathers;
        /// <summary>A step has just been done.</summary>
        public event Action<SecretStep> Solved;
        readonly List<SecretPart> _parts = new(); readonly Dictionary<string, QuestMark> _marks = new(); readonly HashSet<string> _broken = new(); QuestHelp _help; public QuestHelp Help => _help; bool _down; int _round, _spare; public IReadOnlyList<SecretPart> Parts => _parts;
        public T Part<T>() where T : SecretPart { foreach (var p in _parts) if (p is T t) return t; return null; }

        /// <summary>The small ones, as many as the map has markers for.</summary>
        public IReadOnlyList<SmallSecret> Small => _small; readonly List<SmallSecret> _small = new(); public T Little<T>() where T : SmallSecret { foreach (var p in _small) if (p is T t) return t; return null; }

        /// <summary>Only on maps that have such markers.</summary>
        public static ZmSecret Create(ZombiesMode mode) => MapMarker.Find(MarkerType.ZmQuest).Count > 0 ? mode.gameObject.AddComponent<ZmSecret>() : null;

        void Awake() { Current = this; Mode = GetComponent<ZombiesMode>(); }
        void OnDestroy() { Portrait?.Close(); foreach (var p in _parts) try { p.Close(); } catch (Exception e) { Debug.LogException(e); } foreach (var p in _small) try { p.Close(); } catch (Exception e) { Debug.LogException(e); } if (Current == this) Current = null; }

        void Start()
        {
            Plan = SecretPlan.Draw(Seed != 0 ? Seed : UnityEngine.Random.Range(1, int.MaxValue)); foreach (var m in MapMarker.Find(MarkerType.ZmQuest)) _marks[m.id] = new QuestMark { Id = m.id, At = m.transform.position, Turn = m.transform.rotation, Size = m.size, Radius = m.radius, Zone = m.zone, Param = m.param, Of = m.transform };
            try { Vault = ZmBlastDoor.Create(this); } catch (Exception e) { Debug.LogException(e); } if (Has("oathexit")) Stair = QuestDoor.Make(this, Mark("oathexit"), true, "oath,lawn"); if (Asleep && !Has("ashdoor")) return; Wall = QuestDoor.Make(this, Mark("ashdoor", null, 7f), true, "vault"); if (Asleep) return;
            Lantern = QuestLantern.Create(this); Portrait = QuestPortrait.Create(this, Mark("portrait")); Ember = gameObject.AddComponent<QuestEmber>(); _help = new QuestHelp(this);
            foreach (var p in new SecretPart[] { new ClocksPart(), new HearthsPart(), new CallPart(), new EaglesPart(), new DeskPart(), new OathPart(), new GeneralPart() }) { p.S = this; _parts.Add(p); Try(p, p.Build); }
            foreach (var p in new SmallSecret[] { new EyesSecret(), new WaltzSecret(), new GoodBoySecret() }) { if (!Array.TrueForAll(p.Needs, Has)) continue; p.S = this; try { p.Build(); _small.Add(p); } catch (Exception e) { Debug.LogException(e); } }
        }

        // ---- Places ----

        public bool Has(string id) => _marks.TryGetValue(id, out var m) && m.Real;
        /// <summary>The place of a thing. Without a marker: a free piece of floor near another thing (or near where the hero began), looking at him.</summary>
        public QuestMark Mark(string id, string near = null, float away = 2.5f)
        {
            if (_marks.TryGetValue(id, out var m)) return m;
            Debug.LogWarning($"[Secret] the map has no marker \"{id}\": it stands somewhere near {near ?? "the start"}"); var hub = near != null && _marks.TryGetValue(near, out var n) ? n.At : Mode.HeroGround; var at = hub;
            for (var tries = 0; tries < 16; tries++) { _spare++; var p = hub + Quaternion.Euler(0f, _spare * 137.5f, 0f) * Vector3.forward * (away + 0.35f * (_spare % 9)); if (!NavMesh.SamplePosition(p, out var h, 1f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - hub.y) > 1f || Taken(h.position)) continue; at = h.position; break; }
            var to = Mode.HeroGround - at; to.y = 0f; return _marks[id] = new QuestMark { Id = id, At = at, Turn = to.sqrMagnitude > 0.1f ? Quaternion.LookRotation(to) : Quaternion.identity, Size = Vector3.one, Radius = 1f, Zone = "" };
        }
        bool Taken(Vector3 p) { foreach (var m in _marks.Values) if ((m.At - p).sqrMagnitude < 1.7f) return true; return false; }

        /// <summary>An object of the secret at a place, under the mode's world.</summary>
        public Transform Put(QuestMark m, string name) { var t = new GameObject("Quest " + name).transform; t.SetParent(Mode.WorldRoot, false); t.SetPositionAndRotation(m.At, m.Turn); return t; }

        /// <summary>Somebody has put a stove where a small thing stands: it comes out to its front until nothing covers it any more. size: of the thing.</summary>
        public void Free(QuestMark m, Vector3 size)
        {
            if (!m.Real) return; for (var i = 0; i < 16 && Physics.CheckBox(m.Point(0f, size.y * 0.5f + 0.03f, size.z * 0.5f), size * 0.48f, m.Turn, Layers.MoveMask, QueryTriggerInteraction.Ignore); i++) m.At += m.Out * 0.06f;
        }

        /// <summary>A small thing on a table that is not there (any more): it brings a plain little stand along, so that nothing ever hangs in the air. A small light of its own, so many metres above it, makes it stand out in a dark ruin; 0: none.</summary>
        public void Rest(QuestMark m, Transform thing, float glow = 0.4f, float lamp = 0.4f)
        {
            if (glow > 0f) QuestArt.Lamp(thing, new Vector3(0, lamp, 0.25f), new Color(1f, 0.8f, 0.55f), glow, 1f + lamp); if (!m.Real) return; var from = m.Point(0, 0.06f, 0.1f); if (!Physics.Raycast(from, Vector3.down, out var h, 2.5f, Layers.MoveMask, QueryTriggerInteraction.Ignore) || h.distance < 0.16f) return;
            var high = h.distance - 0.06f; QuestArt.Block(thing, "Board", PrimitiveType.Cube, new Vector3(0, -0.015f, 0.17f), new Vector3(0.52f, 0.03f, 0.36f), QuestArt.Wood); QuestArt.Block(thing, "Rail", PrimitiveType.Cube, new Vector3(0, -0.06f, 0.17f), new Vector3(0.46f, 0.07f, 0.3f), QuestArt.Wood * 0.8f); foreach (var x in new[] { -0.22f, 0.22f }) foreach (var z in new[] { 0.03f, 0.31f }) QuestArt.Block(thing, "Leg", PrimitiveType.Cube, new Vector3(x, -high / 2f, z), new Vector3(0.035f, high, 0.035f), QuestArt.Wood);
            QuestArt.Solid(thing, new Vector3(0, -high / 2f, 0.17f), new Vector3(0.52f, high, 0.36f));
        }

        // ---- The night ----

        /// <summary>A step is done: it pays, everybody hears it, and what follows from it opens.</summary>
        public void Finish(SecretStep s)
        {
            if (!State.Finish(s)) return;
            Mode.Earn(SecretState.PointsAStep, "Secret"); Services.Audio.Play2D("quest/step_done"); Services.Vfx.Shake(Mode.Hero.transform.position, 0.25f, 10f); Mode.Gloom.Sink(0f, 0.5f, 0.5f, 0.5f, 2.2f); Solved?.Invoke(s);
        }
        /// <summary>A small thing inside a step was right.</summary>
        public void Right(Vector3 at) { State.Progress(); Services.Audio.PlayAt("quest/right", at); }
        /// <summary>The house sighs. That is all it costs, except what the step itself takes.</summary>
        public void Wrong(Vector3 at) => Services.Audio.PlayAt("quest/sigh", at);

        /// <summary>What has just happened, in a few words: never what to do. after: seconds, so that it does not talk over the thing itself.</summary>
        public void Say(string what, string more = "", float after = 0f, AnnounceKind kind = AnnounceKind.Info) { if (after <= 0f) GameEvents.Announce(what, more, kind, Reading(what, more)); else StartCoroutine(Later(after, () => { if (Mode.Phase == MatchPhase.Playing) GameEvents.Announce(what, more, kind, Reading(what, more)); })); }
        /// <summary>The same, but only the first time in a night: later one knows it.</summary>
        public void Once(string what, string more, float after = 0f, AnnounceKind kind = AnnounceKind.Info) { if (_said.Add(what)) Say(what, more, after, kind); }
        readonly HashSet<string> _said = new();
        /// <summary>Somebody is fighting while he reads: a second to look up, then three words a second.</summary>
        static float Reading(string what, string more) { var n = 1; foreach (var c in what + " " + more) if (c == ' ') n++; return Mathf.Clamp(1.2f + n / 3f, 2.2f, 6.5f); }
        static System.Collections.IEnumerator Later(float seconds, Action then) { yield return new WaitForSeconds(seconds); then(); }

        void Update()
        {
            if (!Lantern || !Mode.Hero || Mode.Phase != MatchPhase.Playing) return;
            var dt = Time.deltaTime; var now = Time.time; if (dt <= 0f) return;
            State.Power = Mode.PowerOn; State.NewRound(Mode.Round); var fresh = Mode.Round != _round; _round = Mode.Round;
            var down = HudState.DownedLeft > 0f; var fell = down && !_down; _down = down; if (fell) Lantern.HeroDown();
            foreach (var p in _parts)
            {
                if (!p.Begun && State.Open(p.Step)) { p.Begun = true; Try(p, p.Begin); }
                if (!p.Begun) continue;
                if (fell) Try(p, p.HeroDown); if (fresh) Try(p, p.NewRound);
                try { p.Tick(dt, now); } catch (Exception e) { Broke(p, e); }
            }
            foreach (var p in _small) try { if (fresh) p.NewRound(); p.Tick(dt, now); } catch (Exception e) { if (_broken.Add(p.GetType().Name + e.Message)) Debug.LogException(e); }
            Portrait.Tick(dt); _help.Tick(now);
        }

        void Try(SecretPart p, Action what) { try { what(); } catch (Exception e) { Broke(p, e); } }
        /// <summary>Said once, not sixty times a second.</summary>
        void Broke(SecretPart p, Exception e) { if (_broken.Add(p.Step + e.Message)) { Debug.LogError($"[Secret] {p.Step}: {e.Message}"); Debug.LogException(e); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; Seed = 0; Asleep = false; }
    }
}
