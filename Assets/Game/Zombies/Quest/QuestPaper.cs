using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A sheet that lies about (letter, photograph, newspaper, a card). Used, it comes up to the eye on the left, where the gun does not cover it, so nobody has to put a gun away to read; used again it turns over, if there is something on its back, and goes back where it lay.
    /// A blow, a few steps away or a while without a look put it back too.
    /// </summary>
    public class QuestPaper : MonoBehaviour
    {
        const float Up = 0.35f, Longest = 25f; string _what; bool _two; float _k, _turn, _since; Vector3 _home; Quaternion _homeTurn; Vector2 _size; float _hurtAt;
        /// <summary>0 lies, 1 is being read, 2 its back is.</summary>
        public int Side { get; private set; } public Transform Front { get; private set; } public Transform Back { get; private set; } public Action Read; public bool Here = true; QuestSpot _spot;

        /// <summary>size in metres; flat: it lies on something (else it leans or hangs). dress: writes on it, in the space of the sheet, seen from +Z, y up. reach: size of the place where the hand finds it, small beside another thing.</summary>
        public static QuestPaper Make(string model, string what, Transform root, Vector3 at, Quaternion turn, Vector2 size, Action<Transform> front, Action<Transform> back, Material look = null, float reach = 0.7f)
        {
            var g = new GameObject("Paper " + what); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(at, turn); var p = g.AddComponent<QuestPaper>(); p._what = what; p._two = back != null; p._size = size; p._home = g.transform.position; p._homeTurn = turn;
            p.Front = QuestArt.Pivot(g.transform, "Front", Vector3.zero); p.Back = QuestArt.Pivot(g.transform, "Back", Vector3.zero); p.Back.localRotation = Quaternion.Euler(0, 180, 0);
            var m = look ? look : ZmArt.Material("Quest" + model); var paint = m ? m : QuestArt.Paint(QuestArt.Paper); QuestArt.Flat(p.Front, "Sheet", Vector3.forward * 0.0006f, size, paint); QuestArt.Flat(p.Back, "Sheet", Vector3.forward * 0.0006f, size, paint); front(p.Front); back?.Invoke(p.Back);
            p._spot = QuestSpot.On(root, "Read " + what, root.InverseTransformPoint(at), Vector3.one * reach, () => !p.Here ? null : p.Side == 0 ? "Look at the " + what : p.Side == 1 && p._two ? "Turn it over" : "Put it back", p.Use); return p;
        }
        public void Use() { Side = Side == 0 ? 1 : Side == 1 && _two ? 2 : 0; _since = Time.time; Services.Audio.PlayAt("quest/paper", transform.position); if (Side == 1) { _hurtAt = ZombiesMode.Current.Hero.LastDamageTime; Read?.Invoke(); } }

        void LateUpdate()
        {
            var view = Local.View; var hero = ZombiesMode.Current ? ZombiesMode.Current.Hero : null; if (!view || !hero) return; var dt = Time.deltaTime;
            if (Side > 0 && (Vector3.Distance(hero.EyePosition, _home) > 2.6f || hero.LastDamageTime > _hurtAt || Time.time - _since > Longest || HudState.DownedLeft > 0f)) Side = 0;
            _k = Mathf.MoveTowards(_k, Side > 0 ? 1f : 0f, dt / Up); _turn = Mathf.MoveTowards(_turn, Side == 2 ? 1f : 0f, dt / 0.4f); if (_k <= 0f) { if (transform.position != _home) transform.SetPositionAndRotation(_home, _homeTurn); return; }
            // As near that it fills three quarters of the height or of the left half and a bit more, and never runs out of the picture on the left.
            var v = view.transform; var half = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad); var far = Mathf.Max(0.2f, _size.y / (2f * half * 0.74f), _size.x / (half * view.aspect * 1.12f)); var at = v.position + v.forward * far - v.right * (far * half * view.aspect * 0.94f - _size.x * 0.5f - Mathf.Max(0f, far * half * view.aspect * 0.5f - _size.x * 0.5f) * 0.6f) + v.up * (far * 0.04f); var to = Quaternion.LookRotation(v.position - at, v.up) * Quaternion.Euler(0f, 180f * Mathf.SmoothStep(0f, 1f, _turn), 0f); var u = Mathf.SmoothStep(0f, 1f, _k);
            transform.SetPositionAndRotation(Vector3.Lerp(_home, at, u), Quaternion.Slerp(_homeTurn, to, u));
        }
    }
}
