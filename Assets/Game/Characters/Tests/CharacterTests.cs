using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope.Tests
{
    public class CharacterTests
    {
        static readonly string[] Prefabs = { "Soldier", "Undead_Walker", "Undead_Hound", "Undead_Brute", "Undead_Detail", "Undead_Burster", "Undead_Wailer", "Undead_Butler", "Undead_Gardener", "Undead_General", "Undead_GoodBoy" };

        [Test] public void LimbReachesItsTargetAndKeepsBoneLengths()
        {
            Transform T(string n, Transform p, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(p, false); t.position = at; return t; }
            var a = T("a", null, Vector3.zero); var b = T("b", a, new Vector3(0.2f, -0.2f, 0)); var c = T("c", b, new Vector3(0.38f, -0.38f, 0.1f)); var l1 = b.localPosition.magnitude; var l2 = c.localPosition.magnitude; var hinge = Vector3.Cross(b.position, c.position - b.position).normalized;
            for (var i = 0; i < 30; i++)
            {
                var target = Random.onUnitSphere * Random.Range(0.12f, 0.5f); Limb.Reach(a, b, c, target, new Vector3(0, -1, 0), hinge); Assert.Less(Vector3.Distance(c.position, target), 0.002f); Assert.AreEqual(l1, Vector3.Distance(a.position, b.position), 1e-3f); Assert.AreEqual(l2, Vector3.Distance(b.position, c.position), 1e-3f);
            }
            Object.DestroyImmediate(a.gameObject);
        }

        [Test] public void PrefabsAreComplete([ValueSource(nameof(Prefabs))] string name)
        {
            var p = Resources.Load<GameObject>(name); Assert.IsNotNull(p); Assert.IsTrue(p.GetComponent<SoldierVisual>() || p.GetComponent<UndeadVisual>()); var rig = p.GetComponentInChildren<BodyRig>(); Assert.IsTrue(rig.bones.All(b => b && b.localRotation == Quaternion.identity), "saved in the reference pose"); Assert.AreEqual(3, rig.lods.Length);
            var boxes = p.GetComponentsInChildren<Hitbox>(true); Assert.IsTrue(boxes.All(h => h.gameObject.layer == Layers.Hitbox && h.GetComponent<Collider>())); foreach (var z in new[] { HitZone.Head, HitZone.Neck, HitZone.Chest, HitZone.Stomach, HitZone.Leg }) Assert.IsTrue(boxes.Any(h => h.Zone == z), z.ToString());
            var doll = p.GetComponent<Ragdoll>(); Assert.AreEqual(doll.bodies.Length - 1, doll.joints.Length); Assert.IsTrue(doll.bodies.All(b => b.isKinematic)); Assert.IsTrue(doll.colliders.All(c => !c.enabled && c.gameObject.layer == Layers.Ragdoll));
        }

        /// <summary>Vertices that sit on one point must hang on the same bones, or the skin opens between triangles when the body bends.</summary>
        [Test] public void SkinHasNoCracks()
        {
            var bodies = Prefabs.Select(n => n + ".prefab").Concat(new[] { "gala", "garden", "staff", "hazmat", "night" }.Select(n => $"Wardrobe_{n}.asset")).SelectMany(n => UnityEditor.AssetDatabase.GetDependencies($"Assets/Game/Characters/Resources/{n}")).Distinct().Select(UnityEditor.AssetDatabase.LoadAssetAtPath<BodyAsset>).Where(b => b).ToArray(); Assert.GreaterOrEqual(bodies.Length, 41);
            foreach (var b in bodies) foreach (var m in b.lods)
            {
                var at = new System.Collections.Generic.Dictionary<Vector3Int, BoneWeight>(); var v = m.vertices; var w = m.boneWeights; var c = m.colors32; var open = 0;
                for (var i = 0; i < v.Length; i++)
                {
                    if (c[i].r >= 56) continue; var key = Vector3Int.RoundToInt(v[i] * 10000f); if (!at.TryGetValue(key, out var first)) { at[key] = w[i]; continue; }
                    if (first.boneIndex0 != w[i].boneIndex0 && Mathf.Abs(first.weight0 - w[i].weight0) > 0.02f || Mathf.Abs(first.weight0 - w[i].weight0) > 0.05f) open++;
                }
                Assert.Less(open, v.Length * 0.004f, m.name);      // pieces laid over one another may touch by chance
            }
        }

        /// <summary>The maps' steps have no colliders, only a ramp over them: where a step is must follow from that ramp. (All flights of all maps: TreadCheck.)</summary>
        [Test] public void StepsAreFoundUnderTheirRamp()
        {
            const int n = 11; const float rise = 2f, run = 3.2f, depth = run / n, height = rise / n; const float a = -depth * 0.5f, b = run - depth * 0.2f; var go = new GameObject("Flight"); go.transform.position = new Vector3(500, 20, 500);      // as MapKit.Stairs makes it
            var mesh = new Mesh { name = "Flight_Ramp", vertices = new[] { new Vector3(-1, 0, a), new Vector3(1, 0, a), new Vector3(1, rise, b), new Vector3(-1, rise, b) }, triangles = new[] { 0, 3, 2, 0, 2, 1 } }; go.AddComponent<MeshCollider>().sharedMesh = mesh; Physics.SyncTransforms();
            for (var z = 0.01f; z < b - 0.01f; z += 0.04f)
            {
                var p = go.transform.position + new Vector3(0.2f, 3f, z); Assert.IsTrue(Physics.Raycast(p, Vector3.down, out var h, 9f, Layers.SightMask)); Assert.IsTrue(Treads.At(h, p, out var t)); var step = Mathf.Min(n - 1, Mathf.FloorToInt(z / depth));
                Assert.AreEqual(step, t.Index); Assert.AreEqual(go.transform.position.y + (step + 1) * height, t.Y, 0.002f); Assert.AreEqual(z - step * depth, t.Into, 0.004f); Assert.AreEqual(depth, t.Depth, 0.002f); Assert.Greater(t.Up.z, 0.99f); Assert.AreEqual(t.Y + height, t.Along(depth).Y, step < n - 1 ? 0.002f : 9f);
            }
            Object.DestroyImmediate(go); Object.DestroyImmediate(mesh);
        }

        /// <summary>In every gait of a soldier the foot that carries him rolls over one spot on the floor, the left one around FootHold.Mid of the stride, the right one half a stride later: by that clock the code mixes the loops.</summary>
        [Test] public void StandingFeetStayWhereTheyAre()
        {
            var clips = UnityEditor.AssetDatabase.LoadAssetAtPath<ClipSet>("Assets/Game/Characters/Clips/SoldierClips.asset"); var go = Object.Instantiate(Resources.Load<GameObject>("Soldier")); var rig = go.GetComponentInChildren<BodyRig>(); var root = go.GetComponentInChildren<Animator>().gameObject;
            var body = UnityEditor.AssetDatabase.LoadAssetAtPath<BodyAsset>("Assets/Game/Characters/Bodies/Alpha_1/Alpha_1.asset"); rig.Wear(body); var gaits = clips.entries.Where(e => new[] { "Walk", "Run", "CrouchWalk", "Sprint" }.Contains(e.name.Split('_')[0])).ToArray(); Assert.AreEqual(27, gaits.Length);
            foreach (var e in gaits) foreach (var foot in new[] { Bone.L_Foot, Bone.R_Foot })
            {
                Assert.That(e.hit, Is.InRange(0.15f, 0.65f), e.name); var heel = Vector3.zero; var ball = Vector3.zero; var slip = 0f; var j = body.joints; var size = rig.Root.localScale.x; const int n = 24;
                for (var k = 0; k <= n; k++)
                {
                    var u = ((float)k / n - 0.5f) * 0.9f * e.hit; var t = Mathf.Repeat(FootHold.Mid + u + (foot == Bone.R_Foot ? 0.5f : 0f), 1f) * e.clip.length; e.clip.SampleAnimation(root, t); var gone = new Vector3(e.velocity.x, 0, e.velocity.y) * (u * e.clip.length * size); var a = rig[foot]; var b = rig[foot + 1];
                    var h = a.position + a.rotation * new Vector3(0, -j[(int)foot].y, -0.055f) * size + gone; var l = b.position + b.rotation * new Vector3(0, -j[(int)foot + 1].y, 0) * size + gone; Assert.That(Mathf.Min(h.y, l.y), Is.InRange(-0.015f, 0.015f), $"{e.name} {foot} {u:0.00}");
                    if (k > 0) { var d = h.y < l.y ? h - heel : l - ball; d.y = 0; slip += d.magnitude; } heel = h; ball = l;
                }
                Assert.Less(slip, 0.02f, $"{e.name} {foot}");
            }
            Object.DestroyImmediate(go);
        }

        [Test] public void SquadsAndHordesAreVaried()
        {
            var bodies = Resources.LoadAll<GameObject>("").Where(g => g.GetComponent<UndeadBody>()).ToDictionary(g => g.name, g => g.GetComponent<UndeadBody>().BodyCount); Assert.GreaterOrEqual(bodies["Undead_Walker"], 6);
        }

        /// <summary>What has the same place in two lines of a movement stays exactly there, and does not swing past it before or after.</summary>
        [Test] public void AHandOnTheGroundDoesNotSlide()
        {
            float[] Line(float t, float x) { var l = new float[PoseTable.Columns]; l[0] = t; l[PoseTable.HandL] = x; l[PoseTable.HandL + 1] = x > 0.2f ? PoseTable.Lies : 0.4f; return l; }
            var table = new PoseTable(Line(0f, 0f), Line(0.3f, 0.3f), Line(0.9f, 0.3f), Line(1.1f, 0.1f)); var row = new float[PoseTable.Size]; var left = new float[PoseTable.Size];
            for (var t = 0f; t <= 1.1f; t += 0.01f) { table.Read(t, row); Assert.LessOrEqual(row[PoseTable.HandL], 0.3001f); if (t < 0.3f || t > 0.9f) continue; Assert.AreEqual(0.3f, row[PoseTable.HandL], 1e-4f); Assert.AreEqual(1f, row[PoseTable.GripL], 1e-4f); table.Read(t, left, true); Assert.AreEqual(-0.3f, left[PoseTable.HandR], 1e-4f); }
        }
    }
}
