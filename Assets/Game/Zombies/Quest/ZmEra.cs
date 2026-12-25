using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// Which night it is outside: the winter gala, the fire of August 1814, or the morning after. One in the scene, filled by the map; the secret calls Go. What is left empty stays as it is. The change happens behind one dark breath, so nothing has to fade.
    /// Baked light stays: the fire of 1814 needs real lights under its roots.
    /// </summary>
    public class ZmEra : MonoBehaviour
    {
        public enum Era { Now, Then, Dawn }
        [Serializable] public class Look
        {
            [Tooltip("Shown in this night only")] public GameObject[] show = Array.Empty<GameObject>();
            public Material skybox;
            [Tooltip("Fog colour and density are only used when this is on")] public bool fog; public Color fogColour = Color.grey; public float fogDensity = 0.01f;
            [Tooltip("Sky, horizon and ground of the ambient light; black = stays")] public Color sky, horizon, ground;
            [Tooltip("Below 0 = stays")] public float sunIntensity = -1f; public Color sun = Color.white; public Vector3 sunEuler;
            [Tooltip("Its weight goes to 1 in this night, to 0 in the others")] public Volume volume;
        }
        public Light sunLight; public Look now = new(), then = new(), dawn = new();
        public static ZmEra Current { get; private set; } public static Era At { get; private set; } public static event Action<Era> Changed;

        void Awake() { Current = this; At = Era.Now; foreach (var l in new[] { then, dawn }) foreach (var g in l.show) if (g && Array.IndexOf(now.show, g) < 0) g.SetActive(false); /* most of the morning stands there tonight as well: wreck, sandbags, the broken wall */ if (then.volume) then.volume.weight = 0f; if (dawn.volume) dawn.volume.weight = 0f; HouseMood.Now = HouseMood.Kind.Gala; }
        void OnDestroy() { if (Current != this) return; Current = null; At = Era.Now; HouseMood.Now = HouseMood.Kind.Gala; }

        /// <summary>A map without this component still gets a red sky and a pale morning.</summary>
        public static ZmEra Ensure()
        {
            if (Current) return Current; var e = new GameObject("Era").AddComponent<ZmEra>(); e.sunLight = RenderSettings.sun; e.now = Taken(e.sunLight); var sky = RenderSettings.skybox;
            e.then = new Look { skybox = Tinted(sky, new Color(0.9f, 0.28f, 0.1f)), fog = true, fogColour = new Color(0.16f, 0.045f, 0.02f), fogDensity = Mathf.Max(0.012f, RenderSettings.fogDensity), sky = new Color(0.32f, 0.1f, 0.05f), horizon = new Color(0.4f, 0.13f, 0.05f), ground = new Color(0.1f, 0.04f, 0.03f), sunIntensity = 0.7f, sun = new Color(1f, 0.42f, 0.18f), sunEuler = e.sunLight ? e.sunLight.transform.eulerAngles : Vector3.zero };
            e.dawn = new Look { skybox = Tinted(sky, new Color(1f, 0.86f, 0.74f)), fog = true, fogColour = new Color(0.62f, 0.55f, 0.52f), fogDensity = RenderSettings.fogDensity * 0.6f, sky = new Color(0.5f, 0.53f, 0.6f), horizon = new Color(0.6f, 0.5f, 0.44f), ground = new Color(0.25f, 0.24f, 0.25f), sunIntensity = 1.3f, sun = new Color(1f, 0.82f, 0.62f), sunEuler = new Vector3(9f, 118f, 0f) }; return e;
        }
        static Look Taken(Light sun) => new() { skybox = RenderSettings.skybox, fog = RenderSettings.fog, fogColour = RenderSettings.fogColor, fogDensity = RenderSettings.fogDensity, sky = RenderSettings.ambientSkyColor, horizon = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor, sunIntensity = sun ? sun.intensity : -1f, sun = sun ? sun.color : Color.white, sunEuler = sun ? sun.transform.eulerAngles : Vector3.zero };
        static Material Tinted(Material sky, Color c) { if (!sky) return null; var m = new Material(sky); foreach (var p in new[] { "_Tint", "_SkyTint" }) if (m.HasProperty(p)) m.SetColor(p, c); return m; }

        /// <summary>The light sinks, everything changes at the darkest moment, and it comes back.</summary>
        public void Go(Era to, float seconds) { if (At == to) return; StopAllCoroutines(); StartCoroutine(Turn(to, seconds)); }
        IEnumerator Turn(Era to, float seconds) { if (seconds > 0f && ZombiesMode.Current) { ZombiesMode.Current.Gloom.Sink(0f, 1f, seconds * 0.4f, seconds * 0.12f, seconds * 0.48f); yield return new WaitForSeconds(seconds * 0.45f); } Set(to); }

        void Set(Era to)
        {
            At = to; var l = to == Era.Now ? now : to == Era.Then ? then : dawn; foreach (var o in new[] { now, then, dawn }) { foreach (var g in o.show) if (g && Array.IndexOf(l.show, g) < 0) g.SetActive(false); if (o.volume) o.volume.weight = o == l ? 1f : 0f; } foreach (var g in l.show) if (g) g.SetActive(true);
            if (l.skybox) RenderSettings.skybox = l.skybox; if (l.fog) { RenderSettings.fog = true; RenderSettings.fogColor = l.fogColour; RenderSettings.fogDensity = l.fogDensity; } if (l.sky.maxColorComponent > 0f) RenderSettings.ambientSkyColor = RenderSettings.ambientLight = l.sky; if (l.horizon.maxColorComponent > 0f) RenderSettings.ambientEquatorColor = l.horizon; if (l.ground.maxColorComponent > 0f) RenderSettings.ambientGroundColor = l.ground;
            if (sunLight && l.sunIntensity >= 0f) { sunLight.intensity = l.sunIntensity; sunLight.color = l.sun; if (l.sunEuler != Vector3.zero) sunLight.transform.rotation = Quaternion.Euler(l.sunEuler); }
            HouseMood.Now = to == Era.Then ? HouseMood.Kind.Fire1814 : to == Era.Dawn ? HouseMood.Kind.Morning : HouseMood.Kind.Gala; Changed?.Invoke(to);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; At = Era.Now; Changed = null; }
    }
}
