using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Where attachments sit, in the gun's own space like the rigs: metres, +Y up, +Z to the muzzle. Measured on the source models, set by Armoury.Build, used by Core/GearModels.cs.
    /// Sight: top of the rail; on the LMG and the SMG-45 it stands a little higher, so that the glass clears the iron sights (the model's foot reaches down to the rail).
    /// The AK has no rail: its sights bring a bridge over the dust cover. Muzzle: where a sleeve that covers the gun's own flash hider begins. Magazine: middle of the floor plate, -Y out of the gun the way the magazine grows; plate = its width and length.
    /// </summary>
    public static class GearMounts
    {
        public sealed class Row { public Vector3 Sight, Muzzle, Magazine; public float Rail, Pitch; public string Bone; public Vector2 Plate; }

        public static readonly Dictionary<string, Row> Table = new()
        {
            ["carbine"] = new() { Sight = new(0, .1603f, .045f), Rail = .1603f, Muzzle = new(0, .1286f, .4985f), Magazine = new(0, -.0499f, .1492f), Pitch = -17.7f, Bone = "gun_clip", Plate = new(.022f, .046f) },
            ["smg9"] = new() { Sight = new(0, .137f, .045f), Rail = .137f, Muzzle = new(0, .111f, .353f), Magazine = new(0, -.1125f, .189f), Bone = "gun_mag", Plate = new(.032f, .038f) },
            ["ak"] = new() { Sight = new(0, .151f, .12f), Rail = .1465f, Muzzle = new(0, .111f, .5495f), Magazine = new(0, -.0938f, .2059f), Pitch = -30.8f, Bone = "gun_mag", Plate = new(.024f, .066f) },
            ["smg45"] = new() { Sight = new(0, .161f, .13f), Rail = .1555f, Muzzle = new(0, .115f, .389f), Magazine = new(0, -.1101f, .2536f), Pitch = -12.9f, Bone = "gun_clip", Plate = new(.030f, .043f) },
            ["lmg"] = new() { Sight = new(0, .182f, .13f), Rail = .167f, Muzzle = new(0, .1277f, .6365f), Magazine = new(0, .0022f, .2206f), Bone = "gun_mag", Plate = new(.071f, .067f) },
            ["longbow"] = new() { Muzzle = new(0, .0862f, .7445f), Magazine = new(0, -.0305f, .0414f), Pitch = -4.5f, Bone = "gun_mag", Plate = new(.030f, .101f) },
            ["warden"] = new() { Muzzle = new(0, .0955f, .702f), Magazine = new(0, .0124f, .1441f), Pitch = -3.5f, Bone = "gun_clip", Plate = new(.028f, .053f) },
            ["reaper"] = new() { Muzzle = new(0, .1133f, .569f), Magazine = new(0, -.0621f, -.1157f), Pitch = -3f, Bone = "gun_mag", Plate = new(.038f, .104f) },
            ["p9"] = new() { Muzzle = new(0, .125f, .2915f), Magazine = new(0, -.0303f, .085f), Pitch = 6.7f, Bone = "gun_clip", Plate = new(.026f, .037f) },
        };

        static IEnumerable<(GearSlot slot, string bone, Vector3 at, Quaternion turn)> Of(string id, RigData r)
        {
            if (!Table.TryGetValue(id, out var m)) yield break;
            if (m.Sight != default) yield return (GearSlot.Sight, r.sight.bone, m.Sight, Quaternion.identity); yield return (GearSlot.Muzzle, r.sight.bone, m.Muzzle, Quaternion.identity); yield return (GearSlot.Magazine, m.Bone, m.Magazine, Quaternion.Euler(m.Pitch, 0, 0));
        }
        public static void Hands(string id, RigData r, Func<string, string, Vector3, Quaternion, Transform> socket) { foreach (var (slot, bone, at, turn) in Of(id, r)) socket(GearModels.Mount(slot), bone, at, turn); }
        public static void World(string id, RigData r, Func<string, Vector3, Quaternion, Transform> socket) { foreach (var (slot, _, at, turn) in Of(id, r)) socket(GearModels.Mount(slot), at - r.grip.V, turn); }

        // ---- pictures: WeaponSheets with -gear holo,suppressor,extended for every gun, or -gear "ak=dot,brake;p9=suppressor"

        public static WeaponDef Fitted(string id) { var set = new GunSetup(); var all = ScenarioRunner.Arg("-gear") ?? ""; if (all.Contains('=')) all = Array.Find(all.Split(';'), x => x.StartsWith(id + "="))?[(id.Length + 1)..] ?? ""; foreach (var p in all.Split(',')) if (Gear.Part(p) is { } part) set[part.Slot] = p; return Gear.Fit(WeaponCatalog.Get(id), set); }
    }
}
