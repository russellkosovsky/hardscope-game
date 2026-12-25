using UnityEngine;

namespace Hardscope
{
    /// <summary>A handful of gulls gliding in wide circles and now and then beating their wings. Only ever seen from far below, so each is three tiny meshes.</summary>
    public class Gulls : MonoBehaviour
    {
        public Mesh body, wing; public Material material; public int count = 7; public float radius = 16f;
        struct Bird { public Transform Root, Left, Right; public float Phase, Speed, Radius, Height; }
        Bird[] _birds;

        void Start()
        {
            _birds = new Bird[count];
            for (var i = 0; i < count; i++)
            {
                var root = Part("Gull", body, transform); var l = Part("Left", wing, root); var r = Part("Right", wing, root); r.localScale = new Vector3(-1, 1, 1);
                _birds[i] = new Bird { Root = root, Left = l, Right = r, Phase = i * 2.4f, Speed = 0.32f + 0.05f * (i % 3), Radius = radius * (0.55f + 0.17f * (i % 4)), Height = 2.2f * (i % 5) - 3f };
            }
        }
        Transform Part(string n, Mesh m, Transform parent) { var g = new GameObject(n); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform; }

        void Update()
        {
            var t = Time.time;
            for (var i = 0; i < _birds.Length; i++)
            {
                ref var b = ref _birds[i]; var a = t * b.Speed + b.Phase; var way = new Vector3(-Mathf.Sin(a), 0.12f * Mathf.Sin(a * 0.7f), Mathf.Cos(a));
                b.Root.SetLocalPositionAndRotation(new Vector3(Mathf.Cos(a) * b.Radius, b.Height + 1.6f * Mathf.Sin(a * 0.7f + b.Phase), Mathf.Sin(a) * b.Radius), Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, 18f));
                var beat = Mathf.SmoothStep(0, 1, Mathf.PingPong(t * 0.23f + b.Phase, 1f) * 2.6f - 1.5f); var flap = 9f + beat * 30f * Mathf.Sin(t * 13f + b.Phase); b.Left.localRotation = Quaternion.Euler(0, 0, -flap); b.Right.localRotation = Quaternion.Euler(0, 0, flap);
            }
        }
    }
}
