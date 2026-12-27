using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The main breaker. One pull brings the building to life.</summary>
    public class ZmPowerSwitch : ZmUsable
    {
        ZmMachine _panel; bool _thrown;
        public static ZmPowerSwitch Create(MapMarker m) { var s = MakeAtWall<ZmPowerSwitch>(m, "Power"); s.Build(); if (s.Mode.Numbers.power.engine) ZmGenerator.Create(m, s.transform); return s; }

        void Build()
        {
            UseArea(new Vector3(0, 1.1f, 0.6f), new Vector3(1.4f, 2.2f, 1.4f)); var body = ZmArt.Spawn("Power", transform, new Vector3(0.9f, 1.8f, 0.25f), new Color(0.3f, 0.34f, 0.3f)); _panel = body.GetComponent<ZmMachine>(); if (!_panel) { body.transform.localPosition = new Vector3(0, 0, 0.13f); _panel = body.AddComponent<ZmMachine>(); }
            _panel.SetPowered(Mode.PowerOn, true);
        }

        public override string Prompt(Actor user) => _thrown || Mode.PowerOn ? null : "Restore the power";
        public override void Interact(Actor user) { if (_thrown || Mode.PowerOn) return; Mode.Wire?.Thing(this, ZmStep.Running, Mode.Who(user)); StartCoroutine(Throw()); }
        internal override void Heard(ZmStep step, ZmPerson who, string detail, int number) { if (!_thrown && !Mode.PowerOn) StartCoroutine(Throw()); }

        IEnumerator Throw()
        {
            // The sound creaks for as long as the lever takes, then its contacts slam shut.
            _thrown = true; var at = _panel.mover ? _panel.mover.position : transform.position + Vector3.up * 1.3f; Services.Audio.PlayAt(Cues.ZmPowerOn, at); var home = _panel.mover ? _panel.mover.localRotation : Quaternion.identity;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.42f) { if (_panel.mover) _panel.mover.localRotation = home * Quaternion.Euler(Mathf.Lerp(0, 118f, t * t), 0, 0); yield return null; }
            if (_panel.mover) _panel.mover.localRotation = home * Quaternion.Euler(118f, 0, 0);
            // The blow goes through the walls: dust trickles from the vault.
            for (var i = -1; i <= 1; i++) if (Physics.Raycast(transform.TransformPoint(i * 1.1f, 1.5f, 1.8f - 0.7f * i * i), Vector3.up, out var vault, 6f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) Services.Vfx.Dust(SurfaceType.Concrete, vault.point, Vector3.down, 2.5f);
            Services.Vfx.Play("zm/power_on", at, transform.rotation); GameEvents.RaiseMoment(WorldMoment.PowerOn, at); var mains = Mode.Numbers.power; Mode.TurnPowerOn(true); if (mains.engine) StartCoroutine(After(ZmGenerator.Catches, _panel.Catch)); else _panel.Catch(); yield return new WaitForSeconds(mains.tells);
            GameEvents.Announce("POWER RESTORED", mains.news, AnnounceKind.Good);
        }
    }
}
