using UnityEngine;

namespace Hardscope
{
    /// <summary>Runs Practice_Range: puts the player on the line, keeps the magazines coming, and starts the introduction on a first visit.</summary>
    public class RangeMaster : MonoBehaviour
    {
        public static RangeMaster Current { get; private set; }
        public Transform start; public PracticeDrill Drill; public IntroCoach Coach; public RangeHud Hud;
        float _supply; public IPlayer Player { get; private set; }

        public TriggerGauge Gauge { get; private set; }
        void Awake() { Current = this; Gauge = gameObject.AddComponent<TriggerGauge>(); }
        void OnDestroy() { if (Current == this) Current = null; }
        void Start() { Spawn(); if (!GameSettings.Data.trackpadIntroDone && ScenarioRunner.Arg("-scenario") == null) Coach.Begin(); }

        public void Spawn()
        {
            if (Player == null) { var prefab = Resources.Load<GameObject>("Player"); if (!prefab || prefab.GetComponent<IPlayer>() == null) { Debug.LogWarning("No player prefab: the range is empty."); return; } Player = Instantiate(prefab).GetComponent<IPlayer>(); Player.Actor.Team = Team.Alpha; Player.Actor.DisplayName = "You"; }
            Player.Spawn(start.position, start.eulerAngles.y, new Loadout { primary = "longbow", secondary = "carbine", lethal = LethalType.None, tactical = TacticalType.None }); if (Player.Camera) Local.View = Player.Camera;
        }
        void Update()
        {
            if (Player == null) return; if (!Player.Actor.IsAlive) { Spawn(); return; }
            if ((_supply -= Time.deltaTime) > 0) return; _supply = 2; Player.RefillAmmo(false);
        }
    }
}
