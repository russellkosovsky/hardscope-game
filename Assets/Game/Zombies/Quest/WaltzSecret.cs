using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The Last Dance. Three small music boxes play one voice each, so faint that one has to follow them: in the ball room, upstairs, in the cinema. All three wound up, the waltz of the last evening goes through the whole house, and for ten seconds the dead dance to it. Once a night.</summary>
    public sealed class WaltzSecret : SmallSecret
    {
        public override string[] Needs => new[] { "musicbox_1", "musicbox_2", "musicbox_3" };
        /// <summary>Seconds from the last box to the waltz; of the dance; of the whole waltz.</summary>
        public const float Breath = 1.6f, Dances = 10f, Waltz = 60f; const float Wind = 1.3f, Heard = 13f, Turn = 2.6f, Wide = 0.55f;
        public sealed class Box { public QuestMark At; public Transform Lid, Crank, Dancer; public Quaternion LidHome, CrankHome; public bool Wound; public float Opens; public IAudioLoop Voice; public QuestSpot Spot; public Light Glow; }
        public readonly Box[] Boxes = new Box[3]; public bool Dancing => _until > 0f; float _plays, _until, _music; bool _started;
        sealed class Pair { public ZombieActor A, B; public Vector3 Middle; public float Turn; public bool Left; }
        readonly List<Pair> _pairs = new(); readonly HashSet<ZombieActor> _in = new(); public int Dancers => _in.Count;

        public override void Build()
        {
            for (var i = 0; i < 3; i++)
            {
                var b = Boxes[i] = new Box { At = S.Mark("musicbox_" + (i + 1)) }; var t = S.Put(b.At, "musicbox"); S.Rest(b.At, t, 0.3f, 0.5f); var m = QuestArt.Model("MusicBox", t); b.Lid = QuestArt.Part(m, "Lid"); b.Crank = QuestArt.Part(m, "Crank"); b.Dancer = QuestArt.Part(m, "Dancer");
                if (!b.Lid)
                {
                    QuestArt.Block(t, "Box", PrimitiveType.Cube, new Vector3(0, 0.05f, 0.08f), new Vector3(0.22f, 0.1f, 0.16f), QuestArt.Wood); b.Lid = QuestArt.Pivot(t, "Lid", new Vector3(0, 0.1f, 0)); QuestArt.Block(b.Lid, "Top", PrimitiveType.Cube, new Vector3(0, 0.008f, 0.08f), new Vector3(0.225f, 0.016f, 0.165f), QuestArt.Brass);
                    b.Dancer = QuestArt.Pivot(t, "Dancer", new Vector3(0, 0.1f, 0.08f)); QuestArt.Block(b.Dancer, "Body", PrimitiveType.Capsule, new Vector3(0, 0.05f, 0), new Vector3(0.025f, 0.045f, 0.025f), QuestArt.Paper); QuestArt.Block(b.Dancer, "Skirt", PrimitiveType.Cylinder, new Vector3(0, 0.03f, 0), new Vector3(0.07f, 0.006f, 0.07f), new Color(0.6f, 0.2f, 0.25f));
                }
                if (!b.Crank) { b.Crank = QuestArt.Pivot(t, "Crank", new Vector3(-0.115f, 0.05f, 0.08f)); QuestArt.Block(b.Crank, "Arm", PrimitiveType.Cube, new Vector3(-0.01f, 0.02f, 0), new Vector3(0.008f, 0.05f, 0.008f), QuestArt.Brass); }
                if (b.Dancer) b.Dancer.gameObject.SetActive(false); b.LidHome = b.Lid.localRotation; b.CrankHome = b.Crank.localRotation; b.Glow = QuestArt.Lamp(t, new Vector3(0, 0.25f, 0.1f), QuestArt.Gold, 0f, 1.6f); b.Glow.enabled = false;
                b.Spot = QuestSpot.On(t, "Wind", new Vector3(0, 0.1f, 0.08f), new Vector3(0.7f, 0.6f, 0.7f), () => b.Wound || Found ? null : "Wind it up", () => Winds(b), Wind);
            }
        }
        void Winds(Box b)
        {
            b.Wound = true; b.Opens = Time.time; b.Glow.enabled = true; Play("box_wind", b.At.At); var n = 0; foreach (var x in Boxes) if (x.Wound) n++;
            if (n < 3) { Play("right", b.At.At); S.Say("A MUSIC BOX", n == 1 ? "It plays one voice of three" : "Two voices of three"); return; } S.Say("THE LAST DANCE", "The dead remember it for a few breaths", Breath, AnnounceKind.Good); Found = true; Pay(); _plays = Time.time + Breath;
        }

        public override void Tick(float dt, float now)
        {
            for (var i = 0; i < 3; i++)
            {
                // Before somebody winds it, it only just runs: slow and faint. When the waltz has begun, the boxes have said what they had to say.
                var b = Boxes[i]; var near = !_started && FromHero(b.At.At) < Heard && Mathf.Abs(Hero.transform.position.y - b.At.At.y) < 3f;
                if (near && b.Voice == null) { b.Voice = Services.Audio.PlayLoop("quest/box_" + (i + 1), b.At.At + Vector3.up * 0.1f); b.Voice.Set(b.Wound ? 1f : 0.6f, b.Wound ? 1f : 0.94f); } else if (!near && b.Voice != null) { b.Voice.Stop(0.8f); b.Voice = null; }
                if (!b.Wound) continue; var u = Mathf.Clamp01((now - b.Opens) / 0.7f); if (u < 1f) b.Voice?.Set(Mathf.Lerp(0.6f, 1f, u), Mathf.Lerp(0.94f, 1f, u)); b.Lid.localRotation = b.LidHome * Quaternion.Euler(-105f * Mathf.SmoothStep(0, 1, u), 0, 0); b.Glow.intensity = 0.3f * u;
                if (b.Dancer && !b.Dancer.gameObject.activeSelf) b.Dancer.gameObject.SetActive(true); if (_started && now > _music) continue; if (b.Dancer) b.Dancer.Rotate(0, 140f * dt, 0, Space.Self); b.Crank.localRotation = b.CrankHome * Quaternion.Euler((now - b.Opens) * 100f, 0, 0);
            }
            if (_plays > 0f && now >= _plays) { _plays = 0f; _started = true; _until = now + Dances; _music = now + Waltz; Services.Audio.PlayMusic(null, 0.6f); Play2D("waltz"); Mode.Gloom.Sink(0f, 0.35f, 0.8f, Dances - 1.5f, 1.2f); }
            if (_started && _music > 0f && now > _music) { _music = 0f; if (Mode.Undead.Alive.Count > 0) Services.Audio.PlayMusic(Mode.Round >= 8 ? Cues.MusicZombiesHigh : Cues.MusicZombies, 4f); }
            if (_until > 0f) { if (now < _until) Dance(dt, _until - now); else Over(); }
        }

        /// <summary>Whoever is up and on foot takes the nearest partner; whoever finds none dances alone.</summary>
        void Dance(float dt, float left)
        {
            foreach (var z in Mode.Undead.Alive)
            {
                // Whoever is hit falls out of step for a moment and then dances on; hounds stand and listen.
                if (z.IsAlive && (_in.Contains(z) || z.Kind == UndeadKind.Hound) && z.State is ZombieActor.Mind.Hunting or ZombieActor.Mind.Attacking) { z.Stun(left); if (z.Kind != UndeadKind.Hound) z.Visual.PlayAct("waltz", left); }
                if (_in.Contains(z) || !z.IsAlive || !z.OnFoot || z.Crawling || z.Kind == UndeadKind.Hound || z.State is ZombieActor.Mind.Rising or ZombieActor.Mind.Climbing or ZombieActor.Mind.Falling || !z.Inside) continue;
                _in.Add(z); z.Stun(left); z.Visual.PlayAct("waltz", left); Pair with = null; var d = 7f;
                foreach (var p in _pairs) if (!p.B && p.A.IsAlive && Vector3.Distance(p.Middle, z.transform.position) < d && Mathf.Abs(p.Middle.y - z.transform.position.y) < 1f) { d = Vector3.Distance(p.Middle, z.transform.position); with = p; }
                if (with != null) { with.B = z; with.Middle = Vector3.Lerp(with.Middle, z.transform.position, 0.5f); } else _pairs.Add(new Pair { A = z, Middle = z.transform.position, Turn = Random.value * 360f, Left = Random.value < 0.5f });
            }
            foreach (var p in _pairs) { p.Turn += dt * 360f / Turn * (p.Left ? -1f : 1f); Step(p.A, p.B, p, 0f, dt); Step(p.B, p.A, p, 180f, dt); }
        }
        static void Step(ZombieActor z, ZombieActor with, Pair p, float side, float dt)
        {
            if (!z || !z.IsAlive || !z.OnFoot || z.Crawling) return; var way = Quaternion.Euler(0, p.Turn + side, 0) * Vector3.forward; var to = p.Middle + way * Wide - z.transform.position; to.y = 0f; z.Nudge(Vector3.ClampMagnitude(to, 1.9f * dt));
            var face = with && with.IsAlive ? with.transform.position - z.transform.position : -way; face.y = 0f; if (face.sqrMagnitude > 0.01f) z.transform.rotation = Quaternion.RotateTowards(z.transform.rotation, Quaternion.LookRotation(face), 420f * dt);
        }
        void Over() { _until = 0f; Play2D("dance_end"); foreach (var z in _in) if (z && z.IsAlive) z.Visual.StopActions(); _pairs.Clear(); _in.Clear(); }
        /// <summary>The music of the night comes back with the next round by itself.</summary>
        public override void Close() { foreach (var b in Boxes) b?.Voice?.Stop(0.1f); }
        public override void Solve() { foreach (var b in Boxes) if (!b.Wound) Winds(b); }
    }
}
