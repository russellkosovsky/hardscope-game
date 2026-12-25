using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Shared set-up for the zombies scenarios.</summary>
    static class ZmKit
    {
        public static ZmTestHero Hero;
        public const string Blackridge = "ZM_Blackridge", WhiteHouse = "ZM_WhiteHouse"; static string _map;
        /// <summary>The map under test: what a suite has set, else -hsMap, else Blackridge.</summary>
        public static string Map { get => _map ?? ScenarioRunner.Arg("-hsMap", Blackridge); set => _map = value; }
        /// <summary>The real player on that map.</summary>
        public static MatchConfig Real() { ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = Map }; }
        /// <summary>The doors a night begins with: the one out of the ward on Blackridge, elsewhere the cheapest ones that lead out of where one starts.</summary>
        public static List<ZmGate> FirstDoors(ZombiesMode m)
        {
            var home = MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].zone; var near = m.Gates.Where(g => g.Key == ZmGate.Lock.Money && ZmZones.Split(g.Zones).Contains(home)).ToList(); return near.Where(g => Map == Blackridge ? g.Zones == "ward,corridor" : g.Cost == near.Min(x => x.Cost)).ToList();
        }
        /// <summary>Every door, the power, and what only levers open.</summary>
        public static void OpenEverything(ZombiesMode m) { foreach (var g in m.Gates.ToList()) g.Open(m.Hero.transform.position); m.TurnPowerOn(); ZmBlastDoor.OpenNow(); }
        /// <summary>The walled-in room and its stair to the lawn, which only the secret opens. For checks of the floor and of who comes.</summary>
        public static void OpenSecretRoom() { if (ZmSecret.Current is not { } s) return; if (s.Wall) s.Wall.Open(0.2f); if (s.Stair) s.Stair.Open(0.2f); }
        public static MatchConfig Match(string scene) { ZombiesMode.HeroFactory = () => Hero = ZmTestHero.Create(); EnsureWeapons(); return new MatchConfig { mode = GameMode.Zombies, scene = scene }; }

        /// <summary>Until the armoury lands its catalog, a handful of plain guns so the economy can be tested.</summary>
        static void EnsureWeapons()
        {
            if (WeaponCatalog.Instance) return;
            var c = ScriptableObject.CreateInstance<WeaponCatalog>(); c.weapons = new[] { Gun("p9", "P9", WeaponClass.Pistol, 0, 38, 400), Gun("carbine", "VK-4 Carbine", WeaponClass.AssaultRifle, 1200, 32, 780), Gun("spx", "SPX-12", WeaponClass.Shotgun, 1500, 20, 90), Gun("ak", "KR-74", WeaponClass.AssaultRifle, 1400, 36, 640), Gun("longbow", "Longbow .338", WeaponClass.Sniper, 0, 120, 60), Gun("arc", "ARC-9", WeaponClass.Special, 0, 400, 120), Gun("lmg", "HMG-60", WeaponClass.Lmg, 0, 34, 600) };
            typeof(WeaponCatalog).GetField("_i", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, c);
        }
        static WeaponDef Gun(string id, string name, WeaponClass k, int wall, float damage, float rpm)
        {
            var w = ScriptableObject.CreateInstance<WeaponDef>(); w.id = id; w.displayName = name; w.weaponClass = k; w.wallCost = wall; w.rpm = rpm; w.damageByRange = new[] { new DamagePoint(0, damage) }; w.forgeName = name + " Mk II"; w.zombiesDamageMul = 2f; if (id == "spx") w.pellets = 8; return w;
        }
        static Camera _watch;
        /// <summary>A look at the scene from the best-placed of eight spots around a point, under the ceiling.</summary>
        public static void Watch(ScenarioRunner t, string name, Vector3 at, float distance = 4.5f, float height = 1.4f)
        {
            if (!_watch) { _watch = new GameObject("Watch").AddComponent<Camera>(); _watch.enabled = false; _watch.nearClipPlane = 0.05f; _watch.fieldOfView = 60; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(_watch).renderPostProcessing = true; }
            var eye = at + Vector3.up * 1.1f; var best = eye; var most = 0f;
            for (var i = 0; i < 8; i++) { var d = Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * distance + Vector3.up * height; var free = Physics.SphereCast(eye, 0.15f, d.normalized, out var h, d.magnitude, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? h.distance : d.magnitude; if (free > most + 0.01f) { most = free; best = eye + d.normalized * (free - 0.1f); } }
            _watch.transform.SetPositionAndRotation(best, Quaternion.LookRotation(eye - Vector3.up * 0.2f - best)); t.Shot(name, _watch);
        }
        public static ZombiesMode Mode => ZombiesMode.Current;
    }
}
