using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Plays the real player through the same commands a person gives: walks NavMesh paths, turns, aims, fires, reloads, jumps, slides and throws.
    /// It moves with the player's own motor, so where it gets caught on the map a person would too.
    /// </summary>
    public class AutoHands : ICommandSource
    {
        public bool Fight = true, Walk = true, Tricks = true;
        /// <summary>Where to go. Null means after the nearest enemy, or a random corner when there is none.</summary>
        public System.Func<Vector3?> Goal;
        /// <summary>Metres to keep from the undead: back away while shooting instead of walking up to them. 0 = off.</summary>
        public float KeepAway;
        /// <summary>Times the way was blocked for seven seconds by the map, and by a crowd. A player who cannot die gets pinned by the undead; that says nothing about the map.</summary>
        public int Stuck { get; private set; } public int Crowded { get; private set; }
        public float Walked { get; private set; }
        public readonly List<string> Notes = new();

        readonly NavMeshPath _path = new(); readonly Vector3[] _corners = new Vector3[64]; int _count, _at; float _replan, _look, _jump = 4, _slide = 7, _throw = 12, _hold, _aside; int _side = 1;
        Actor _target; Vector3 _anchor, _last, _roam; float _since, _roamUntil; bool _nudged;

        public void Forget() { _count = 0; _target = null; _since = Time.time; _last = _anchor = Local.Actor ? Local.Actor.transform.position : default; }

        public void Read(ref PlayerCommand c, float dt)
        {
            var me = Local.Actor as PlayerActor; if (!me || !me.IsAlive || Time.timeScale == 0f || UiState.MenuOpen) { Up(ref c); return; }
            var now = Time.time; var at = me.transform.position; var step = (at - _last).magnitude; if (step < 3f) Walked += step; _last = at;
            if (now >= _look) { _look = now + 0.12f; _target = Fight ? Nearest(me) : null; }
            if (_target && !_target.IsAlive) _target = null;
            var gun = me.CurrentWeapon; var knife = gun && gun.weaponClass == WeaponClass.Melee; var far = _target ? Vector3.Distance(at, _target.transform.position) : 999f;

            // Look
            var aim = _target ? _target.BodyCenter - me.EyePosition : Ahead(me); var view = me.AimDirection; var off = Vector3.Angle(view, aim);
            var yaw = Mathf.DeltaAngle(Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg, Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg); var pitch = (Mathf.Asin(Mathf.Clamp(aim.normalized.y, -1, 1)) - Mathf.Asin(Mathf.Clamp(view.y, -1, 1))) * Mathf.Rad2Deg;
            c.Look = Vector2.ClampMagnitude(new Vector2(yaw, pitch) * Mathf.Min(1f, 12f * dt), 500f * dt) * me.View.Zoom;

            // Walk
            var go = Walk ? Way(me, now, knife ? _target : null) : Vector3.zero; if (_target && !knife && far < 22f && Walk && KeepAway <= 0f) { if (now > _aside) { _aside = now + Random.Range(0.5f, 1.1f); _side = -_side; } go = Vector3.Cross(Vector3.up, aim).normalized * _side + go * 0.4f; }
            var local = Quaternion.Euler(0, -Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg, 0) * go; c.Move = Vector2.ClampMagnitude(new Vector2(local.x, local.z), 1f);
            var free = !_target && c.Move.y > 0.5f; Set(ref c.Sprint, free); var jump = Walk && (_nudged || me.Stance != Stance.Stand && !me.IsSliding); if (Tricks && Walk && now > _jump) { _jump = now + Random.Range(5f, 10f); jump = true; }
            Set(ref c.Jump, jump && !c.Jump.Held); var slide = Tricks && free && now > _slide && me.Velocity.magnitude > 6.5f; if (slide) _slide = now + Random.Range(7f, 14f); Set(ref c.Crouch, slide);

            // Shoot
            var ready = _target && far < (knife ? 2.2f : 120f) && off < Mathf.Max(0.8f, Mathf.Atan(0.3f / Mathf.Max(1f, far)) * Mathf.Rad2Deg); var scoped = gun && gun.IsSniper; var ads = _target && !knife && far > 9f; Set(ref c.Ads, ads); if (ready && scoped && far > 9f && HudState.AdsProgress < 0.95f) ready = false;
            Set(ref c.Fire, ready && (gun && gun.fireMode == FireMode.Auto || !c.Fire.Held)); Set(ref c.Melee, _target && far < 1.8f && off < 25f && !c.Melee.Held);
            var dry = gun && !knife && HudState.Mag == 0; Set(ref c.Reload, (dry && HudState.Reserve > 0 || !_target && HudState.Mag < HudState.MagSize / 2 && HudState.Reserve > 0) && !HudState.Reloading && !c.Reload.Held); Set(ref c.Swap, dry && HudState.Reserve == 0 && !c.Swap.Held && HudState.OtherWeapon);
            if (Tricks && _target && far is > 9f and < 28f && now > _throw && HudState.LethalCount + HudState.TacticalCount > 0) { _throw = now + 14f; _hold = now + 0.35f; } var held = now < _hold; Set(ref c.Lethal, held && HudState.LethalCount > 0 && HudState.TacticalCount == 0); Set(ref c.Tactical, held && HudState.TacticalCount > 0);
        }

        static void Up(ref PlayerCommand c) { c.Look = c.Move = Vector2.zero; Set(ref c.Fire, false); Set(ref c.Ads, false); Set(ref c.Sprint, false); Set(ref c.Jump, false); Set(ref c.Crouch, false); Set(ref c.Reload, false); Set(ref c.Melee, false); Set(ref c.Lethal, false); Set(ref c.Tactical, false); Set(ref c.Swap, false); Set(ref c.Use, false); }
        static void Set(ref Button b, bool now) => b.Set(now, now && !b.Held);
        Vector3 Ahead(PlayerActor me) { var v = me.Velocity; v.y = 0; if (_at < _count) { v = _corners[_at] - me.transform.position; v.y = 0; } return v.sqrMagnitude > 0.05f ? v.normalized : new Vector3(me.AimDirection.x, 0, me.AimDirection.z).normalized; }

        static Actor Nearest(Actor me)
        {
            Actor best = null; var d = 90f * 90f; foreach (var a in Actor.All) { if (!a.IsAlive || a.Invulnerable || !me.IsHostileTo(a)) continue; var s = (a.transform.position - me.transform.position).sqrMagnitude; if (s < d && !Physics.Linecast(me.EyePosition, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore)) { d = s; best = a; } }
            return best;
        }

        /// <summary>Flat direction to walk now.</summary>
        Vector3 Way(PlayerActor me, float now, Actor chase)
        {
            var at = me.transform.position; _nudged = false;
            if (now >= _replan) { _replan = now + 1.2f; Plan(me, now, chase); }
            while (_at < _count && Flat(_corners[_at] - at).magnitude < 0.7f) _at++;
            if (_at >= _count) { _anchor = at; _since = now; return Vector3.zero; }
            if ((at - _anchor).sqrMagnitude > 1.5f || HudState.Alive && now < _since) { _anchor = at; _since = now; }
            var way = Flat(_corners[_at] - at).normalized; var waited = now - _since;
            if (waited > 7f) { var near = 0; foreach (var a in Actor.All) if (a.IsAlive && a != me && (a.transform.position - at).sqrMagnitude < 4f) near++; if (near > 0) Crowded++; else { Stuck++; if (Notes.Count < 20) Notes.Add($"player stuck at {at:0.0} on the way to {_corners[_at]:0.0}, nobody near"); } Roam(at, now); _replan = 0; _since = now; }
            else if (waited > 2f) { _nudged = waited % 1f < 0.2f; way += Vector3.Cross(Vector3.up, way) * (waited % 2f < 1f ? 0.9f : -0.9f); }
            return way;
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        void Roam(Vector3 at, float now) { _roamUntil = now + 15f; var area = MapInfo.Current ? MapInfo.Current.playArea : new Bounds(at, Vector3.one * 40); for (var i = 0; i < 20; i++) { var p = new Vector3(Random.Range(area.min.x, area.max.x), at.y, Random.Range(area.min.z, area.max.z)); if (NavMesh.SamplePosition(p, out var h, 4f, NavMesh.AllAreas)) { _roam = h.position; return; } } _roam = at; }
        /// <summary>The best of a few places nearby to be away from everybody.</summary>
        Vector3? Quiet(Actor me)
        {
            var at = me.transform.position; Vector3? best = null; var top = 0f; float Room(Vector3 p) { var near = 20f; foreach (var a in Actor.All) if (a.IsAlive && me.IsHostileTo(a)) near = Mathf.Min(near, Vector3.Distance(a.transform.position, p)); return near; }
            if (Room(at) > KeepAway) return at;
            for (var i = 0; i < 14; i++) { var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward; if (!NavMesh.SamplePosition(at + d * Random.Range(5f, 16f), out var h, 3f, NavMesh.AllAreas)) continue; var s = Room(h.position) + Room(at + d * 2.5f); if (s > top) { top = s; best = h.position; } }
            return best;
        }
        void Plan(PlayerActor me, float now, Actor chase)
        {
            var at = me.transform.position; Vector3? to = null; if (now < _roamUntil) { to = _roam; if (Flat(_roam - at).magnitude < 1.5f) _roamUntil = 0; } else if (KeepAway > 0f) to = Quiet(me); else if (chase) to = chase.transform.position; else to = Goal?.Invoke();
            if (to == null) { var foe = me.NearestHostile(); if (foe) to = foe.transform.position; else { Roam(at, now); to = _roam; } }
            _count = 0; _at = 1; if (!NavMesh.SamplePosition(at, out var a, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to.Value, out var b, 4f, NavMesh.AllAreas) || !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, _path)) return; _count = _path.GetCornersNonAlloc(_corners);
        }
    }
}
