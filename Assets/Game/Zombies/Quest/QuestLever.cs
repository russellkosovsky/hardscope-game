using System;
using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One of the two levers that hold the bolts of the blast door. Needs current; once thrown it stays down.</summary>
    public class QuestLever : ZmUsable
    {
        public bool Thrown { get; private set; } Transform _arm; Quaternion _home; Action _then; Renderer _lamp; Light _light;
        public static QuestLever Make(ZmSecret s, QuestMark m, Action then) { var t = s.Put(m, m.Id); var l = t.gameObject.AddComponent<QuestLever>(); l._then = then; l.Build(m); return l; }

        void Build(QuestMark at)
        {
            var hold = QuestArt.Pivot(transform, "Hold", at.Real ? Vector3.zero : Vector3.up * 1.2f); var m = QuestArt.Model("Lever", hold); var machine = m ? m.GetComponentInChildren<ZmMachine>() : null; _arm = machine && machine.mover ? machine.mover : QuestArt.Part(m, "Mover");
            if (!_arm) { QuestArt.Block(hold, "Box", PrimitiveType.Cube, new Vector3(0, 0, 0.06f), new Vector3(0.28f, 0.42f, 0.12f), new Color(0.3f, 0.32f, 0.29f)); _arm = QuestArt.Pivot(hold, "Mover", new Vector3(0, 0, 0.13f)); _arm.localRotation = Quaternion.Euler(-50f, 0, 0); QuestArt.Block(_arm, "Arm", PrimitiveType.Cube, new Vector3(0, 0, 0.13f), new Vector3(0.035f, 0.035f, 0.26f), QuestArt.Iron); QuestArt.Block(_arm, "Grip", PrimitiveType.Cylinder, new Vector3(0, 0, 0.27f), new Vector3(0.05f, 0.09f, 0.05f), new Color(0.6f, 0.08f, 0.05f), new Vector3(0, 0, 90)); if (!at.Real) QuestArt.Block(hold, "Post", PrimitiveType.Cube, new Vector3(0, -0.6f, 0), new Vector3(0.1f, 1.2f, 0.1f), QuestArt.Iron); }
            _home = _arm.localRotation; _lamp = QuestArt.Block(hold, "Lamp", PrimitiveType.Sphere, new Vector3(0, 0.28f, 0.1f), Vector3.one * 0.06f, new Color(0.3f, 0.05f, 0.04f)).GetComponent<Renderer>(); _light = QuestArt.Lamp(hold, new Vector3(0, 0.28f, 0.3f), QuestArt.Red, 0f, 2f); _light.enabled = false;
            UseArea(hold.localPosition + new Vector3(0, 0, 0.35f), new Vector3(0.9f, 1.1f, 0.9f)); Mode.PowerChanged += Wake; if (Mode.PowerOn) Wake();
        }
        void OnDestroy() { if (Mode) Mode.PowerChanged -= Wake; }
        void Wake() => StartCoroutine(After(Current(transform.position + transform.forward * 0.6f + Vector3.up), () => Shine(QuestArt.Red)));
        void Shine(Color c) { if (Thrown) c = QuestArt.Green; QuestArt.Glow(_lamp, c * 4f, c); _light.enabled = true; _light.color = c; _light.intensity = 0.6f; }

        public override string Prompt(Actor user) => Thrown ? null : Mode.PowerOn ? "Throw the lever" : Mode.NeedsPower;
        public override void Interact(Actor user) { if (Thrown) return; if (!Mode.PowerOn) { Services.Audio.Play2D(Cues.UiDeny); return; } Thrown = true; StartCoroutine(Throw()); }
        IEnumerator Throw()
        {
            Services.Audio.PlayAt("quest/lever", transform.position); for (var t = 0f; t < 1f; t += Time.deltaTime / 0.3f) { _arm.localRotation = _home * Quaternion.Euler(100f * t * t, 0, 0); yield return null; }
            _arm.localRotation = _home * Quaternion.Euler(100f, 0, 0); Shine(QuestArt.Green); Services.Vfx.Play("zm/arc_hit", _arm.position, transform.rotation, null, 0.4f); _then();
        }
    }
}
