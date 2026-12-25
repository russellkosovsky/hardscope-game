using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// 4. The open line wakes three stone eagles: in the Rose Garden, in the theatre, in the Centre Hall upstairs. Their eyes burn. The dead who fall near one feed it: ash flies into it and its wings rise a little each time. Full, it holds out a bronze feather.
    /// A photograph drops out of the switchboard and shows where they are.
    /// </summary>
    public sealed class EaglesPart : SecretPart
    {
        public override SecretStep Step => SecretStep.Eagles;
        public const int Fill = 10; public const float Reach = 12f; const float Spread = 62f;
        public sealed class Eagle { public QuestMark At; public Transform Body, Left, Right, Beak; public Renderer Eyes; public Light Glow; public int Fed, Coming; public float Up; public bool Full, Taken; public GameObject Feather; public Quaternion LeftHome, RightHome; public QuestSpot Spot; }
        public readonly Eagle[] All = new Eagle[3]; static readonly string[] Ids = { "eagle_rose", "eagle_theatre", "eagle_upstairs" }; readonly List<RenderTexture> _shots = new(); readonly List<Material> _own = new(); public QuestPaper Photo { get; private set; } int _toShoot = -1; readonly MeshRenderer[] _frames = new MeshRenderer[3];

        public override void Build()
        {
            for (var i = 0; i < 3; i++)
            {
                var e = All[i] = new Eagle { At = S.Mark(Ids[i], i == 0 ? "switchboard" : Ids[0], 5f) }; e.Body = S.Put(e.At, Ids[i]); var m = QuestArt.Model("Eagle", e.Body); e.Left = QuestArt.Part(m, "WingL"); e.Right = QuestArt.Part(m, "WingR"); e.Beak = QuestArt.Part(m, "Beak"); var eyes = QuestArt.Part(m, "Eyes"); e.Eyes = eyes ? eyes.GetComponent<Renderer>() : null; var mid = Vector3.forward * 0.45f;
                if (!e.Left)
                {
                    QuestArt.Block(e.Body, "Plinth", PrimitiveType.Cube, mid + Vector3.up * 0.4f, new Vector3(0.75f, 0.8f, 0.75f), QuestArt.Stone); QuestArt.Block(e.Body, "Breast", PrimitiveType.Capsule, mid + Vector3.up * 1.2f, new Vector3(0.36f, 0.42f, 0.34f), QuestArt.Stone); QuestArt.Block(e.Body, "Head", PrimitiveType.Sphere, mid + new Vector3(0, 1.7f, 0.06f), Vector3.one * 0.22f, QuestArt.Stone); QuestArt.Block(e.Body, "Bill", PrimitiveType.Cube, mid + new Vector3(0, 1.67f, 0.2f), new Vector3(0.05f, 0.06f, 0.12f), QuestArt.Brass, new Vector3(20, 0, 0)); e.Eyes = QuestArt.Block(e.Body, "Eyes", PrimitiveType.Cube, mid + new Vector3(0, 1.74f, 0.145f), new Vector3(0.14f, 0.025f, 0.03f), QuestArt.Stone).GetComponent<Renderer>(); e.Beak = QuestArt.Pivot(e.Body, "Beak", mid + new Vector3(0, 1.64f, 0.3f));
                    foreach (var x in new[] { -1f, 1f }) { var w = QuestArt.Pivot(e.Body, x > 0 ? "WingL" : "WingR", mid + new Vector3(0.17f * x, 1.42f, -0.04f)); QuestArt.Block(w, "Wing", PrimitiveType.Cube, new Vector3(0.05f * x, -0.32f, 0), new Vector3(0.1f, 0.72f, 0.3f), QuestArt.Stone); if (x > 0) e.Left = w; else e.Right = w; }
                }
                e.LeftHome = e.Left.localRotation; e.RightHome = e.Right.localRotation; if (!e.Beak) e.Beak = QuestArt.Pivot(e.Body, "Beak", mid + new Vector3(0, 1.64f, 0.3f)); QuestArt.Solid(e.Body, mid + Vector3.up, new Vector3(0.8f, 2f, 0.8f)); e.Glow = QuestArt.Lamp(e.Body, mid + new Vector3(0, 1.8f, 0.55f), QuestArt.Ember, 0f, 5f); e.Glow.enabled = false;
                e.Spot = QuestSpot.On(e.Body, "Feather", mid + new Vector3(0, 1.4f, 0.4f), new Vector3(1.2f, 1.4f, 1.2f), () => e.Full && !e.Taken ? "Take the feather" : null, () => Take(e));
            }
            GameEvents.ActorKilled += Fell;
        }
        public override void Close() { GameEvents.ActorKilled -= Fell; foreach (var t in _shots) { t.Release(); Object.Destroy(t); } foreach (var m in _own) Object.Destroy(m); }

        public override void Begin()
        {
            foreach (var e in All) { QuestArt.Glow(e.Eyes, QuestArt.Ember * 4f, QuestArt.Ember); e.Glow.enabled = true; Play("eagle_wake", e.At.Point(0, 1.6f, 0.4f)); }
            var b = S.Mark("switchboard"); Photo = QuestPaper.Make("Photograph", "photograph", Mode.WorldRoot, b.Point(-0.1f, 0.825f, 0.38f), b.Turn * Quaternion.Euler(-80f, 8f, 0), new Vector2(0.24f, 0.17f), Front, Back); _toShoot = 0;
        }
        /// <summary>One print with three pictures on it, taken where they stand.</summary>
        void Front(Transform t)
        {
            var look = ZmArt.Material("QuestPhoto"); for (var i = 0; i < 3; i++) { Material m; if (look) _own.Add(m = new Material(look)); else m = QuestArt.Paint(new Color(0.3f, 0.26f, 0.2f)); _frames[i] = QuestArt.Flat(t, "Picture" + i, new Vector3(0.075f - 0.075f * i, 0.008f, 0.0015f), new Vector2(0.07f, 0.125f), m); }
        }
        static void Back(Transform t) => QuestArt.Words(t, "The three who keep the house.\nThey eat what falls at their feet.\nThey are hungry since 1814.", new Vector3(0, 0.005f, 0.002f), 0.0155f, 0.21f, new Color(0.12f, 0.1f, 0.2f)).Written().Boxed(0.21f, 0.12f);

        /// <summary>One a frame: three pictures at once would be felt.</summary>
        void Shoot(int i)
        {
            var rt = new RenderTexture(256, 456, 24, RenderTextureFormat.ARGBHalf); _shots.Add(rt); var e = All[i]; var g = new GameObject("Photographer"); var cam = g.AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 62f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f; cam.cullingMask = ~(1 << Layers.Viewmodel | 1 << Layers.Actor | 1 << Layers.Ragdoll | 1 << Layers.Player | 1 << 5); cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var from = e.At.Point(0, 1.5f, 0.9f); var way = e.At.Turn * new Vector3(0.9f, 0.25f, 2.6f); var far = Physics.SphereCast(from, 0.2f, way.normalized, out var h, way.magnitude, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : way.magnitude; g.transform.position = from + way.normalized * far; g.transform.LookAt(e.At.Point(0, 1.35f, 0.4f)); var lamp = QuestArt.Lamp(g.transform, Vector3.zero, Color.white, 5f, 10f);
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; Object.Destroy(lamp.gameObject); Object.Destroy(g); if (_own.Count > i) _own[i].SetTexture("_BaseMap", rt);
        }

        void Fell(KillInfo k)
        {
            if (!Begun || Done || k.Victim is not ZombieActor z || !z.Inside) return; Eagle near = null; var d = Reach; foreach (var e in All) { if (e.Fed + e.Coming >= Fill) continue; var to = z.transform.position - e.At.At; if (Mathf.Abs(to.y) < 2.6f && to.magnitude < d) { d = to.magnitude; near = e; } } if (near == null) return;
            near.Coming++; QuestAshes.Fly(z.BodyCenter, () => near.At.Point(0, 1.35f, 0.5f), QuestArt.Ember, () => Eat(near));
        }
        void Eat(Eagle e)
        {
            e.Coming--; if (e.Full) return; e.Fed++; S.State.Progress(); var at = e.At.Point(0, 1.5f, 0.4f); Play("ash_in", at, 1f, 0.85f + 0.3f * e.Fed / Fill); S.Once("ASH FLIES INTO THE EAGLE", "Its wings rise a little"); if (e.Fed % 5 == 0) Play("eagle_wings", at); if (e.Fed < Fill) return;
            e.Full = true; S.Right(at); S.Say("THE EAGLE IS FULL", "It holds out a feather"); Play("eagle_full", at); Services.Vfx.Shake(at, 0.35f, 10f); e.Feather = new GameObject("Feather"); e.Feather.transform.SetParent(e.Beak, false); if (!QuestArt.Model("Feather", e.Feather.transform)) DrawFeather(e.Feather.transform);
        }
        public static void DrawFeather(Transform t) { QuestArt.Block(t, "Vane", PrimitiveType.Cube, new Vector3(0, -0.13f, 0), new Vector3(0.055f, 0.24f, 0.006f), new Color(0.6f, 0.36f, 0.14f)); QuestArt.Block(t, "Quill", PrimitiveType.Cube, new Vector3(0, -0.15f, 0.004f), new Vector3(0.008f, 0.34f, 0.008f), QuestArt.Brass); }
        void Take(Eagle e)
        {
            e.Taken = true; S.Feathers++; if (e.Feather) Object.Destroy(e.Feather); Play("feather", e.Beak.position); QuestArt.Glow(e.Eyes, QuestArt.Ember * 0.7f, QuestArt.Ember * 0.5f); var n = 0; foreach (var x in All) if (x.Taken) n++;
            S.Say("A BRONZE FEATHER", n == 1 ? "The first of three" : n == 2 ? "The second of three" : "The last of three"); if (n == 3) S.Finish(Step); else S.State.Progress();
        }

        public override void Tick(float dt, float now)
        {
            if (_toShoot >= 0 && _toShoot < 3) Shoot(_toShoot++);
            foreach (var e in All)
            {
                var want = e.Taken ? 1f : (float)e.Fed / Fill; if (e.Up != want) { e.Up = Mathf.MoveTowards(e.Up, want, dt * 0.35f); var a = Spread * Mathf.SmoothStep(0, 1, e.Up); e.Left.localRotation = Quaternion.Euler(0, 0, a) * e.LeftHome; e.Right.localRotation = Quaternion.Euler(0, 0, -a) * e.RightHome; }
                if (e.Glow.enabled) e.Glow.intensity = e.Taken ? 0.3f : (0.9f + 1.6f * e.Up) * (0.8f + 0.3f * Mathf.PerlinNoise(now * 2f, e.At.At.x));
            }
        }
        public override void Nearby(List<QuestMark> to) { foreach (var e in All) if (!e.Taken) to.Add(e.At); }
        public override QuestMark Next() { QuestMark best = null; var d = 1e9f; foreach (var e in All) if (!e.Taken && FromHero(e.At.At) < d) { d = FromHero(e.At.At); best = e.At; } return best; }
        public override void Solve() { foreach (var e in All) { while (e.Fed < Fill) { e.Coming++; Eat(e); } if (!e.Taken) Take(e); } }
    }
}
