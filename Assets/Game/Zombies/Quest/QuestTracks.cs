using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// Bare foot prints of ash along the way that feet really have to take, from one place to another. Only the lantern shows them: the shader (QuestAsh) fades them with the distance to its flame, so they cost one draw and nothing on the CPU.
    /// The way is looked for again whenever something may have opened, until it is whole.
    /// </summary>
    public class QuestTracks : MonoBehaviour
    {
        const float Stride = 0.72f, Apart = 0.12f, Long = 0.31f, Wide = 0.126f; Vector3 _from, _to; Mesh _mesh; float _again; NavMeshPath _path; public int Prints { get; private set; } public bool Whole { get; private set; } public readonly List<Vector3> Steps = new(); GameObject _plain;

        public static QuestTracks Lay(Transform root, Vector3 from, Vector3 to) { var g = new GameObject("Tracks"); g.transform.SetParent(root, false); var t = g.AddComponent<QuestTracks>(); t._from = from; t._to = to; t._path = new NavMeshPath(); t.Look(); return t; }

        void Update() { if (Whole || Time.time < _again) return; Look(); }

        void Look()
        {
            _again = Time.time + 2f; if (!NavMesh.SamplePosition(_from, out var a, 2.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(_to, out var b, 2.5f, NavMesh.AllAreas) || !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, _path)) return;
            var whole = _path.status == NavMeshPathStatus.PathComplete; var corners = _path.corners; if (corners.Length < 2) return; var before = Prints; Steps.Clear(); var left = Stride * 0.5f; var turns = new List<Vector3>();
            for (var i = 1; i < corners.Length; i++) { var leg = corners[i] - corners[i - 1]; var len = leg.magnitude; if (len < 0.01f) continue; var dir = leg / len; var at = left; for (; at < len; at += Stride) { Steps.Add(corners[i - 1] + dir * at); turns.Add(dir); } left = at - len; }
            if (Steps.Count == before && !whole) return; Prints = Steps.Count; Whole = whole; Draw(turns);
        }

        /// <summary>One flat square a print on the floor under it, left and right by turns.</summary>
        void Draw(List<Vector3> turns)
        {
            var n = Steps.Count; var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var t = new int[n * 6]; var r = new System.Random(1814);
            for (var i = 0; i < n; i++)
            {
                var dir = turns[i]; var side = Vector3.Cross(Vector3.up, dir).normalized * (i % 2 == 0 ? -1f : 1f); var p = Steps[i] + side * Apart; var up = Vector3.up; if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 1.4f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) { p = h.point; up = h.normal; }
                p += up * 0.006f; Steps[i] = p; var ahead = Vector3.ProjectOnPlane(Quaternion.AngleAxis((float)r.NextDouble() * 14f - 7f, up) * dir, up).normalized; var right = Vector3.Cross(up, ahead); var foot = i % 2 == 0 ? 1f : 0f;
                for (var k = 0; k < 4; k++) { var x = k is 1 or 2 ? 0.5f : -0.5f; var y = k > 1 ? 0.5f : -0.5f; v[i * 4 + k] = p + right * (x * Wide) + ahead * (y * Long); uv[i * 4 + k] = new Vector2(foot > 0f ? 0.5f - x : 0.5f + x, 0.5f + y); }
                t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 3; t[i * 6 + 2] = i * 4 + 1; t[i * 6 + 3] = i * 4 + 1; t[i * 6 + 4] = i * 4 + 3; t[i * 6 + 5] = i * 4 + 2;
            }
            if (!_mesh) { _mesh = new Mesh { name = "Tracks", indexFormat = IndexFormat.UInt32 }; gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; var m = gameObject.AddComponent<MeshRenderer>(); var look = ZmArt.Material("QuestAsh"); m.sharedMaterial = look ? look : QuestArt.Paint(new Color(0.75f, 0.35f, 0.12f)); m.shadowCastingMode = ShadowCastingMode.Off; m.lightProbeUsage = LightProbeUsage.Off; m.reflectionProbeUsage = ReflectionProbeUsage.Off; }
            _mesh.Clear(); _mesh.vertices = v; _mesh.uv = uv; _mesh.triangles = t; _mesh.RecalculateNormals(); _mesh.RecalculateBounds();
        }
        void OnDestroy() { if (_mesh) Destroy(_mesh); }
    }
}
