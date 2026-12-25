using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Are the steps where Treads says they are? Lays the drawn meshes of every flight on every map under a ray, walks up its middle in steps of a centimetre and compares. After changes to stairs:
    /// python3 -I Tools/u.py method Hardscope.EditorTools.TreadCheck.Run
    /// </summary>
    public static class TreadCheck
    {
        const int Drawn = 31;
        [MenuItem("Hardscope/Characters/Check the steps of all stairs")]
        public static void Run()
        {
            foreach (var path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Game/Maps" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                EditorSceneManager.OpenScene(path); Physics.SyncTransforms(); var name = System.IO.Path.GetFileNameWithoutExtension(path); var solid = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == Layers.Default && !c.isTrigger).OrderBy(c => c.name).ToArray(); var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.sharedMesh && f.TryGetComponent<MeshRenderer>(out var r) && r.enabled && !f.name.Contains("LOD1") && !f.name.Contains("LOD2")).ToArray();
                foreach (var c in solid)
                {
                    var b = c.bounds; if (b.size.y < 1f || !Slope(c, b, out var p, out var up)) continue; var made = new List<GameObject>();
                    foreach (var f in filters) if (f.GetComponent<MeshRenderer>().bounds.Intersects(b)) { var g = new GameObject("Drawn") { layer = Drawn, hideFlags = HideFlags.HideAndDontSave }; g.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation); g.transform.localScale = f.transform.lossyScale; g.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; made.Add(g); }
                    Physics.SyncTransforms(); var far = new List<float>(); var worst = 0f; var where = Vector3.zero; var count = 0; var steps = 0; var last = -9; for (var i = 0; i < 900 && c.Raycast(new Ray(new Vector3(p.x, b.max.y + 1, p.z), Vector3.down), out _, 9); i++) p -= Turned(c, ref up, p) * 0.01f;
                    for (var i = 0; i < 900; i++, p += Turned(c, ref up, p) * 0.01f)
                    {
                        if (!c.Raycast(new Ray(new Vector3(p.x, b.max.y + 1, p.z), Vector3.down), out var h, 9)) { if (i > 5) break; continue; } if (h.normal.y < 0.62f || !Treads.At(h, p, out var t)) continue; if (t.Index != last) { last = t.Index; steps++; }
                        if (t.Into < 0.012f || t.Depth - t.Into < 0.012f) continue;      // on the edge itself a centimetre decides
                        // The nearest drawn thing within half a step: rails, nets and signs are above, the stringers below.
                        var near = Physics.RaycastAll(new Vector3(p.x, h.point.y + 0.35f, p.z), Vector3.down, 0.75f, 1 << Drawn).OrderBy(x => Mathf.Abs(x.point.y - t.Y)).FirstOrDefault(); if (!near.collider) { count++; continue; } var d = Mathf.Abs(near.point.y - t.Y); far.Add(d); if (d > worst) { worst = d; where = p; }
                    }
                    // Far off: say what is drawn there instead.
                    if (far.Count(x => x > 0.03f) > far.Count / 5 && Slope(c, b, out p, out up)) { var there = new List<string>(); for (var i = -14; i < 14; i++) { var q = p + up * (i * 0.06f); if (c.Raycast(new Ray(new Vector3(q.x, b.max.y + 1, q.z), Vector3.down), out var h, 9) && Treads.At(h, q, out var t)) there.Add($"{i * 6}: ramp {h.point.y - b.min.y:0.00} step {t.Y - b.min.y:0.00} drawn {string.Join("/", Physics.RaycastAll(new Vector3(q.x, h.point.y + 0.6f, q.z), Vector3.down, 1.2f, 1 << Drawn).Select(x => (x.point.y - b.min.y).ToString("0.00")))}"); } Debug.Log("[HS] " + name + " " + c.name + " " + string.Join("; ", there)); }
                    foreach (var g in made) Object.DestroyImmediate(g); if (far.Count == 0 && count == 0) { Debug.Log($"[HS] {name} {c.transform.parent?.name}/{c.name} at {b.center:0.0}: a plain slope"); continue; } far.Sort();
                    Debug.Log($"[HS] {name} {c.transform.parent?.name}/{c.name} at {b.center:0.0}: {steps} steps, {far.Count(x => x > 0.03f) * 100f / Mathf.Max(1, far.Count):0.0} % of the way more than 3 cm off, middle {far[far.Count / 2] * 1000:0} mm, worst {worst * 100:0.0} cm at {where:0.00}, nothing drawn {count}");
                }
            }
        }
        /// <summary>A place on the flight, and which way is up. The middle of the box around it; for the curved ones the first place that will do.</summary>
        static bool Slope(Collider c, Bounds b, out Vector3 at, out Vector3 up)
        {
            for (var i = 0; i < 82; i++)
            {
                at = i == 0 ? b.center : new Vector3(Mathf.Lerp(b.min.x, b.max.x, ((i - 1) / 9 + 0.5f) / 9f), 0, Mathf.Lerp(b.min.z, b.max.z, ((i - 1) % 9 + 0.5f) / 9f));
                if (c.Raycast(new Ray(new Vector3(at.x, b.max.y + 1, at.z), Vector3.down), out var h, b.size.y + 2) && h.normal.y is < 0.95f and > 0.65f && Treads.At(h, h.point, out _)) { at = h.point; up = -new Vector3(h.normal.x, 0, h.normal.z).normalized; return true; }
            }
            at = up = Vector3.zero; return false;
        }
        static Vector3 Turned(Collider c, ref Vector3 up, Vector3 p) { if (c.Raycast(new Ray(p + Vector3.up * (c.bounds.max.y + 1 - p.y), Vector3.down), out var h, 9) && h.normal.y is > 0.62f and < 0.97f) up = -new Vector3(h.normal.x, 0, h.normal.z).normalized; return up; }
    }
}
