using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    [Serializable] public struct FxLight { public Color color; public float intensity, range, seconds, delay; public Vector3 offset; [Tooltip("Keeps burning and flickering instead of fading")] public bool steady; }

    /// <summary>
    /// On the root of every effect prefab. Two ways to run: pooled copies (Play), or one shared copy that throws particles wherever it is told (Burst), which is how impacts and muzzle flashes
    /// stay cheap however many guns fire. FxBuilder writes the prefabs.
    /// </summary>
    public class FxEffect : MonoBehaviour
    {
        public string id;
        [Tooltip("Runs until somebody deactivates it")] public bool loop;
        public float seconds = 2f;
        public FxLight[] lights = Array.Empty<FxLight>();
        [Tooltip("Camera shake, 1 = grenade at your feet")] public float shake; public float shakeRadius = 25f;
        [Tooltip("Particles that take the surface or blood colour when bursting")] public ParticleSystem[] tinted = Array.Empty<ParticleSystem>();

        struct Part { public ParticleSystem Ps; public ParticleSystem.MinMaxCurve Size, Speed, Count; public Color A, B; public bool Tinted; public float Chance; public Quaternion Local; public Vector3 Offset; public bool Stuck; public float Tall; }
        Part[] _parts; ParticleSystem[] _systems; ParticleSystem.MinMaxGradient[] _dye;
        [NonSerialized] public float EndsAt; [NonSerialized] public FxLights.Handle[] Held;

        void Awake() { _systems = GetComponentsInChildren<ParticleSystem>(true); }

        public void Restart() { foreach (var s in _systems) { s.Clear(false); s.Play(false); } }
        /// <summary>Lets living particles finish, then goes back to the pool.</summary>
        public void StopSoftly(float after = 2f) { foreach (var s in _systems) s.Stop(false, ParticleSystemStopBehavior.StopEmitting); ReleaseLights(); if (EndsAt <= 0) { EndsAt = Time.time + after; VfxService.Retire(this); } }
        public void ReleaseLights() { if (Held == null) return; for (var i = 0; i < Held.Length; i++) { VfxService.ReleaseLight(Held[i]); Held[i] = default; } }
        void OnDisable() { ReleaseLights(); if (!gameObject.activeSelf) VfxService.Returned(this); }

        /// <summary>Turns this copy into a shared emitter: world space, silent until Burst.</summary>
        public void MakeShared()
        {
            _systems ??= GetComponentsInChildren<ParticleSystem>(true); _parts = new Part[_systems.Length];
            for (var i = 0; i < _systems.Length; i++)
            {
                var s = _systems[i]; var m = s.main; var e = s.emission; var b = e.burstCount > 0 ? e.GetBurst(0) : new ParticleSystem.Burst(0, 1); var c = m.startColor;
                _parts[i] = new Part { Ps = s, Size = m.startSize, Speed = m.startSpeed, Count = b.count, Chance = b.probability, A = c.mode == ParticleSystemGradientMode.TwoColors ? c.colorMin : c.color, B = c.mode == ParticleSystemGradientMode.TwoColors ? c.colorMax : c.color, Tinted = Array.IndexOf(tinted, s) >= 0, Local = s.transform.localRotation, Offset = s.transform.localPosition, Stuck = m.simulationSpace == ParticleSystemSimulationSpace.Local, Tall = m.startSize3D ? m.startSizeY.constantMax : 0f };
                s.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear); e.enabled = false; m.loop = true; m.stopAction = ParticleSystemStopAction.None; m.startDelay = 0; s.Play(false);
            }
        }

        public void Burst(Vector3 p, Quaternion r, float scale, Color tint, float amount = 1f)
        {
            for (var i = 0; i < _parts.Length; i++)
            {
                ref var k = ref _parts[i]; if (k.Chance < 1f && UnityEngine.Random.value > k.Chance) continue;
                var n = Mathf.RoundToInt((k.Count.mode == ParticleSystemCurveMode.TwoConstants ? UnityEngine.Random.Range(k.Count.constantMin, k.Count.constantMax) : k.Count.constant) * amount); if (n <= 0) { if (amount < 1f && UnityEngine.Random.value < amount) n = 1; else continue; }
                k.Ps.transform.SetPositionAndRotation(p + r * (k.Offset * scale), r * k.Local); var m = k.Ps.main; m.startSize = Times(k.Size, scale); if (k.Tall > 0f) m.startSizeY = m.startSizeZ = k.Tall * scale; m.startSpeed = Times(k.Speed, Mathf.Sqrt(scale));
                if (k.Tinted) m.startColor = new ParticleSystem.MinMaxGradient(k.A * tint, k.B * tint);
                k.Ps.Emit(n);
            }
        }
        /// <summary>A pooled copy that was just played: its tinted parts take this colour, as a burst's do.</summary>
        public void Dye(Color c)
        {
            _dye ??= Array.ConvertAll(tinted, s => s.main.startColor);
            for (var i = 0; i < tinted.Length; i++) { var m = tinted[i].main; var k = _dye[i]; m.startColor = k.mode == ParticleSystemGradientMode.TwoColors ? new ParticleSystem.MinMaxGradient(k.colorMin * c, k.colorMax * c) : new ParticleSystem.MinMaxGradient(k.color * c); }
        }
        /// <summary>Keeps the parts that simulate in local space on a moving gun.</summary>
        public void Stick(Vector3 p, Quaternion r) { foreach (var k in _parts) if (k.Stuck) k.Ps.transform.SetPositionAndRotation(p + r * k.Offset, r * k.Local); }
        static ParticleSystem.MinMaxCurve Times(ParticleSystem.MinMaxCurve c, float s) => c.mode == ParticleSystemCurveMode.TwoConstants ? new ParticleSystem.MinMaxCurve(c.constantMin * s, c.constantMax * s) : new ParticleSystem.MinMaxCurve(c.constant * s);
    }
}
