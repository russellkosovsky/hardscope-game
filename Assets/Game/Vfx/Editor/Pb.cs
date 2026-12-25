using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>A sheet of simulated gas and how it is played; made by Tools/vfx/make_blasts.py.</summary>
    class Film
    {
        public readonly int Columns, Rows; public readonly float Wide, Ground, Seconds; public readonly float[] Age, Picture, Size;
        public Film(int columns, int rows, float wide, float ground, float seconds, float[] age, float[] picture, float[] size) { Columns = columns; Rows = rows; Wide = wide; Ground = ground; Seconds = seconds; Age = age; Picture = picture; Size = size; }
    }

    /// <summary>Short way to describe one particle layer. Times in seconds, sizes in metres.</summary>
    class Pb
    {
        public readonly ParticleSystem S; readonly ParticleSystemRenderer _r;
        static readonly List<ParticleSystemVertexStream> Streams = new() { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.SizeX };
        public Pb(Transform root, string name, Material m)
        {
            var g = new GameObject(name); g.transform.SetParent(root, false); g.layer = root.gameObject.layer; S = g.AddComponent<ParticleSystem>(); S.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); _r = g.GetComponent<ParticleSystemRenderer>(); _r.sharedMaterial = m; _r.SetActiveVertexStreams(Streams); _r.shadowCastingMode = ShadowCastingMode.Off; _r.receiveShadows = false; _r.lightProbeUsage = LightProbeUsage.Off; _r.reflectionProbeUsage = ReflectionProbeUsage.Off; _r.maxParticleSize = 6f; _r.sortMode = ParticleSystemSortMode.OldestInFront;
            var a = S.main; a.loop = false; a.playOnAwake = false; a.duration = 1f; a.simulationSpace = ParticleSystemSimulationSpace.World; a.scalingMode = ParticleSystemScalingMode.Hierarchy; a.maxParticles = 200; a.startSpeed = 0; a.gravityModifier = 0; a.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; a.emitterVelocityMode = ParticleSystemEmitterVelocityMode.Transform;
            var e = S.emission; e.rateOverTime = 0; var s = S.shape; s.enabled = false;
        }
        static ParticleSystem.MinMaxCurve R(float a, float b) => a == b ? new ParticleSystem.MinMaxCurve(a) : new ParticleSystem.MinMaxCurve(a, b);
        public Pb Burst(float min, float max = -1, float delay = 0, float chance = 1) { var e = S.emission; var b = new ParticleSystem.Burst(delay, R(min, max < 0 ? min : max)) { probability = chance }; e.SetBursts(new[] { b }); return this; }
        public Pb Rate(float perSecond, float duration = 0) { var e = S.emission; e.rateOverTime = perSecond; var m = S.main; if (duration <= 0) m.loop = true; else m.duration = duration; return this; }
        public Pb Delay(float d) { var m = S.main; m.startDelay = d; return this; }
        public Pb Prewarm() { var m = S.main; m.prewarm = true; return this; }
        public Pb Life(float a, float b = -1) { var m = S.main; m.startLifetime = R(a, b < 0 ? a : b); return this; }
        public Pb Speed(float a, float? b = null) { var m = S.main; m.startSpeed = R(a, b ?? a); return this; }
        public Pb Size(float a, float b = -1) { var m = S.main; m.startSize = R(a, b < 0 ? a : b); return this; }
        /// <summary>Size over life; most of the growth happens early, like real smoke.</summary>
        public Pb Grow(float from, float to, float early = 0.35f) { var s = S.sizeOverLifetime; s.enabled = true; var top = Mathf.Max(from, to); s.size = new ParticleSystem.MinMaxCurve(top, new AnimationCurve(new Keyframe(0, from / top, 0, (to - from) / top / early * 0.9f), new Keyframe(early, Mathf.Lerp(from, to, 0.62f) / top), new Keyframe(1, to / top))); return this; }
        /// <summary>After Size: so many times wider than high.</summary>
        public Pb Wide(float k) { var m = S.main; var s = m.startSize; m.startSize3D = true; m.startSizeX = R(s.constantMin * k, s.constantMax * k); m.startSizeY = m.startSizeZ = R(s.constantMin, s.constantMax); return this; }
        public Pb Color(Color a, Color? b = null) { var m = S.main; m.startColor = b is { } c ? new ParticleSystem.MinMaxGradient(a, c) : new ParticleSystem.MinMaxGradient(a); return this; }
        /// <summary>Alpha over life as (time, alpha) pairs.</summary>
        public Pb Alpha(params (float t, float a)[] k) { var c = S.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(UnityEngine.Color.white, 0) }, System.Array.ConvertAll(k, x => new GradientAlphaKey(x.a, x.t))); c.color = g; return this; }
        public Pb Fade(float hold = 0.2f) => Alpha((0, 1), (hold, 1), (1, 0));
        public Pb Gravity(float g) { var m = S.main; m.gravityModifier = g; return this; }
        public Pb Drag(float d) { var l = S.limitVelocityOverLifetime; l.enabled = true; l.limit = 1000; l.drag = d; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false; return this; }
        public Pb Cone(float angle, float radius = 0.01f) { var s = S.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Cone; s.angle = angle; s.radius = Mathf.Max(0.0001f, radius); return this; }
        public Pb Sphere(float r) { var s = S.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = r; return this; }
        public Pb Hemi(float r) { var s = S.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = r; return this; }
        public Pb Box(Vector3 size) { var s = S.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = size; return this; }
        public Pb Circle(float r, float thick = 0) { var s = S.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Circle; s.radius = r; s.radiusThickness = thick; return this; }
        /// <summary>Only this much of a circle, evenly filled; its middle points along local Y.</summary>
        public Pb Fan(float degrees) { var s = S.shape; s.arc = degrees; s.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread; s.rotation = new Vector3(0, 0, 90 - degrees / 2); return this; }
        /// <summary>A line of this half length along local X, evenly filled; everything leaves along local Y.</summary>
        public Pb Edge(float half) { var s = S.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.SingleSidedEdge; s.radius = half; s.radiusMode = ParticleSystemShapeMultiModeValue.BurstSpread; return this; }
        public Pb At(Vector3 p, Vector3? euler = null) { S.transform.localPosition = p; if (euler is { } e) S.transform.localEulerAngles = e; return this; }
        /// <summary>Plays the sheet once over the particle's life, from this share of it on.</summary>
        public Pb Sheet(int cols, int rows, float from = 0) { var t = S.textureSheetAnimation; t.enabled = true; t.numTilesX = cols; t.numTilesY = rows; t.cycleCount = 1; t.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, from, 1, 0.999f)); return this; }
        /// <summary>The 5 x 5 dust sheet from the point where it has lost its hard edge.</summary>
        public Pb Dust() => Sheet(5, 5, 0.42f);
        /// <summary>Loops the sheet, each particle starting somewhere else.</summary>
        public Pb Loop(int cols, int rows, int cycles = 1) { Sheet(cols, rows); var t = S.textureSheetAnimation; t.cycleCount = cycles; t.startFrame = R(0, 0.999f); return this; }
        /// <summary>Explosion sheets: the first frames race by, the smoke at the end lingers.</summary>
        public Pb SheetFast(int cols, int rows) { Sheet(cols, rows); var t = S.textureSheetAnimation; t.frameOverTime = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0, 0, 1.9f), new Keyframe(0.4f, 0.6f, 1f, 1f), new Keyframe(1, 0.999f, 0.5f, 0))); return this; }
        /// <summary>One random still per particle, or a given one.</summary>
        public Pb Still(int cols, int rows, int index = -1) { var t = S.textureSheetAnimation; t.enabled = true; t.numTilesX = cols; t.numTilesY = rows; var n = cols * rows; t.frameOverTime = index < 0 ? R(0, 0.999f) : new ParticleSystem.MinMaxCurve((index + 0.5f) / n); return this; }
        public Pb Stretch(float speedScale, float length = 1) { _r.renderMode = ParticleSystemRenderMode.Stretch; _r.velocityScale = speedScale; _r.lengthScale = length; return this; }
        public Pb Flat() { _r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; return this; }
        /// <summary>Lies in the plane facing +Z of the emitter.</summary>
        public Pb Facing() { _r.alignment = ParticleSystemRenderSpace.Local; return this; }
        public Pb Rot(float a = 0, float b = 360) { var m = S.main; m.startRotation = R(a * Mathf.Deg2Rad, b * Mathf.Deg2Rad); return this; }
        public Pb Spin(float a, float b) { var r = S.rotationOverLifetime; r.enabled = true; r.z = R(a * Mathf.Deg2Rad, b * Mathf.Deg2Rad); return this; }
        public Pb Noise(float strength, float frequency, float scroll = 0.3f) { var n = S.noise; n.enabled = true; n.strength = strength; n.frequency = frequency; n.scrollSpeed = scroll; n.quality = ParticleSystemNoiseQuality.Medium; return this; }
        public Pb Wind(Vector3 v) { var f = S.forceOverLifetime; f.enabled = true; f.space = ParticleSystemSimulationSpace.World; f.x = v.x; f.y = v.y; f.z = v.z; return this; }
        public Pb Collide(float bounce, float dampen = 0.3f, float loss = 0) { var c = S.collision; c.enabled = true; c.type = ParticleSystemCollisionType.World; c.mode = ParticleSystemCollisionMode.Collision3D; c.quality = ParticleSystemCollisionQuality.Medium; c.collidesWith = 1 << Layers.Default; c.bounce = bounce; c.dampen = dampen; c.lifetimeLoss = loss; c.radiusScale = 0.3f; c.maxCollisionShapes = 32; return this; }
        public Pb Stick() { var m = S.main; m.simulationSpace = ParticleSystemSimulationSpace.Local; return this; }
        public Pb Max(int n) { var m = S.main; m.maxParticles = n; return this; }
        public Pb Order(int o) { _r.sortingOrder = o; return this; }
        /// <summary>Sorted as if it were this much nearer to the eye. Unlike Order it stays behind a smoke screen that is nearer still.</summary>
        public Pb Nearer(float metres) { _r.sortingFudge = -metres; return this; }
        static readonly List<ParticleSystemVertexStream> GasStreams = new(Streams) { ParticleSystemVertexStream.Center };
        /// <summary>One cloud of simulated gas, standing with its foot on the emitter: tall = height of the last picture in metres, slower = how many times slower than it was simulated. Half of them are mirrored.</summary>
        public Pb Gas(Film f, float tall, float slower = 1)
        {
            _r.SetActiveVertexStreams(GasStreams); _r.flip = new Vector3(0.5f, 0, 0); _r.pivot = new Vector3(0, 0.5f - f.Ground, 0); Life(f.Seconds * slower).Sheet(f.Columns, f.Rows); var m = S.main; m.startSize3D = true; m.startSizeX = tall * f.Wide; m.startSizeY = m.startSizeZ = tall;
            var t = S.textureSheetAnimation; t.frameOverTime = new ParticleSystem.MinMaxCurve(1, Through(f.Age, f.Picture)); var s = S.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, Through(f.Age, f.Size)); return this;
        }
        /// <summary>A curve through all points, straight between them.</summary>
        static AnimationCurve Through(float[] x, float[] y)
        {
            var k = new Keyframe[x.Length]; float Slope(int a) => (y[a + 1] - y[a]) / (x[a + 1] - x[a]); for (var i = 0; i < k.Length; i++) k[i] = new Keyframe(x[i], y[i], Slope(Mathf.Max(i - 1, 0)), Slope(Mathf.Min(i, k.Length - 2))); return new AnimationCurve(k);
        }
    }
}
