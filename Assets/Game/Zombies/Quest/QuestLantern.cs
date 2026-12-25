using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The lantern with the live ember. First behind the portrait; then in the left hand, where it shrinks with every step and is fed by the dead who fall near it; then at the belt for good, where its light shows what is written in ash.
    /// It cannot be lost: put down it stays where feet can go, gone out or left behind it is back in its niche.
    /// </summary>
    public class QuestLantern : MonoBehaviour
    {
        public enum Place { Hidden, Niche, Hand, Floor, Belt, Stone }
        /// <summary>Metres a full flame lasts, what one of the dead gives back, how near he must fall, how far and how long it may be left alone.</summary>
        public const float Lasts = 85f, Meal = 0.24f, MealReach = 9f, LeftBehind = 30f, LeftFor = 40f;
        /// <summary>How far its light shows ash.</summary>
        public const float Shows = 7f;
        static readonly int Reveal = Shader.PropertyToID("_HsLantern");

        ZmSecret _s; ZombiesMode Mode => _s.Mode; Transform _stand, _held; QuestFire _fire, _heldFire; Light _belt; QuestSpot _take; Vector3 _last, _niche; Quaternion _nicheTurn; float _alone, _whisper, _backAt; IAudioLoop _hiss; bool _low, _found;
        public Place At { get; private set; } public float Fuel { get; private set; } = 1f; public bool Burning => Fuel > 0f && At is Place.Hand or Place.Belt or Place.Floor or Place.Stone;
        /// <summary>It is being carried from hearth to hearth: walking costs flame.</summary>
        public bool Hungry { get; set; }
        Color _colour = QuestArt.Ember; public Color Colour { get => _colour; set { _colour = value; _fire.Colour = value; _heldFire.Colour = value; } }
        /// <summary>Where its flame is right now.</summary>
        public Vector3 Flame => At switch { Place.Hand or Place.Belt => _belt.transform.position, _ => _stand.position + Vector3.up * 0.15f };
        public Transform Standing => _stand;

        public static QuestLantern Create(ZmSecret s) { var g = new GameObject("Quest lantern"); g.transform.SetParent(s.Mode.WorldRoot, false); var l = g.AddComponent<QuestLantern>(); l._s = s; l.Build(); return l; }

        void Build()
        {
            _stand = Body(transform, out _fire, true); _held = Body(transform, out _heldFire, false); _belt = QuestArt.Lamp(transform, Vector3.zero, _colour, 0f, 7f); _belt.enabled = false; _stand.gameObject.SetActive(false); _held.gameObject.SetActive(false);
            _take = QuestSpot.On(_stand, "Take", new Vector3(0f, 0.1f, 0f), new Vector3(1.1f, 1.1f, 1.1f), () => At is Place.Niche or Place.Floor && Mode.HeroUp ? "Take the lantern" : null, Take); GameEvents.ActorKilled += Fed;
        }
        void OnDestroy() { GameEvents.ActorKilled -= Fed; _hiss?.Stop(0.1f); Shader.SetGlobalVector(Reveal, Vector4.zero); }

        /// <summary>The model hangs from the ring one holds it by. stand: the same, but with its foot at the origin.</summary>
        static Transform Body(Transform parent, out QuestFire fire, bool stand)
        {
            var root = new GameObject(stand ? "Standing" : "Held").transform; root.SetParent(parent, false); var hang = QuestArt.Pivot(root, "Hang", stand ? Vector3.up * 0.33f : Vector3.zero); var m = QuestArt.Model("Lantern", hang);
            if (!m)
            {
                QuestArt.Block(hang, "Foot", PrimitiveType.Cylinder, new Vector3(0, -0.315f, 0), new Vector3(0.13f, 0.012f, 0.13f), QuestArt.Iron); QuestArt.Block(hang, "Roof", PrimitiveType.Cylinder, new Vector3(0, -0.095f, 0), new Vector3(0.12f, 0.014f, 0.12f), QuestArt.Iron); QuestArt.Block(hang, "Cap", PrimitiveType.Sphere, new Vector3(0, -0.08f, 0), new Vector3(0.08f, 0.05f, 0.08f), QuestArt.Iron);
                for (var i = 0; i < 4; i++) { var a = i * 90f + 45f; QuestArt.Block(hang, "Bar", PrimitiveType.Cube, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.205f, 0.055f), new Vector3(0.008f, 0.2f, 0.008f), QuestArt.Iron, new Vector3(0, a, 0)); QuestArt.Block(hang, "Bail", PrimitiveType.Cube, new Vector3(i < 2 ? -0.025f : 0.025f, -0.03f, 0), new Vector3(0.006f, 0.07f, 0.006f), QuestArt.Iron, new Vector3(0, 0, i < 2 ? -35f : 35f)); }
            }
            var flame = QuestArt.Part(m, "Flame"); var at = flame ? root.InverseTransformPoint(flame.position) : hang.localPosition + new Vector3(0, -0.29f, 0); fire = QuestFire.Make(root, at, 0.15f, 1, 0f, QuestArt.Ember, stand ? 2.6f : 0f, 6f); return root;
        }

        // ---- Where it is ----

        /// <summary>Behind the portrait. origin: its foot.</summary>
        public void Hide(Vector3 niche, Quaternion turn) { _niche = niche; _nicheTurn = turn; }
        public void IntoNiche() { LetGo(); At = Place.Niche; Fuel = 1f; Show(_niche, _nicheTurn); _s.Portrait?.Clear(); }

        public void Take()
        {
            if (At is not (Place.Niche or Place.Floor)) return;
            // Only the first time is progress: whoever carries it about and does not know what it wants is the one who needs help.
            Services.Audio.PlayAt("quest/lantern_take", _stand.position); if (!_found) { _found = true; _s.State.Progress(); } if (!Hungry) { ToBelt(); return; }
            _stand.gameObject.SetActive(false); _held.gameObject.SetActive(true); At = Place.Hand; _last = Mode.Hero.transform.position; _alone = 0f; Mode.Player.Carry(_held); Sound("lantern_loop"); Paint();
        }

        /// <summary>On the floor where he stands, where feet can go for sure.</summary>
        public void PutDown()
        {
            if (At != Place.Hand) return; LetGo(); At = Place.Floor; _alone = 0f; var ahead = Mode.HeroGround + Vector3.ProjectOnPlane(Mode.Hero.AimDirection, Vector3.up).normalized * 0.55f; var at = Mode.HeroGround; if (NavMesh.SamplePosition(ahead, out var h, 0.4f, NavMesh.AllAreas) && !NavMesh.Raycast(Mode.HeroGround, h.position, out _, NavMesh.AllAreas)) at = h.position; Show(at, Mode.Hero.transform.rotation); Services.Audio.PlayAt("quest/lantern_set", at);
        }
        /// <summary>It hangs at his side from now on and needs no more feeding.</summary>
        public void ToBelt() { LetGo(); Hungry = false; At = Place.Belt; Fuel = 1f; _stand.gameObject.SetActive(false); Paint(); }
        public void OnStone(Vector3 at, Quaternion turn) { LetGo(); At = Place.Stone; Fuel = 1f; Show(at, turn); Services.Audio.PlayAt("quest/lantern_set", at); }

        void LetGo() { if (At == Place.Hand) Mode.Player.Carry(null); _held.SetParent(transform, false); _held.gameObject.SetActive(false); _hiss?.Stop(0.3f); _hiss = null; _low = false; _belt.enabled = false; }
        void Show(Vector3 at, Quaternion turn) { _stand.SetPositionAndRotation(at, turn); _stand.gameObject.SetActive(true); Paint(); }
        void Sound(string cue) { _hiss?.Stop(0.2f); _hiss = Services.Audio.PlayLoop("quest/" + cue, Flame, _belt.transform); }

        /// <summary>The flame has died. It is not lost: the house keeps it where it always was.</summary>
        public void Out() { if (At is not (Place.Hand or Place.Floor)) return; Services.Audio.PlayAt("quest/lantern_out", Flame); Services.Audio.Play2D("quest/sigh", 0.7f); Fuel = 0f; LetGo(); _stand.gameObject.SetActive(false); At = Place.Hidden; _backAt = Time.time + 2f; _s.Say("THE FLAME HAS DIED", "An ember still glows behind the portrait", 0.8f); }
        public void HeroDown() { if (At == Place.Hand) PutDown(); }
        /// <summary>A hearth has answered it: the flame stands up again.</summary>
        public void Refresh() { Fuel = 1f; }
        /// <summary>A wrong hearth has drunk from it.</summary>
        public void Lose(float share) { Fuel -= share; if (Fuel <= 0f) Out(); }

        void Fed(KillInfo k)
        {
            if (!Hungry || At is not (Place.Hand or Place.Floor) || k.Victim is not ZombieActor z || Vector3.Distance(z.transform.position, Flame) > MealReach) return;
            QuestAshes.Fly(z.BodyCenter, () => Flame, _colour, () => { if (At is not (Place.Hand or Place.Floor)) return; Fuel = Mathf.Min(1f, Fuel + Meal); Services.Audio.PlayAt("quest/lantern_feed", Flame); });
        }

        void Update()
        {
            if (!Mode || !Mode.Hero) return; var now = Time.time; var dt = Time.deltaTime; if (At == Place.Hidden && _backAt > 0f && now > _backAt) { _backAt = 0f; IntoNiche(); }
            var me = Mode.Hero.transform.position;
            if (At == Place.Hand)
            {
                // Every step costs. A leap through the world (a teleport) is not a walk.
                var way = me - _last; way.y *= 0.5f; var d = way.magnitude; _last = me; if (Hungry && d < 2f) { Fuel -= d / Lasts; if (Fuel <= 0f) { Out(); return; } }
                if (Mode.Player.HandWanted) { PutDown(); _s.Once("THE LANTERN STANDS ON THE FLOOR", "Only a pistol leaves a hand free for it"); return; } if (Fuel < 0.3f != _low) { _low = !_low; Sound(_low ? "lantern_low" : "lantern_loop"); }
            }
            else if (At == Place.Floor && Hungry) { _alone = Vector3.Distance(me, _stand.position) > LeftBehind ? _alone + dt : 0f; if (_alone > LeftFor) { Out(); return; } }
            Paint();
        }

        void Paint()
        {
            var size = At is Place.Belt or Place.Stone or Place.Niche ? 1f : Mathf.Lerp(0.28f, 1f, Fuel); if (Fuel < 0.3f && Hungry) size *= 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 7f, 2f); _fire.Set(_stand.gameObject.activeSelf ? size : 0f); _heldFire.Set(size);
            var carried = At is Place.Hand or Place.Belt; if (carried && Local.View)
            {
                // The light stands a little before the hand, or the player's own body would be all it lit.
                var v = Local.View.transform; _belt.transform.position = v.position + v.right * -0.3f + v.up * (At == Place.Hand ? -0.25f : -0.55f) + v.forward * 0.25f; var t = Time.time; var full = At == Place.Hand ? 3.4f : 1.1f; _belt.color = _colour; _belt.range = At == Place.Hand ? 8f : 6f; _belt.intensity = full * size * (0.88f + 0.2f * Mathf.PerlinNoise(t * 4.7f, 0f) - 0.08f * Mathf.PerlinNoise(t * 12f, 5f));
            }
            if (_belt.enabled != carried) _belt.enabled = carried; Shader.SetGlobalVector(Reveal, At == Place.Belt ? Pack(Flame, Shows) : At == Place.Stone ? Pack(Flame, Shows * 1.6f) : Vector4.zero);
        }
        static Vector4 Pack(Vector3 p, float r) => new(p.x, p.y, p.z, r);
        /// <summary>0 to 1: how well its light shows ash at this place.</summary>
        public float ShowsAt(Vector3 p) { var r = At == Place.Belt ? Shows : At == Place.Stone ? Shows * 1.6f : 0f; return r <= 0f ? 0f : Mathf.Clamp01((r - Vector3.Distance(p, Flame)) / (r * 0.4f)); }
    }
}
