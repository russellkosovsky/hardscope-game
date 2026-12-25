using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Light and shade on the first-person gun without drawing the world's shadow maps a second time.
    /// Sun: a small map of its own around the gun. The world's shade is copied into it from the map the main camera has just drawn (GunShadow.shader), then gun and hands cast into it, so the lit shaders need to know nothing about it.
    /// Lamps: the maps of the main camera, looked up through changed matrices.
    /// The player's body stands in the world's maps for its shadow on the ground, and it holds a gun of its own exactly here. Where it hides the sun, short rays decide whether a wall stands right beside the player; for a lamp the gun is moved toward it until the body is out of the way.
    /// </summary>
    sealed class GunShade : ScriptableRenderPass
    {
        /// <summary>The box around gun and hands: how far before the eye its middle is, half its width, half its depth, and how far the rays look for a wall.</summary>
        const float Ahead = 0.5f, Half = 0.75f, Deep = 1.1f, Beside = 0.9f;
        /// <summary>How far the gun is moved toward a lamp, and how much of the way must be left.</summary>
        const float Clear = 0.9f, Least = 0.15f;
        static readonly ShaderTagId Caster = new("ShadowCaster");
        static readonly int Map0 = Shader.PropertyToID("_MainLightShadowmapTexture"), ToShadow = Shader.PropertyToID("_MainLightWorldToShadow"), MapSize = Shader.PropertyToID("_MainLightShadowmapSize"), Offset0 = Shader.PropertyToID("_MainLightShadowOffset0"), Offset1 = Shader.PropertyToID("_MainLightShadowOffset1"),
            Bias = Shader.PropertyToID("_ShadowBias"), LightDirection = Shader.PropertyToID("_LightDirection"), BoxMiddle = Shader.PropertyToID("_GunBox"), BoxRight = Shader.PropertyToID("_GunBoxRight"), BoxUp = Shader.PropertyToID("_GunBoxUp"), BoxLight = Shader.PropertyToID("_GunBoxLight"), Eye = Shader.PropertyToID("_GunEye"), Before = Shader.PropertyToID("_GunAhead"), LampBuffer = Shader.PropertyToID("AdditionalLightShadows");

        public bool Ready { get; private set; }
        public CullingResults Seen;
        public TextureHandle Map;
        Material _copy; readonly Matrix4x4[] _toMap = new Matrix4x4[5]; Vector4 _size, _offset0, _offset1;

        class Data { public RendererListHandle Casters; public Material Copy; public Matrix4x4 View, Lens, WorldView, WorldLens; public Vector4 Box, Right, Up, Light, Eye, Ahead, Bias; }

        public GunShade() { renderPassEvent = RenderPassEvent.AfterRenderingShadows; profilingSampler = new ProfilingSampler("Gun shadow"); }

        /// <summary>Whether a wall stands right beside the player toward the sun. A post or the edge of a door does not count: all three rays must meet something.</summary>
        static bool Walled(Vector3 eye, Vector3 sun)
        {
            var side = Vector3.Cross(sun, Vector3.up).normalized * 0.25f; for (var i = -1; i <= 1; i++) if (!Physics.Raycast(eye + side * i, sun, Beside, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) return false; return true;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            Map = default; Ready = GunPass.See(frame, out Seen); if (!Ready) return;
            if (!_copy) { var s = Resources.Load<Shader>("GunShadow"); if (!s) return; _copy = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; }
            var lights = frame.Get<UniversalLightData>(); var maps = frame.Get<UniversalResourceData>().mainShadowsTexture; if (lights.mainLightIndex < 0 || !maps.IsValid()) return;
            var sun = lights.visibleLights[lights.mainLightIndex]; if (!sun.light || sun.light.shadows == LightShadows.None) return;

            var size = Mathf.Clamp(graph.GetTextureDesc(maps).width / 2, 1024, 2048); var texel = 2 * Half / size; var gun = Local.Gun.transform; var eye = gun.position;
            var down = (Vector3)sun.localToWorldMatrix.GetColumn(2); var turn = Quaternion.LookRotation(down, Mathf.Abs(Vector3.Dot(down, gun.up)) < 0.95f ? gun.up : gun.forward); var middle = eye + gun.forward * Ahead;
            var view = Matrix4x4.TRS(middle - down * Deep, turn, new Vector3(1, 1, -1)).inverse; var lens = Matrix4x4.Ortho(-Half, Half, -Half, Half, 0, 2 * Deep);

            // World to map, the way URP's own ShadowUtils does it.
            var z = lens; if (SystemInfo.usesReversedZBuffer) z.SetRow(2, -z.GetRow(2)); var half = Matrix4x4.TRS(Vector3.one * 0.5f, Quaternion.identity, Vector3.one * 0.5f); var m = half * z * view;
            for (var i = 0; i < 4; i++) _toMap[i] = m; var none = Matrix4x4.zero; none.m22 = SystemInfo.usesReversedZBuffer ? 1 : 0; _toMap[4] = none; var o = 0.5f / size; _size = new Vector4(1f / size, 1f / size, size, size); _offset0 = new Vector4(-o, -o, o, -o); _offset1 = new Vector4(-o, o, o, o);

            using var b = graph.AddRasterRenderPass<Data>("Gun shadow", out var d, profilingSampler);
            Map = graph.CreateTexture(new TextureDesc(size, size) { name = "GunShadow", format = GraphicsFormat.D16_UNorm, isShadowMap = true, filterMode = FilterMode.Bilinear, clearBuffer = true });
            b.SetRenderAttachmentDepth(Map, AccessFlags.ReadWrite); b.UseTexture(maps); d.Casters = GunPass.List(graph, Seen, true, PerObjectData.None, Caster); b.UseRendererList(d.Casters);
            var cam = frame.Get<UniversalCameraData>(); d.Copy = _copy; d.View = view; d.Lens = lens; d.WorldView = cam.GetViewMatrix(); d.WorldLens = cam.GetProjectionMatrix();
            Vector4 V(Vector3 v, float w) => new(v.x, v.y, v.z, w); d.Box = V(middle, Half); d.Right = V(turn * Vector3.right, 1f / size); d.Up = V(turn * Vector3.up, Walled(eye, -down) ? 1000 : -1000); d.Light = V(-down, Deep); d.Eye = eye; d.Ahead = gun.forward; d.Bias = new Vector4(-1.2f * texel, -1.2f * texel, 0, 0);
            b.AllowPassCulling(false); b.AllowGlobalStateModification(true); b.SetRenderFunc(static (Data d, RasterGraphContext c) => Draw(d, c.cmd));
        }

        static void Draw(Data d, RasterCommandBuffer cmd)
        {
            cmd.SetGlobalVector(BoxMiddle, d.Box); cmd.SetGlobalVector(BoxRight, d.Right); cmd.SetGlobalVector(BoxUp, d.Up); cmd.SetGlobalVector(BoxLight, d.Light); cmd.SetGlobalVector(Eye, d.Eye); cmd.SetGlobalVector(Before, d.Ahead); cmd.DrawProcedural(Matrix4x4.identity, d.Copy, 0, MeshTopology.Triangles, 3);
            cmd.SetGlobalVector(Bias, d.Bias); cmd.SetGlobalVector(LightDirection, d.Light); cmd.SetGlobalDepthBias(1, 2.5f); RenderingUtils.SetViewAndProjectionMatrices(cmd, d.View, GL.GetGPUProjectionMatrix(d.Lens, true), false); cmd.DrawRendererList(d.Casters);
            cmd.SetGlobalDepthBias(0, 0); RenderingUtils.SetViewAndProjectionMatrices(cmd, d.WorldView, GL.GetGPUProjectionMatrix(d.WorldLens, SystemInfo.graphicsUVStartsAtTop), false);
        }

        /// <summary>From here on the sun's shadow is looked up in the gun's own map.</summary>
        public void Use(RasterCommandBuffer cmd, TextureHandle map) { cmd.SetGlobalTexture(Map0, map); cmd.SetGlobalMatrixArray(ToShadow, _toMap); cmd.SetGlobalVector(MapSize, _size); cmd.SetGlobalVector(Offset0, _offset0); cmd.SetGlobalVector(Offset1, _offset1); }

        // ---- lamps

        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        ScriptableRenderer _of; object _pass; FieldInfo _matrices, _params; GraphicsBuffer _lamps; Vector4[] _data;
        public static void Use(RasterCommandBuffer cmd, GraphicsBuffer lamps) => cmd.SetGlobalConstantBuffer(lamps, LampBuffer, 0, lamps.count * 16);

        /// <summary>The main camera's table of lamp shadows with other matrices for the lamps that reach the gun, or null when none does.</summary>
        public GraphicsBuffer Lamps(ContextContainer frame)
        {
            var lights = frame.Get<UniversalLightData>(); if (!frame.Get<UniversalResourceData>().additionalShadowsTexture.IsValid() || lights.additionalLightsCount == 0 || !Find(frame.Get<UniversalCameraData>().renderer)) return null;
            if (_matrices.GetValue(_pass) is not Matrix4x4[] world || _params.GetValue(_pass) is not Vector4[] kinds) return null;
            var gun = Local.Gun.transform; var eye = gun.position; var middle = eye + gun.forward * Ahead; var any = false; var n = world.Length;
            for (int i = 0, k = 0; i < lights.visibleLights.Length && k < kinds.Length; i++)
            {
                if (i == lights.mainLightIndex) continue; var kind = kinds[k++]; var l = lights.visibleLights[i]; var first = (int)kind.w; var point = kind.z > 0.5f; if (kind.x <= 0 || first < 0 || first + (point ? 6 : 1) > n) continue;
                var from = (Vector3)l.localToWorldMatrix.GetColumn(3); if ((middle - from).sqrMagnitude > (l.range + Half) * (l.range + Half)) continue;
                if (!any) { any = true; Fill(world, kinds); }
                // Seen from the lamp the gun stays exactly where it is, so shades, bars and doorways cut its light as they should; only what is closer to the gun than that is overlooked.
                var left = Mathf.Max(Least, 1 - Clear / Mathf.Max(0.01f, (middle - from).magnitude)); var near = Matrix4x4.TRS(from * (1 - left), Quaternion.identity, Vector3.one * left);
                for (var f = 0; f < (point ? 6 : 1); f++) { var m = world[first + f] * near; for (var c = 0; c < 4; c++) _data[(first + f) * 4 + c] = m.GetColumn(c); }
            }
            if (!any) return null; _lamps.SetData(_data); return _lamps;
        }

        void Fill(Matrix4x4[] world, Vector4[] kinds)
        {
            var n = world.Length; if (_data == null || _data.Length != n * 5) { _lamps?.Dispose(); _data = new Vector4[n * 5]; _lamps = new GraphicsBuffer(GraphicsBuffer.Target.Constant, n * 5, 16) { name = "Gun lamp shadows" }; }
            for (var i = 0; i < n; i++) { for (var c = 0; c < 4; c++) _data[i * 4 + c] = world[i].GetColumn(c); _data[n * 4 + i] = i < kinds.Length ? kinds[i] : Vector4.zero; }
        }

        // ---- lights for the gun alone, and for the room alone

        static readonly int LightBuffer = Shader.PropertyToID("AdditionalLights"); GraphicsBuffer _lights; Vector4[] _rows;
        public static void UseLights(RasterCommandBuffer cmd, GraphicsBuffer lights) => cmd.SetGlobalConstantBuffer(lights, LightBuffer, 0, lights.count * 16);

        /// <summary>URP's table of lights (ForwardLights.SetupAdditionalLightConstants) as the gun sees it: the light of its own flash in place of the one that flash throws into the room. Null in the many frames without a flash.</summary>
        public GraphicsBuffer Lights(ContextContainer frame)
        {
            if (GunPicture.Room.Count == 0 && GunPicture.Dim.Count == 0) return null; var l = frame.Get<UniversalLightData>(); var seen = l.visibleLights; var n = UniversalRenderPipeline.maxVisibleAdditionalLights; var found = 0;
            if (_rows == null || _rows.Length != n * 5) { _lights?.Dispose(); _rows = new Vector4[n * 5]; _lights = new GraphicsBuffer(GraphicsBuffer.Target.Constant, n * 5, 16) { name = "Gun lights" }; }
            for (int i = 0, k = 0; i < seen.Length && k < n; i++)
            {
                if (i == l.mainLightIndex) continue; UniversalRenderPipeline.InitializeLightConstants_Common(seen, i, out var at, out var colour, out var fade, out _rows[3 * n + k], out _rows[4 * n + k]);
                if (seen[i].light is { } x && GunPicture.Room.Contains(x))
                {
                    colour = Vector4.zero; if (found < GunPicture.Own.Count) { var own = GunPicture.Own[found]; at = own.transform.position; at.w = 1; colour = own.color.linear * own.intensity; fade.x = 1 / (own.range * own.range); } found++;
                }
                if (GunPicture.Dim.Count > 0 && seen[i].light is { } near && GunPicture.Dim.TryGetValue(near, out var share)) { colour *= share; found++; }
                colour.w = 0; _rows[k] = at; _rows[n + k] = colour; _rows[2 * n + k++] = fade;
            }
            if (found == 0) return null; _lights.SetData(_rows); return _lights;
        }

        /// <summary>The two tables above belong to the graphics card, nobody sweeps them up. Rows and data go too: whoever asks again gets new ones.</summary>
        public void Free() { _lamps?.Dispose(); _lights?.Dispose(); _lamps = _lights = null; _data = _rows = null; }

        /// <summary>URP keeps its shadow tables to itself, so they are read by name. Not found: the gun takes lamp shadows as the world does.</summary>
        bool Find(ScriptableRenderer r)
        {
            if (r == _of) return _pass != null; _of = r; _pass = null;
            if (r?.GetType().GetField("m_ShadowPassGroups", Hidden)?.GetValue(r) is not IList { Count: > 0 } groups) return Lost(); _pass = groups[0].GetType().GetProperty("additionalLightShadowmapPass", Hidden)?.GetValue(groups[0]); if (_pass == null) return Lost();
            _matrices = _pass.GetType().GetField("m_AdditionalLightShadowSliceIndexTo_WorldShadowMatrix", Hidden); _params = _pass.GetType().GetField("m_AdditionalLightIndexToShadowParams", Hidden); if (_matrices != null && _params != null) return true; _pass = null; return Lost();
        }
        static bool Lost() { Debug.LogError("GunShade: this URP keeps its lamp shadows elsewhere"); return false; }
    }
}
