using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// What the game looks like on Macs we do not have, as far as this one can show it: every tier in a real match at a MacBook Air's 2560 x 1600, and the upscalers used when MetalFX is missing (Intel, old systems).
    /// In a built app: HARDSCOPE -batchmode -scenario OtherMacs -hsScene MP_Drydock -hsOut dir
    /// </summary>
    public class OtherMacs : Scenario
    {
        public override MatchConfig Config { get; } = new() { mode = ScenarioRunner.Arg("-hsScene", "MP_Drydock").StartsWith("ZM_") ? GameMode.Zombies : GameMode.TeamDeathmatch, scene = ScenarioRunner.Arg("-hsScene", "MP_Drydock"), friendlyBots = 5, enemyBots = 6, difficulty = BotDifficulty.Recruit };
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => Local.Actor && Local.Actor.IsAlive, 60, "player spawned"); yield return new WaitForSeconds(6);
            foreach (var (tier, drop, name) in new[] { (0, 0, "performance_metalfx"), (0, 1, "performance_fsr"), (0, 2, "performance_plain"), (1, 0, "balanced_metalfx"), (1, 1, "balanced_fsr"), (2, 0, "high_metalfx"), (2, 1, "high_fsr") })
            {
                GraphicsApplier.Preview(tier == 3 ? 2 : 3); yield return null; yield return null; GraphicsApplier.Preview(tier); yield return null; yield return null;
                var urp = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; var list = (IList)typeof(UniversalRenderPipelineAsset).GetField("m_UpscalerPriority", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(urp); for (var i = 0; i < drop; i++) list.RemoveAt(0);
                urp.renderScale = GraphicsApplier.Scale(tier, 2560, 1600, 1f); for (var i = 0; i < 20; i++) yield return null;
                t.Shot(name, null, 2560, 1600); t.Log($"{name}: render scale {urp.renderScale:0.00}, {list.Count} upscalers left, textures {Texture.currentTextureMemory >> 20} MB, mip limit {QualitySettings.globalTextureMipmapLimit}");
            }
            GraphicsApplier.Preview(-1);
        }
    }
}
