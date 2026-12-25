using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Lets the scripted hand live in game time, just before the trackpad service reads it.</summary>
    [DefaultExecutionOrder(-31000)]
    public class HandDriver : MonoBehaviour
    {
        public SyntheticHand Hand; public Marksman Man; public Func<Transform> Target; public Vector2 Size = new(0.24f, 0.4f);
        public static HandDriver Attach(int seed = 3) { var d = new GameObject("HandDriver").AddComponent<HandDriver>(); d.Hand = new SyntheticHand(seed) { Noise = 0.02f }; TrackpadService.Instance.Connect(d.Hand); var t = TrackpadService.Instance.Aim.Trigger; t.ClickForce = ForceTrigger.DefaultClick; t.UsualRest = ForceTrigger.DefaultRest; d.Man = new Marksman(d.Hand, TrackpadService.Instance.Aim, seed + 10); d.Hand.Script = null; return d; }
        /// <summary>Puts the settings in memory back to what a new player gets. Scenario runs save nothing, but they start from preferences that every editor on this Mac shares.</summary>
        public static void FactorySettings() { if (GameSettings.Persist) return; JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); GameSettings.Save(); }
        /// <summary>Degrees from the crosshair: x right, y up.</summary>
        public static Vector2 Offset(Vector3 at) { var v = Local.View.transform; var l = v.InverseTransformPoint(at); return new Vector2(Mathf.Atan2(l.x, l.z), Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude)) * Mathf.Rad2Deg; }
        void Update()
        {
            if (Hand == null) return; var t = Target?.Invoke();
            if (t && Local.View) { var d = Vector3.Distance(t.position, Local.View.transform.position); var a = t.GetComponentInParent<RailMover>(); Man.Pace = a ? Vector2.right * (Vector3.Dot(a.Velocity, Local.View.transform.right) / d * Mathf.Rad2Deg) : Vector2.zero; Man.Step(Hand.Now, Offset(t.position), Size / d * Mathf.Rad2Deg, HudState.Zoom, HudState.AdsProgress); }
            Hand.Advance(Time.deltaTime);
        }
    }
}
