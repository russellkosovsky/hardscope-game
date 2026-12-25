using UnityEngine;

namespace Hardscope
{
    /// <summary>The way into the vault: two levers, each to be thrown after the power, in any order, and over the door a red lamp for each that turns green. Belongs to the map and not to the secret: whoever only wants the Forge needs nothing else.</summary>
    public class ZmBlastDoor : MonoBehaviour
    {
        public static ZmBlastDoor Current { get; private set; }
        public QuestDoor Door { get; private set; } public QuestLever[] Levers { get; } = new QuestLever[2]; readonly Renderer[] _lamps = new Renderer[2]; readonly Light[] _lights = new Light[2]; public bool IsOpen => Door && Door.IsOpen; ZmSecret _s;
        public int Thrown => (Levers[0] && Levers[0].Thrown ? 1 : 0) + (Levers[1] && Levers[1].Thrown ? 1 : 0);

        /// <summary>Null on a map that has none of the three markers.</summary>
        public static ZmBlastDoor Create(ZmSecret s)
        {
            if (!s.Has("blastdoor") && !s.Has("lever_bunker") && !s.Has("lever_situation")) return null; var d = s.gameObject.AddComponent<ZmBlastDoor>(); d._s = s; d.Build(); return d;
        }
        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; }

        void Build()
        {
            var at = _s.Mark("blastdoor", null, 4f); Door = QuestDoor.Make(_s, at, false, "tunnel,vault"); var high = at.Real ? Mathf.Max(2f, at.Size.y) : 2.2f; var deep = (at.Real ? Mathf.Max(0.3f, at.Size.z) : 0.3f) / 2f + 0.06f;
            for (var i = 0; i < 2; i++) { var x = i == 0 ? 0.22f : -0.22f; _lamps[i] = QuestArt.Block(Door.transform, "Lamp" + i, PrimitiveType.Sphere, new Vector3(x, high + 0.16f, deep), Vector3.one * 0.13f, new Color(0.3f, 0.05f, 0.04f)).GetComponent<Renderer>(); _lights[i] = QuestArt.Lamp(Door.transform, new Vector3(x, high + 0.1f, deep + 0.3f), QuestArt.Red, 0.8f, 3f); }
            QuestSpot.On(Door.transform, "Door", new Vector3(0, 1.1f, deep), new Vector3(1.8f, 2f, 1.2f), () => IsOpen ? null : Thrown == 0 ? "Two bolts hold it" : "One bolt still holds it", () => Services.Audio.Play2D(Cues.UiDeny));
            Levers[0] = QuestLever.Make(_s, _s.Mark("lever_bunker", "blastdoor", 4f), Threw); Levers[1] = QuestLever.Make(_s, _s.Mark("lever_situation", "blastdoor", 5f), Threw); Shine();
        }
        void Shine() { for (var i = 0; i < 2; i++) { var c = IsOpen || Levers[i] && Levers[i].Thrown ? QuestArt.Green : QuestArt.Red; QuestArt.Glow(_lamps[i], c * 4f, c); _lights[i].color = c; } }
        void Threw()
        {
            Shine(); var hero = _s.Mode.Hero.transform.position; var at = Door.transform.position + Vector3.up * 2.2f; _s.State.Progress(); Services.Audio.PlayAt("quest/lamp_green", at); Services.Vfx.Shake(hero, 0.3f, 10f); _s.Mode.Earn(100, "Lever"); if (IsOpen) return; _s.Say(Thrown < 2 ? "ONE BOLT IS DRAWN" : "THE VAULT IS OPEN", Thrown < 2 ? "Another still holds the vault" : "Behind the tunnel, under the house"); if (Thrown < 2) { Services.Audio.Play2D("quest/blast_door", 0.35f, 0.7f); return; }
            Services.Audio.PlayAt("quest/blast_door", at); if (Vector3.Distance(hero, at) > 20f) Services.Audio.Play2D("quest/blast_door", 0.5f); Door.Open(4f);
        }
        /// <summary>For tests: open, whatever the levers say.</summary>
        public static void OpenNow() { if (!Current || Current.IsOpen) return; Current.Door.Open(0.1f); Current.Shine(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Current = null;
    }
}
