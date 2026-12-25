using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What a person's fingers can do on a trackpad: when they see, how far they miss, how fast they go and how long they look through the sights before they press.</summary>
    public sealed class Person
    {
        public string Name; public float React, See, Spread, Sideways, Clumsy, Tempo;
        /// <summary>Share of shots fired the moment the sights are up; the others look for this long (median, and spread on a log scale) and correct until it looks right.</summary>
        public float Quick; public Vector2 Look;

        // Measured on the owner's first evening with the trackpad (training range, 131 presses): sights up to shot 0.30 / 0.92 / 1.83 s (quarter, half, three quarters),
        // finger 36 / 107 / 229 mm/s and view 33 / 301 / 974 degrees a second (half, nine tenths, 99 hundredths of the time it moves). "Average" is no better than that, "expert" a third quicker, "new" slower and looser.
        public static readonly Person New = new() { Name = "new", React = 0.36f, See = 0.13f, Spread = 0.12f, Sideways = 0.06f, Clumsy = 0.38f, Tempo = 1.3f, Quick = 0.25f, Look = new(1.9f, 0.75f) };
        public static readonly Person Average = new() { Name = "average", React = 0.32f, See = 0.12f, Spread = 0.1f, Sideways = 0.05f, Clumsy = 0.32f, Tempo = 1.1f, Quick = 0.3f, Look = new(2.3f, 0.85f) };
        public static readonly Person Expert = new() { Name = "expert", React = 0.24f, See = 0.1f, Spread = 0.07f, Sideways = 0.035f, Clumsy = 0.22f, Tempo = 0.9f, Quick = 0.35f, Look = new(1f, 0.67f) };
        public static readonly Person Old = new() { Name = "old average", React = 0.32f, See = 0.12f, Spread = 0.09f, Sideways = 0.045f, Clumsy = 0.3f, Tempo = 1f, Quick = 1f, Look = new(0.26f, 0f) };
        public static readonly Person[] All = { New, Average, Expert, Old };

        public void Apply(Marksman m, bool auto)
        {
            m.React = React; m.SeeDelay = See; m.Spread = Spread; m.Sideways = Sideways; m.Clumsy = Clumsy; m.Tempo = Tempo; m.Hold = auto ? 0.8f : 0.14f; m.Track = auto;
            m.Snap = Random.value < Quick; m.ShotAfterAim = m.Snap ? Random.Range(0.26f, 0.36f) : Look.x * Mathf.Exp(Look.y * Gauss());
        }
        static float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-6f, Random.value))) * Mathf.Cos(Random.value * Mathf.PI * 2f);
    }

    /// <summary>A person's right hand on the trackpad, in a gunfight: when the enemy is on the screen it flicks, rests the second finger, presses, and starts again as soon as the gun allows.</summary>
    [DefaultExecutionOrder(-31000)]
    public class DuelHand : MonoBehaviour
    {
        public SyntheticHand Hand; public Marksman Man; public Actor Foe; public int Shots { get; private set; } public float FirstShot { get; private set; }
        /// <summary>Seconds from sights up to shot; mm a second of the looking finger and degrees a second of the view while they move.</summary>
        public readonly List<float> SightsToShot = new(), Finger = new(), View = new();
        bool _busy; float _lost, _since, _sights = -1f; WeaponDef _gun; Person _who; Vector3 _dir; Vector2 _at; int _finger = -1; bool _shot;

        public void Fight(Person who, Marksman man, Actor foe, WeaponDef gun) { Hand.LiftAll(); _who = who; Man = man; Foe = foe; _gun = gun; _busy = false; _lost = 0; Shots = 0; FirstShot = -1; _since = Time.time; _sights = -1f; _finger = -1; }
        public void Rest() { Foe = null; Hand.LiftAll(); }

        void Update()
        {
            if (Hand == null) return; var me = Local.Actor; var cam = Local.View;
            if (Foe && Foe.IsAlive && me && me.IsAlive && cam)
            {
                var at = Foe.EyePosition + Vector3.down * 0.35f; var p = cam.WorldToViewportPoint(at); var seen = p.z > 0 && p.x is > 0.02f and < 0.98f && p.y is > 0.02f and < 0.98f && (BotSenses.Clear(me.EyePosition, at) || BotSenses.Clear(me.EyePosition, Foe.EyePosition)) && !SmokeVolumes.Blocks(me.EyePosition, at);
                _lost = seen ? 0 : _lost + Time.deltaTime; if (_lost > 0.35f && _busy) { Hand.LiftAll(); _busy = false; }
                var ready = !HudState.Reloading && HudState.Mag > 0 && Time.time > _since;
                if (seen && !_busy && ready) { _who.Apply(Man, _gun.fireMode == FireMode.Auto); Man.Begin(Hand.Now); _busy = true; }
                if (seen && _busy)
                {
                    var d = Vector3.Distance(at, cam.transform.position); var v = Foe.Velocity - me.Velocity; Man.Pace = new Vector2(Vector3.Dot(v, cam.transform.right), Vector3.Dot(v, cam.transform.up)) / d * Mathf.Rad2Deg; Man.Step(Hand.Now, HandDriver.Offset(at), new Vector2(0.24f, 0.4f) / d * Mathf.Rad2Deg, HudState.Zoom, HudState.AdsProgress);
                    // The next flick starts while the bolt is still closing.
                    if (Man.Idle) { _busy = false; _since = Time.time + (_gun.IsSniper ? Mathf.Max(0f, _gun.rechamberTime - 0.35f) : 0.08f); }
                }
                Measure(cam);
            }
            Hand.Advance(Time.deltaTime);
        }
        void Measure(Camera cam)
        {
            var dt = Time.deltaTime; if (HudState.AdsProgress < 0.02f) { _sights = -1f; _shot = false; } else if (_sights < 0f) _sights = Time.time;
            var turn = Vector3.Angle(_dir, cam.transform.forward) / dt; if (_dir != Vector3.zero && turn is > 1f and < 5000f) View.Add(turn); _dir = cam.transform.forward;
            var f = Man.Finger; if (f >= 0 && Hand.Down(f)) { var at = Hand.At(f); if (f == _finger) { var v = (at - _at).magnitude / dt; if (v > 2f) Finger.Add(v); } _at = at; _finger = f; } else _finger = -1;
        }
        void OnEnable() => GameEvents.ShotFired += OnShot;
        void OnDisable() => GameEvents.ShotFired -= OnShot;
        void OnShot(ShotEvent e)
        {
            if (!e.Shooter || !e.Shooter.IsLocalPlayer || !Foe) return; if (Shots++ == 0) FirstShot = Time.time; if (_sights >= 0f && !_shot) { SightsToShot.Add(Time.time - _sights); _shot = true; }
        }
    }
}
