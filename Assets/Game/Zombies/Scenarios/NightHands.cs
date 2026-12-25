using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Plays Zombies like a person on a trackpad: notices somebody after a moment, swings over, follows with an unsteady finger, goes for the head now and then, backs off from what comes close,
    /// runs from a crowd, reloads when it is quiet and walks errands in between. It works the real player through the commands a person gives, so spread, recoil, ammunition and speed are the game's own.
    /// </summary>
    public class NightHands : ICommandSource
    {
        /// <summary>Seconds until a new target is noticed, degrees a second at most, seconds to settle on it, degrees the finger wanders, share of targets shot at the head, clicks a second, metres kept from the nearest, share of a target's movement the hand foresees.</summary>
        public float React = 0.36f, Swing = 300f, Settle = 0.13f, Wobble = 1.5f, Heads = 0.4f, Clicks = 5f, Keep = 4.5f, Lead = 0.65f;
        /// <summary>Where to go, what to look at there, and whether to hold the use key.</summary>
        public Vector3? Errand; public float Busy; public Vector3 LookAt; public bool Press, Knife = true;
        /// <summary>Sees nobody, runs from nobody: only the errand.</summary>
        public bool Calm;
        /// <summary>Guards this place: does not walk off to meet whoever is not here yet, and runs from a crowd in circles round it instead of through the house.</summary>
        public Vector3? Guard; public float Within = 9f;
        /// <summary>Leaves the last ones alone as long as they are not on top of him.</summary>
        public bool Spare;
        /// <summary>What the errand is about: people read what they are about to buy, and two things can hang side by side.</summary>
        public ZmUsable For;
        /// <summary>The gun to have in the hand, null for whatever is there.</summary>
        public string Hold;
        /// <summary>Something to shoot at before anybody else, a valve for example.</summary>
        public Vector3? Mark;
        /// <summary>How often they see a boss's blow coming and step out of its way.</summary>
        public float Care = 0.72f;
        /// <summary>new: somebody's first evening; good: somebody who plays a lot; else average, as they are.</summary>
        public static void Like(NightHands h, string who)
        {
            switch (who)
            {
                case "new": h.React = 0.5f; h.Wobble = 2.3f; h.Settle = 0.18f; h.Heads = 0.2f; h.Clicks = 3.8f; h.Lead = 0.4f; h.Care = 0.5f; h.Ears = 3f; h.Nerve = 0.6f; h.Rethink = 0.5f; h.Blur = 1f; h.Blind = 0.4f; h.Clever = false; break;
                case "good": h.React = 0.26f; h.Wobble = 0.9f; h.Settle = 0.09f; h.Heads = 0.7f; h.Clicks = 6.5f; h.Lead = 0.85f; h.Care = 0.9f; h.Ears = 7f; h.Nerve = 0.18f; h.Rethink = 0.22f; h.Blur = 0.2f; h.Blind = 0f; break;
            }
        }
        public float Near { get; private set; } = 99f; public int Crowd { get; private set; } public bool Running { get; private set; } public bool There { get; private set; } public Actor Target { get; private set; }
        public readonly System.Collections.Generic.List<string> Caught = new();
        /// <summary>So many metres they go out of their way for what one of the dead has left behind (a Nuke, full magazines, thirty seconds in which every hit kills); 0: they do not care.</summary>
        public float Greed;
        /// <summary>From so many metres (by the way they walk) they hear who comes from behind. Whom they neither see nor hear they know nothing about: people back into those.</summary>
        public float Ears = 4.5f;
        /// <summary>What keeps a person from being a machine. Seconds from seeing that it gets tight to running; seconds between two thoughts about where to step; metres by which they misjudge where somebody behind them is (in view a quarter of it); share of steps back that are taken without knowing what stands behind, until it is felt in the back. Clever: sixteen ways and a second step thought out, else the eight of a keyboard.</summary>
        public float Nerve = 0.3f, Rethink = 0.32f, Blur = 0.5f, Blind = 0.2f; public bool Clever = true;
        /// <summary>Knows the house: does not run into a room with one door while others come after him, and waits for the next ones where there is room to run.</summary>
        public bool Wise;
        /// <summary>Seconds spent running, with a target, aiming at it, firing, reloading, without ammunition, with them on three sides at arm's length.</summary>
        public readonly float[] Spent = new float[7];

        float _shut, _stood, _pace = 1.6f, _bear, _pass, _loadsFrom, _load = -9f; Actor _wasAiming; readonly NavMeshPath _path = new(); readonly Vector3[] _corners = new Vector3[48]; int _count, _at; float _release, _ran, _replan, _look, _seen, _click, _swap, _throw = 20f, _hold, _stab, _moved, _side = 1f, _turnSide, _quiet; Vector3 _anchor, _away, _floor; bool _head, _toErrand, _free, _dodges, _threat; float _threatAt, _boss = 99f; Vector3 _aside; Vector2 _drift;

        /// <summary>For looking at one night closely: four lines a second.</summary>
        public System.Action<string> Trace; float _told;
        public void Forget() { _floor = Vector3.zero; _count = 0; Target = null; Errand = null; _moved = Time.time; }

        public void Read(ref PlayerCommand c, float dt)
        {
            var me = Local.Actor as PlayerActor; var mode = ZombiesMode.Current; if (!me || !mode || !me.IsAlive || me.Downed || dt <= 0f) { var held = c; c = default; c.Fire.Set(false, false); _count = 0; return; }
            var now = Time.time; var at = me.transform.position; var gun = me.Weapons.Current; var auto = gun != null && gun.Def.fireMode == FireMode.Auto;
            // The last floor they stood on. Behind a screen the nearest one is that of the next room, below a staircase the stairs overhead.
            if (NavMesh.SamplePosition(at, out var under, 0.5f, NavMesh.AllAreas) && Mathf.Abs(under.position.y - at.y) < 0.6f || _floor == Vector3.zero && NavMesh.SamplePosition(at, out under, 3f, NavMesh.AllAreas)) _floor = under.position;
            Sense(me, mode, at, now);

            // Run from a crowd, step back from one or two, otherwise the errand.
            var reloading = HudState.Reloading; var empty = gun == null || gun.Mag + gun.Reserve == 0 && (me.Weapons.Other == null || me.Weapons.Other.Mag + me.Weapons.Other.Reserve == 0); var pinned = Near < 1.6f && Pinned(at);
            var keep = Keep * Mathf.Lerp(1f, 1.6f, Mathf.InverseLerp(1.6f, 5.4f, _pace));
            var hounds = mode.HoundRound; if (hounds) Running = false; // nobody outruns them: stand and shoot
            // One or two are shot on the way back, more are run from, but only where there is a way out: people do not run up and down a room that is shut, they shoot a hole.
            // Five or more in one room: people do not wait until they are in reach, they lead them through the house, turn round far enough ahead and shoot.
            // Turning round and finding the first one takes a good second, and they walk on meanwhile: the faster they are, the further ahead one has to be. Stepping back is faster than a jogger, so one runs again only when they are at arm's length.
            var many = Crowd >= 5; var ahead = many ? Mathf.Min(12f, 5f + 1.7f * _pace) : 4.5f; var tight = many ? 1.9f + 0.55f * _pace : keep * 0.55f;
            // Red at the edges: people get away from there and let it heal before they go on.
            var red = me.Health < me.MaxHealth * (Running ? 0.75f : 0.45f);
            // Nothing loaded and several of them near: first away from there, then load.
            var bare = !empty && gun.Mag <= (gun.Def.shellReload ? 1 : 0) && (me.Weapons.Other == null || me.Weapons.Other.Mag == 0) && Crowd >= 3;
            // From one or two who shuffle along nobody runs, he shoots them.
            var slow = _pace < 2.5f; var tense = red && Near < 4.5f && Crowd >= (slow ? 2 : 1) || now - me.LastDamageTime < 1f && Near < 3f && Crowd >= (slow ? 3 : 2) || Crowd >= 3 && Near < tight || (reloading || empty) && Crowd >= 1 && Near < (slow ? 3f : 5f) || bare && Near < 6f; if (!tense) _alarm = 0f; else if (_alarm <= 0f) _alarm = now + Nerve * Random.Range(0.5f, 1.5f);
            // It does not help: whoever still has them on his heels after a few steps turns round and shoots.
            if (Running && now - _ran > 2.5f && Near < 3.5f && !empty && !reloading && gun != null && gun.Mag > 0) _shut = now + 2f;
            // Something to fetch comes before what one was about to do.
            if (now >= _prizeLook) { _prizeLook = now + 0.4f; _prize = Greed > 0f && !Calm ? Prize(mode, at) : null; } var goal = now < _lost ? null : _prize ?? Errand;
            var shut = now < _shut && !empty; if (Running && (shut || _slow > 0f && now - _slow > 0.7f && !empty)) { Running = false; _shut = Mathf.Max(_shut, now + 1.2f); _replan = 0; } else if (!Running && !pinned && !hounds && !shut && tense && now >= _alarm) { Running = true; _ran = now; _replan = 0; } else if (Running && (pinned && !empty || Near > (empty ? 14f : Mathf.Max(9f, ahead)) || !empty && !reloading && (!red && !bare || Near > 9f) && (Near > ahead && now - _ran > 1.2f || now - _ran > 6f && Near > tight + 2.5f))) { Running = false; _replan = 0; }
            var back = !Running && !hounds && (Near < (Crowd >= 3 || reloading ? keep * 1.4f : keep) || _boss < 3.6f); if (There && Errand.HasValue && !_prize.HasValue) { if (_stood <= 0f) _stood = now; if (now - _stood > 0.7f && Crowd > 0 && Near < 4f) { Errand = null; Busy = now + 2.5f; _count = 0; _replan = 0; } } else _stood = 0f; var errand = goal.HasValue && (!Running && !back || _free) && (Crowd < 5 || Near > 9f || _prize.HasValue && _free);
            if (now >= _replan || errand != _toErrand) { _toErrand = errand; _replan = now + (Running || back ? Rethink * 1.2f : 1f); _free = goal.HasValue && Free(at, goal.Value); if (_free) { } else if (Running || back) Escape(at, Running ? 6.8f : 4.4f); else if (errand) Plan(at, goal.Value); else { _count = 0; if (Calm || Target || goal.HasValue || Guard.HasValue) { } else if (Wise && now - _quiet > 1f && now - _quiet < 14f && Home(at) is { } home) Plan(at, home); else if (now - _quiet > 6f && mode.Undead.Alive.Count > 0) Meet(mode, at); } }
            while (_at < _count && Flat(_corners[_at] - at).magnitude < 0.6f && Mathf.Abs(_corners[_at].y - at.y) < 1.5f) _at++;
            // A hole in the floor, a broken balustrade: the next corner is a storey below, so over the edge.
            var over = _at < _count && _corners[_at].y < at.y - 1.5f && Flat(_corners[_at] - at).magnitude < 3f;
            There = Errand.HasValue && !_prize.HasValue && Flat(Errand.Value - at).magnitude < 0.75f && Mathf.Abs(Errand.Value.y - at.y) < 1.2f; var go = _at < _count ? Flat(_corners[_at] - at).normalized : Vector3.zero; if (over && Flat(_corners[_at] - at).magnitude < 0.3f) go = _over; else if (over) _over = go; if (errand && There) go = Flat(Errand.Value - at) * 1.5f; else if (errand && _prize is { } take && Flat(take - at).magnitude < 2.5f) go = Flat(take - at).normalized;
            else if (go == Vector3.zero && Target && !There) { if (now > _turnSide) { _turnSide = now + Random.Range(0.7f, 1.8f); _side = -_side; } go = Vector3.Cross(Vector3.up, me.AimDirection).normalized * (_side * 0.5f); }
            if ((Running || back || mode.Gas.Clouds > 0 && mode.Gas.Reeks(at)) && (Near < (Running && !shut ? 3f : 9f) || mode.Gas.Clouds > 0) && !hounds && !(errand && _free)) go = Kite(at, go, Running && !reloading ? 6.8f : 4.4f, now, Flat(me.AimDirection), back);
            // Who stands is bitten, who moves sideways makes them miss.
            if (hounds && Target && !(errand && _free)) { if (now > _turnSide) { _turnSide = now + Random.Range(0.6f, 1.4f); _side = -_side; } var across = Vector3.Cross(Vector3.up, Flat(me.AimDirection)).normalized; if (NavMesh.Raycast(at, at + across * (_side * 1.2f), out _, NavMesh.AllAreas)) _side = -_side; go = across * _side; }
            // Nobody rubs along a wall or a table on purpose.
            if (go.sqrMagnitude > 0.2f && !There && NavMesh.FindClosestEdge(_floor, out var rim, NavMesh.AllAreas) && rim.distance < 0.35f) { var away = Flat(_floor - rim.position); if (away.sqrMagnitude < 1e-4f) away = Flat(rim.normal); away.Normalize(); if (Vector3.Dot(go, away) < 0.4f) go = (go + away * ((0.35f - rim.distance) * 2f)).normalized * go.magnitude; }
            if (Dodge(at, now)) go = _aside; if ((at - _anchor).sqrMagnitude > 0.8f || go.sqrMagnitude < 0.5f) { _anchor = at; _moved = now; } var stuck = now - _moved; if (stuck > 1.2f) go += Vector3.Cross(Vector3.up, go) * (stuck % 1.6f < 0.8f ? 1f : -1f);
            // What is in the way, for whoever builds the house: once each time they get stuck.
            if (stuck > 0.6f && !_named) { _named = true; Name(me, at, go, mode); } else if (stuck < 0.2f) _named = false;
            if (stuck > 2.4f && Near > 2.5f && _at < _count && now > _noted) { _noted = now + 2.4f; _hung.Add(at + Flat(_corners[_at] - at).normalized * 0.5f); _via = null; _replan = 0; }
            // No way on: people turn round and do something else.
            if (stuck > 1.2f && Near < 8f || stuck > 3f) { if (now >= _lost) { _wall = go.normalized; Trace?.Invoke($"gives up at {at:0.0}, corners {string.Join(" ", System.Array.ConvertAll(_corners[..Mathf.Min(_count, 8)], k => k.ToString("0.0")))}"); } _lost = now + 4f; _goal = Vector3.zero; _replan = 0; if (stuck > 3f && Errand.HasValue) { Errand = null; Busy = now + 2f; } }
            if (stuck > 5f) { _moved = now; _replan = 0; if (Near > 2.5f && Caught.Count < 20) Caught.Add($"{at:0.0} on the way to {(_at < _count ? _corners[_at] : at):0.0}"); }

            // Look: running looks where it runs, a target is seen a moment late and followed unsteadily.
            var far = Mark.HasValue ? Vector3.Distance(me.EyePosition, Mark.Value) : Target ? Vector3.Distance(me.EyePosition, Target.BodyCenter) : 99f; var aiming = Mark.HasValue || Target && !Running && now >= _seen; Vector3 want;
            if (Mark.HasValue) want = Mark.Value - me.EyePosition; else if (aiming && !(There && Errand.HasValue)) want = (_head ? Target.EyePosition : Target.BodyCenter + Vector3.up * 0.15f) - me.EyePosition; else if (There && Errand.HasValue) want = LookAt - me.EyePosition; else want = go.sqrMagnitude > 0.2f && !back ? go : new Vector3(me.AimDirection.x, 0, me.AimDirection.z);
            var ads = aiming && (far > 5.5f || Mark.HasValue && far > 2f) && Near > 3.4f && !reloading && now > _load + 0.25f; var pull = Mathf.Sqrt(2f * dt / 0.35f) * Wobble * (ads ? 0.5f : 1f); _drift += -_drift * (dt / 0.35f) + new Vector2(Gauss(), Gauss()) * pull; var off = Off(me.AimDirection, want); var turn = off + (aiming ? _drift : Vector2.zero);
            // The hand goes along with who passes close by, it does not only run after them: Lead of the way is known beforehand.
            var bear = want.sqrMagnitude > 0.01f ? Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg : 0f; var pass = aiming && _wasAiming == Target ? Mathf.Clamp(Mathf.DeltaAngle(_bear, bear), -300f * dt, 300f * dt) : 0f; _bear = bear; _wasAiming = aiming ? Target : null; _pass = Mathf.Lerp(_pass, pass / dt, 1f - Mathf.Exp(-dt / 0.12f));
            c.Look = Vector2.ClampMagnitude(turn * (1f - Mathf.Exp(-dt / Settle)) + new Vector2(_pass * Lead * dt, 0f), Swing * dt) * me.View.Zoom; Set(ref c.Ads, ads);

            // Walk. Sprinting needs both hands, so never while shooting.
            var view = Mathf.Atan2(me.AimDirection.x, me.AimDirection.z) * Mathf.Rad2Deg; var local = Quaternion.Euler(0, -view, 0) * go; c.Move = Vector2.ClampMagnitude(new Vector2(local.x, local.z), 1f); if (aiming && !(There && Errand.HasValue)) c.Move.y = Mathf.Min(c.Move.y, 0.6f); 
            // Sprinting breaks off the loading.
            var load = reloading ? me.Weapons.Progress : 0f; Set(ref c.Sprint, c.Move.y > 0.7f && (Running || errand && !There && !aiming) && (!reloading || Running && Near < 3f && load < 0.7f));
            if (go.sqrMagnitude < 0.3f || me.Velocity.sqrMagnitude > 2f) _slow = now; var hop = now - _slow > 0.18f && now > _hop && Low(at, go.normalized); if (hop) _hop = now + 0.7f; Set(ref c.Jump, hop || stuck > 2f && stuck % 1f < 0.1f && !c.Jump.Held);

            // Shoot, stab, throw, reload, swap, use.
            // Into a crowd at arm's length one holds the trigger and sweeps.
            var sweep = auto && Crowd >= 3 && far < 4.5f && off.magnitude < 12f; var close = sweep || off.magnitude < Mathf.Max(Mark.HasValue ? 0.6f : c.Fire.Held ? 3f : 2f, Mathf.Atan((c.Fire.Held ? 0.55f : 0.35f) / Mathf.Max(1f, far)) * Mathf.Rad2Deg); var fire = aiming && close && far < (gun != null && gun.Def.pellets > 1 ? 9f : 45f) && !(errand && There);
            // A trigger pull breaks off the loading of single shells: nobody shoots after every one of them, unless it is that or being torn apart.
            if (reloading && gun != null && gun.Def.shellReload && gun.Mag < Mathf.Min(4f, gun.MagSize * 0.5f) && !(gun.Mag > (pinned ? 0 : 1) && Near < 1.6f)) fire = false;
            // Nor does anybody throw away half a magazine change for somebody at the far end of the room.
            if (reloading && gun != null && !gun.Def.shellReload && (Near > 4.5f || load > 0.6f)) fire = false;
            if (now < _load + 0.25f) fire = false;
            // A finger stays down for a moment: that also ends the sprint which begins by itself when one walks forward, and nobody shoots out of a sprint.
            Set(ref c.Fire, fire && auto || now < _release || fire && !c.Fire.Held && now >= _click); if (c.Fire.Down) _release = now + 0.08f; if (c.Fire.Down) _click = now + Random.Range(0.8f, 1.25f) / Clicks;
            // A stab breaks off the loading: only who has no other way uses the knife while the magazine is out.
            var stab = Target && far < 2.1f && off.magnitude < 30f && now >= _stab && (Knife && mode.Round <= 2 && Crowd <= 1 && !reloading || hounds && far < 1.8f && !reloading || gun == null || gun.Mag + gun.Reserve == 0); if (stab) _stab = now + 0.8f; Set(ref c.Melee, stab);
            if (aiming && Crowd >= 5 && Near > 5.5f && far is > 8f and < 17f && HudState.LethalCount > 0 && now > _throw) { _throw = now + 9f; _hold = now + 0.3f; } Set(ref c.Lethal, now < _hold);
            // With them close by the other gun is quicker than a new magazine. Walkers never catch somebody who steps back while loading, a jogger hardly, a sprinter does; and in a corner nobody steps back.
            float Needs(PlayerWeapons.Slot s) => 1.8f + (shut ? 2f : 0f) + 0.6f * Mathf.Max(0f, _pace - 3f) * s.Def.reloadTime * (mode.Perks.Has(ZmPerks.Quickhands) ? 0.5f : 1f);
            if (!reloading) _loadsFrom = now; var urgent = Crowd > 0 && Near < (now - _loadsFrom > 0.4f ? 2f : gun != null ? Needs(gun) : 4.5f); var dry = gun != null && gun.Mag == 0; Set(ref c.Reload, gun != null && gun.Reserve > 0 && !reloading && !c.Reload.Held && !(bare && Running && Near < 7f) && (dry && !(urgent && me.Weapons.Other != null && me.Weapons.Other.Mag > 0) || gun.Mag < gun.MagSize * (gun.Def.reloadTime > 3f ? 0.2f : 0.45f) && (!Target || Near > (gun.Def.reloadTime > 3f ? 13f : 9f)) || !Target && Near > 14f && gun.Mag < gun.MagSize * 0.9f));
            // The sights go down to load: raising them, like a trigger pull, breaks it off.
            if (c.Reload.Down) { _load = now; Set(ref c.Ads, false); }
            // A shotgun is for near: at a distance the other one comes out. And in a quiet moment the other one is loaded, too.
            var other = me.Weapons.Other; var hold = Hold; if (gun != null && other != null && Hold != null)
            {
                var mine = gun.Def.id == Hold ? gun : other.Def.id == Hold ? other : null; var second = mine == gun ? other : gun;
                if (mine != null && !(There && Errand.HasValue) && (mine.Def.pellets > 1 && second.Def.pellets <= 1 && second.Mag > 0 && aiming && far > 10f && Near > 7f || !Target && Near > 16f && mine.Mag >= mine.MagSize * 0.9f && second.Mag < second.MagSize * 0.6f && second.Reserve > 0)) hold = second.Def.id;
            }
            var wrong = gun != null && other != null && (dry && (gun.Reserve == 0 && other.Mag + other.Reserve > 0 || urgent && other.Mag > 0) || (!urgent || gun.Mag == 0) && hold != null && gun.Def.id != hold && other.Def.id == hold && (other.Mag > 0 || Near > 2f + Needs(other)) && (other.Mag + other.Reserve > 0 || !Target)); if (reloading && (Near > 4.5f || load > 0.5f && Near > 1.2f)) wrong = false; Set(ref c.Swap, wrong && now > _swap); if (c.Swap.Down) { _swap = now + 1.4f; Trace?.Invoke($"changes guns: {(dry ? "empty, " : "")}{(urgent ? "urgent, " : "")}holds {gun.Def.id}, wants {hold}"); }
            if (Running) Spent[0] += dt; if (Target) Spent[1] += dt; if (aiming) Spent[2] += dt; if (c.Fire.Held) Spent[3] += dt; if (reloading) Spent[4] += dt; if (empty) Spent[5] += dt; if (pinned) Spent[6] += dt;
            if (Trace != null && now >= _told) { _told = now + 0.25f; Trace($"{now:0.0} at {at.x:0.0}/{at.z:0.0}{(at.y > 3f ? " up" : at.y < -3f ? " down" : "")} health {me.Health:0} near {Near:0.0} crowd {Crowd} {(Running ? "RUN " : back ? "back " : "")}{(errand ? _prize.HasValue ? "fetches " : "errand " : "")}{(There ? "there " : "")}{(_boss < 90f ? $"boss {_boss:0.0} " : "")}{(shut ? "shut in " : "")}{(pinned ? "pinned " : "")}{(aiming ? $"aims {off.magnitude:0.0} deg off at {far:0.0} m " : "")}{(c.Fire.Held ? "FIRE " : "")}{(reloading ? "reloads " : "")}{(gun == null ? "" : gun.Mag + "/" + gun.Reserve)} {me.Weapons.State}{(me.Weapons.CanFire ? "" : " (cannot fire)")}{(me.Motor.Sprinting ? " sprinting" : "")} speed {me.Velocity.magnitude:0.0}"); }
            Set(ref c.Use, Press && There && !string.IsNullOrEmpty(HudState.Prompt) && (!For || HudState.Prompt == For.Prompt(me)));
        }

        void Sense(PlayerActor me, ZombiesMode mode, Vector3 at, float now)
        {
            if (Calm) { Near = 99f; Crowd = 0; Target = null; Running = false; return; }
            Near = 99f; Crowd = 0; var quick = 1.6f; var looks = now >= _look; var view = Flat(me.AimDirection); foreach (var z in mode.Undead.Alive) { if (!z.IsAlive || !z.Inside) continue; var to = z.transform.position - at; if (Mathf.Abs(to.y) > 2f) continue; var d = Way(z, _floor, Flat(to).magnitude, now); if (d < Ears || looks && Vector3.Angle(view, Flat(to)) < 52f && Sees(me, z)) _met[z] = now; if (!Knows(z)) continue; Near = Mathf.Min(Near, d); if (d < 7f) Crowd++; if (d < 10f) quick = Mathf.Max(quick, z.Crawling ? 0f : ZmRules.Speed(z.Gait)); }
            _pace = Mathf.Lerp(_pace, quick, 0.05f); var boss = ZmBosses.Here; _boss = 99f; if (boss && boss.State != ZmBoss.Mind.Away) { var to = boss.transform.position - at; if (Mathf.Abs(to.y) < 2f) _boss = Mathf.Max(0.5f, Flat(to).magnitude - 0.6f); }
            if (Target && !Target.IsAlive) { Target = null; _look = Mathf.Max(_look, now + 0.05f); } if (Target) _quiet = now; if (now < _look) return; _look = now + 0.15f;
            Actor best = null; var onlyHead = false; var score = 40f; foreach (var z in mode.Undead.Alive) { if (!z.IsAlive) continue; var to = z.BodyCenter - me.EyePosition; if (!Knows(z) && Vector3.Angle(to, me.AimDirection) > 55f) continue; var s = to.magnitude + Vector3.Angle(to, me.AimDirection) * 0.03f - (z == Target ? Near < 3f ? 0.8f : 4f : 0f) - (z.Kind == UndeadKind.Burster && to.sqrMagnitude > 16f ? 5f : 0f); if (s < score && Sees(me, z) && Hits(me, z, out var top)) { score = s; best = z; onlyHead = top; } }
            if (boss && !boss.Proof && (boss.Shield <= 0f || boss.Kind == UndeadKind.Butler) && Sees(me, boss) && (score > 5.5f || boss.Shield <= 0f && score > 2.5f)) best = boss;
            if (Spare && Near > 3.5f) best = null;
            if (best == Target) { if (onlyHead) _head = true; return; } Target = best;
            // Somebody one has had in view all along is no surprise: in a crowd the eye is with the next one before the last one falls.
            var known = best && now - _quiet < 0.6f && Vector3.Angle(best.BodyCenter - me.EyePosition, me.AimDirection) < 50f; _seen = now + React * Random.Range(0.6f, 1.5f) * (known ? 0.45f : 1f); _head = onlyHead || Random.value < Heads;
        }
        /// <summary>Seen or heard in the last three seconds.</summary>
        bool Knows(ZombieActor z) => _met.TryGetValue(z, out var t) && Time.time - t < 3f;
        readonly Dictionary<ZombieActor, float> _met = new();
        /// <summary>How far somebody has to walk to get here. Who stands behind a wall is no danger yet: people hear him and go on with what they do. Looked up twice a second for each.</summary>
        float Way(ZombieActor z, Vector3 ground, float flat, float now)
        {
            if (flat < 1.2f || flat > 11f) return flat; if (_round.TryGetValue(z, out var w) && now < w.until) return flat + w.more; var more = 0f; var from = z.transform.position;
            if (NavMesh.Raycast(ground, from, out _, NavMesh.AllAreas)) { more = 15f; if (NavMesh.CalculatePath(from, ground, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete) { var n = _path.GetCornersNonAlloc(_walk); var l = 0f; for (var i = 1; i < n; i++) l += Vector3.Distance(_walk[i - 1], _walk[i]); more = Mathf.Max(0f, l - flat); } }
            _round[z] = (now + Random.Range(0.35f, 0.6f), more); return flat + more;
        }
        readonly Dictionary<ZombieActor, (float until, float more)> _round = new(); readonly Vector3[] _walk = new Vector3[48];

        /// <summary>The nearest thing worth fetching, as far as the feet go. It lies there for twenty-six seconds.</summary>
        Vector3? Prize(ZombiesMode mode, Vector3 at)
        {
            Vector3? best = null; var least = Greed; foreach (var t in mode.PowerUps.Live)
            {
                var p = t.transform.position + Vector3.down * 0.95f; if (Flat(p - at).magnitude >= least || !NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas) || !NavMesh.CalculatePath(_floor, h.position, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) continue;
                var n = _path.GetCornersNonAlloc(_walk); var l = 0f; for (var i = 1; i < n; i++) l += Vector3.Distance(_walk[i - 1], _walk[i]); if (l < least) { least = l; best = h.position; }
            }
            return best;
        }
        Vector3? _prize; float _prizeLook;
        /// <summary>Would a bullet get there? Boards let one see through, not shoot through: whoever stands behind them is shot in the gap, or not at all. top: only his head is free.</summary>
        static bool Hits(PlayerActor me, Actor z, out bool top)
        {
            top = false; if (Free(me.EyePosition, z.BodyCenter + Vector3.up * 0.15f)) return true; return top = Free(me.EyePosition, z.EyePosition);
            static bool Free(Vector3 eye, Vector3 to) => !Glass.Look(eye, (to - eye).normalized, (to - eye).magnitude, Layers.BulletMask, out var h) || h.collider.TryGetComponent<Hitbox>(out _);
        }
        public static bool Sees(Actor me, Actor z) => !Physics.Linecast(me.EyePosition, z.EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore) || !Physics.Linecast(me.EyePosition, z.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore);

        /// <summary>From the floor under the feet, not from the nearest one: behind a screen that can be the one of the next room. Who is off it goes back there first.</summary>
        void Plan(Vector3 at, Vector3 to)
        {
            var from = _floor; _count = 0; _at = Flat(from - at).magnitude > 0.45f ? 0 : 1; if (!NavMesh.SamplePosition(to, out var b, 2f, NavMesh.AllAreas)) return;
            if (_via is { } v) { if (Flat(v - at).magnitude < 1f || (to - _viaFor).sqrMagnitude > 4f) _via = null; else if (Way(from, v)) return; else _via = null; }
            if (!Way(from, b.position) || !Narrow()) return;
            // Round it: over the place that makes the shortest way which does not lead past there again.
            if (_places == null) Learn(); var top = float.MaxValue; Vector3? round = null; foreach (var p in _places) { if (Flat(p - at).sqrMagnitude is < 4f or > 400f || Mathf.Abs(p.y - at.y) > 3f || !Way(from, p) || Narrow()) continue; var one = Long(); if (one >= top || !Way(p, b.position) || Narrow()) continue; one += Long(); if (one < top) { top = one; round = p; } }
            if (round is { } r) { _via = r; _viaFor = to; Way(from, r); } else Way(from, b.position);
        }
        bool Way(Vector3 a, Vector3 b) { _count = NavMesh.CalculatePath(a, b, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete ? _path.GetCornersNonAlloc(_corners) : 0; return _count > 1; }
        float Long() { var d = 0f; for (var i = 1; i < _count; i++) d += Vector3.Distance(_corners[i - 1], _corners[i]); return d; }
        /// <summary>
        /// Where the body has hung on something. The dead step onto everything up to 0.75 m, so their floor leads between and over furniture where a person does not get through: a person sees that and goes round.
        /// </summary>
        readonly List<Vector3> _hung = new(); Vector3? _via; Vector3 _viaFor; float _noted;
        bool Narrow()
        {
            for (var i = 1; i < _count; i++) foreach (var h in _hung) { if (Mathf.Abs(h.y - _corners[i].y) > 1.5f) continue; Vector3 a = Flat(_corners[i - 1]), d = Flat(_corners[i]) - a, p = Flat(h); var u = d.sqrMagnitude < 1e-4f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude); if ((a + d * u - p).sqrMagnitude < 0.3f) return true; }
            return false;
        }
        void Meet(ZombiesMode mode, Vector3 at) { ZombieActor best = null; foreach (var z in mode.Undead.Alive) if (z.Inside && (!best || (z.transform.position - at).sqrMagnitude < (best.transform.position - at).sqrMagnitude)) best = z; if (best) Plan(at, best.transform.position); }

        /// <summary>
        /// The next step and a half when they are near: people do not plan a way then, they see the gap. Sixteen ways to go and five to go on, everybody else walks towards us meanwhile; the one with the most room wins, thought about anew four times a second.
        /// want: where the longer plan leads.
        /// </summary>
        Vector3 Kite(Vector3 at, Vector3 want, float speed, float now, Vector3 view, bool back)
        {
            if (now < _nextKite && _kite != Vector3.zero) return _kite; _nextKite = now + Rethink * Random.Range(0.7f, 1.3f); _crowd.Clear();
            foreach (var z in ZombiesMode.Current.Undead.Alive) if (z.IsAlive && Knows(z) && Mathf.Abs(z.transform.position.y - at.y) < 2f && Flat(z.transform.position - at).sqrMagnitude < 196f) { var off = Random.insideUnitCircle * (Vector3.Angle(view, z.transform.position - at) < 52f ? Blur * 0.25f : Blur); _crowd.Add((Flat(z.transform.position) + new Vector3(off.x, 0f, off.y), z.Inside ? Mathf.Max(ZmRules.Speed(z.Gait) * 0.8f, z.Velocity.magnitude) : 0.2f)); }
            if (ZmBosses.Here is { } boss && Mathf.Abs(boss.transform.position.y - at.y) < 2f) _crowd.Add((Flat(boss.transform.position), 2.5f));
            const float Step = 0.16f; const int Steps = 11; var top = float.MinValue; var best = _kite; var from = _floor; if (Flat(from - at).magnitude > 0.45f && Mathf.Abs(from.y - at.y) < 1.5f) return _kite = Flat(from - at).normalized; want = want.normalized; var gas = ZombiesMode.Current.Gas; var clouds = gas.Clouds > 0;
            var ways = Clever ? 16 : 8; var bends = Clever ? 2 : 1; var ahead = view.sqrMagnitude > 0.01f ? view.normalized : Vector3.forward;
            for (var i = 0; i < ways; i++)
            {
                var a = Quaternion.Euler(0f, i * 360f / ways, 0f) * ahead; var first = 0.8f * speed; var hit1 = NavMesh.Raycast(from, from + a * first, out var h, NavMesh.AllAreas) && !(back && now - _slow < 0.15f && Vector3.Dot(a, ahead) < -0.2f && Random.value < Blind); var leg1 = hit1 ? Mathf.Max(0f, h.distance - 0.15f) : first; if (leg1 < 0.4f) continue; var turn = from + a * leg1;
                for (var k = -bends; k <= bends; k++)
                {
                    var b = Quaternion.Euler(0f, k * 45f, 0f) * a; var leg2 = NavMesh.Raycast(turn, turn + b * first * 1.3f, out h, NavMesh.AllAreas) ? Mathf.Max(0f, h.distance - 0.15f) : first * 1.3f; var least = 6f; var end = 6f; _sim.Clear(); _sim.AddRange(_crowd);
                    for (var s = 1; s <= Steps; s++)
                    {
                        var gone = Mathf.Min(leg1 + leg2, s * Step * speed); var p = Flat(gone <= leg1 ? from + a * gone : turn + b * (gone - leg1)); end = 6f;
                        for (var j = 0; j < _sim.Count; j++) { var (q, v) = _sim[j]; var to = p - q; var d = to.magnitude; if (d > 0.7f) q += to / d * Mathf.Min(d - 0.7f, v * Step); _sim[j] = (q, v); d = (p - q).magnitude; if (d < end) end = d; if (d < least) least = d; }
                    }
                    var score = Mathf.Min(least, 3f) * 1.6f - Mathf.Max(0f, 1.5f - least) * 6f + end * 0.9f + Vector3.Dot(a, _kite) * 0.7f + Vector3.Dot(a, want) * 1.2f - Mathf.Max(0f, 2.2f - leg1 - leg2) - (clouds && gas.Reeks(from + a * Mathf.Min(leg1, 2f)) ? 5f : 0f) - (clouds && gas.Reeks(turn + b * leg2) ? 3f : 0f); if (score > top) { top = score; best = a; }
                }
            }
            return _kite = best;
        }
        Vector3 _kite; float _nextKite, _alarm; readonly List<(Vector3 at, float speed)> _crowd = new(), _sim = new();

        /// <summary>
        /// The way out. People know the rooms they have been in: they pick a far end that is not a trap, count on the dead coming nearer while they walk, prefer the way they already run, and stay with a plan as long as it is good.
        /// </summary>
        void Escape(Vector3 at, float speed)
        {
            Know(at); if (_open.Count == 0) return; var free = 5f; var top = float.MinValue; var way = _away; var end = at; var alive = ZombiesMode.Current.Undead.Alive;
            var mine = false; if (Guard is { } keep) { _mine.Clear(); foreach (var p in _open) if (Mathf.Abs(p.y - keep.y) < 2f && Flat(p - keep).magnitude < Within) _mine.Add(p); mine = _mine.Count > 0; }
            for (var i = _prize.HasValue ? -2 : -1; i < (mine ? _mine.Count : Clever ? 14 : 8); i++)
            {
                var goal = i == -2 ? _prize.Value : i < 0 ? _goal : mine ? _mine[i] : _open[Random.Range(0, _open.Count)]; if (i == -1 && (_goal == Vector3.zero || mine && !_mine.Contains(_goal))) continue; var off = Flat(goal - at).magnitude; if (i == -2 ? off < 0.8f : i < 0 || mine ? off < 2.5f : off < 5f || off > 30f) continue;
                if (!NavMesh.CalculatePath(_floor, goal, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) continue; var n = _path.GetCornersNonAlloc(_corners); if (n < 2) continue;
                var room = 5f; var gone = 0f;
                for (var k = 1; k < n && gone < 18f; k++)
                {
                    var leg = _corners[k] - _corners[k - 1]; var len = leg.magnitude; for (var s = Mathf.Min(1f, len); s <= len && gone + s < 18f; s += 1.3f) { var p = _corners[k - 1] + leg * (s / len); var t = (gone + s) / speed; foreach (var z in alive) if (z.Inside && z.IsAlive && Knows(z) && Mathf.Abs(z.transform.position.y - p.y) < 2f) room = Mathf.Min(room, Flat(z.transform.position - p).magnitude - Mathf.Min(5f, 0.7f * t * z.Velocity.magnitude)); } gone += len;
                }
                var clear = room; room += Gauss() * Blur * 0.5f; var first = Flat(_corners[1] - at).normalized; var score = room * 2.5f - Mathf.Max(0f, 1.6f - room) * 14f + Mathf.Min(12f, Room(goal)) * 0.5f + Wide(goal) * 0.6f + Mathf.Min(gone, 16f) * 0.25f + Vector3.Dot(first, _away) * 1.5f + (i == -2 ? 9f : i < 0 ? 7f : 0f) - (Time.time < _lost && Vector3.Dot(first, _wall) > 0.6f ? 12f : 0f) - (Wise && i != -2 && Crowd >= 2 && OneDoor(goal) ? 9f * Mathf.InverseLerp(9f, 5f, Wide(goal)) : 0f); if (score > top) { top = score; end = goal; way = first; free = clear; }
            }
            _away = way; _goal = end; Plan(at, end); if (free < 0.45f && Near < 3f && Crowd >= 2) _shut = Time.time + 1.2f;
        }
        /// <summary>How far one can run from there on average, in eight directions: a long hall is a better place than a round room with one door.</summary>
        float Wide(Vector3 p)
        {
            if (_wide.TryGetValue(p, out var w)) return w; for (var i = 0; i < 8; i++) { var d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 14f; w += NavMesh.Raycast(p, p + d, out var h, NavMesh.AllAreas) ? h.distance : 14f; }
            return _wide[p] = w / 8f;
        }
        readonly Dictionary<Vector3, float> _wide = new();
        List<Vector3> _places; readonly List<Vector3> _open = new(), _mine = new(); Vector3 _goal; float _known;
        void Know(Vector3 at) { if (_places == null) Learn(); if (Time.time >= _known) Reached(at); }
        /// <summary>Do all ways from there lead through one and the same spot? Then it is a trap for whoever has a crowd behind him: bunker, balcony, a room at the end of a corridor.</summary>
        bool OneDoor(Vector3 p)
        {
            var doors = 0; foreach (var g in ZombiesMode.Current.Gates) if (g.IsOpen) doors++; if (doors != _doors) { _doors = doors; _trap.Clear(); _home = null; } if (_trap.TryGetValue(p, out var t)) return t;
            var ways = new List<List<Vector3>>(); for (var i = 0; i < 40 && ways.Count < 10; i++)
            {
                var q = _open[Random.Range(0, _open.Count)]; var d = Flat(q - p).magnitude; if (d < 9f || d > 26f || !NavMesh.CalculatePath(p, q, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) continue; var n = _path.GetCornersNonAlloc(_walk); var w = new List<Vector3>();
                for (var k = 1; k < n && w.Count < 40; k++) { var leg = _walk[k] - _walk[k - 1]; var len = leg.magnitude; for (var s = 0f; s < len && w.Count < 40; s += 0.8f) w.Add(_walk[k - 1] + leg * (s / len)); } if (w.Count > 5) ways.Add(w);
            }
            t = ways.Count < 4; if (!t) for (var i = 3; i < ways[0].Count && !t; i++) { var c = ways[0][i]; if ((c - p).sqrMagnitude < 4f) continue; t = true; for (var k = 1; k < ways.Count && t; k++) t = ways[k].Exists(x => (x - c).sqrMagnitude < 1.4f); }
            return _trap[p] = t;
        }
        readonly Dictionary<Vector3, bool> _trap = new(); int _doors = -1;
        /// <summary>Where to wait for them: the place within reach with the most room around it and more than one way out.</summary>
        Vector3? Home(Vector3 at)
        {
            Know(at); if (_open.Count == 0) return null; OneDoor(_open[0]); if (_home is not { } h || Flat(h - at).magnitude > 45f)
            {
                var order = new List<Vector3>(_open); order.Sort((a, b) => (Wide(b) - Flat(b - at).magnitude * 0.06f).CompareTo(Wide(a) - Flat(a - at).magnitude * 0.06f)); _home = null; for (var i = 0; i < order.Count && i < 25 && _home == null; i++) if (Wide(order[i]) > 9f || !OneDoor(order[i])) _home = order[i]; _home ??= order[0];
            }
            return Flat(_home.Value - at).magnitude > 4f ? _home : null;
        }
        Vector3? _home;
        /// <summary>Those of them that no shut door keeps away, looked up again now and then.</summary>
        void Reached(Vector3 at) { _known = Time.time + 6f; _open.Clear(); foreach (var p in _places) if (Flat(p - at).sqrMagnitude < 1600f && NavMesh.CalculatePath(_floor, p, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete) _open.Add(p); }
        /// <summary>Places three metres apart all over the map, none of them in a corner.</summary>
        void Learn()
        {
            _places = new List<Vector3>(); var mesh = NavMesh.CalculateTriangulation(); for (var i = 0; i + 2 < mesh.indices.Length; i += 3)
            {
                Vector3 a = mesh.vertices[mesh.indices[i]], b = mesh.vertices[mesh.indices[i + 1]], c = mesh.vertices[mesh.indices[i + 2]]; var many = 1 + (int)(Vector3.Cross(b - a, c - a).magnitude * 0.5f / 6f);
                for (var k = 0; k < many; k++) { float u = Random.value, v = Random.value; if (k == 0) u = v = 1f / 3f; else if (u + v > 1f) { u = 1f - u; v = 1f - v; } var p = a + (b - a) * u + (c - a) * v; if (NavMesh.FindClosestEdge(p, out var edge, NavMesh.AllAreas) && edge.distance > 0.7f && !_places.Exists(q => (q - p).sqrMagnitude < 9f)) _places.Add(p); }
            }
            if (_places.Count == 0) _places.Add(Vector3.zero);
        }
        /// <summary>Bodies on at least three sides: no way through, only shooting helps.</summary>
        bool Pinned(Vector3 at) { var sides = 0; foreach (var z in ZombiesMode.Current.Undead.Alive) { var to = Flat(z.transform.position - at); if (z.Inside && to.sqrMagnitude < 4f) sides |= 1 << (int)(Mathf.Repeat(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 360f) / 90f); } return sides is 7 or 11 or 13 or 14 or 15; }
        /// <summary>Plans the way to a place and says whether it leads past nobody within two metres.</summary>
        bool Free(Vector3 at, Vector3 to) { Plan(at, to); var left = 12f; for (var k = 1; k < _count && left > 0f; k++) { var leg = _corners[k] - _corners[k - 1]; for (var s = 1f; s < leg.magnitude && left > 0f; s += 1.5f, left -= 1.5f) if (Room(_corners[k - 1] + leg.normalized * s) < 2f) return false; } return _count > 0; }
        float Room(Vector3 p) { var near = 20f; if (ZmBosses.Here is { } boss) near = Flat(boss.transform.position - p).magnitude; foreach (var z in ZombiesMode.Current.Undead.Alive) if (z.Inside && Knows(z) && Mathf.Abs(z.transform.position.y - p.y) < 2f) near = Mathf.Min(near, Flat(z.transform.position - p).magnitude); return near; }

        /// <summary>Something knee-high in the way: the dead step over it, people hop.</summary>
        static bool Low(Vector3 at, Vector3 way) => Physics.CapsuleCast(at + Vector3.up * 0.6f, at + Vector3.up * 0.95f, 0.12f, way, out _, 0.6f, Layers.MoveMask, QueryTriggerInteraction.Ignore) && !Physics.SphereCast(at + Vector3.up * 1.45f, 0.2f, way, out _, 0.8f, Layers.MoveMask, QueryTriggerInteraction.Ignore);
        float _slow, _hop, _lost; Vector3 _wall, _over;
        /// <summary>What stood in the way, how often, and one place where it did.</summary>
        public readonly SortedDictionary<string, (int times, Vector3 at)> Blocked = new(); bool _named;
        void Name(PlayerActor me, Vector3 at, Vector3 go, ZombiesMode mode)
        {
            var who = "nothing solid"; if (Physics.CapsuleCast(at + Vector3.up * 0.75f, at + Vector3.up * 1.45f, 0.29f, go.normalized, out var h, 0.6f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) { var t = h.collider.transform; who = t.name + (t.parent ? " in " + t.parent.name : ""); }
            else { ZombieActor near = null; foreach (var z in mode.Undead.Alive) if (Flat(z.transform.position - at).sqrMagnitude < 1.7f && Vector3.Dot(z.transform.position - at, go) > 0f) near = z; if (near) who = "the dead"; else if (Physics.Raycast(at + Vector3.up * 0.5f + go.normalized * 0.4f, Vector3.down, out h, 1f, Layers.MoveMask, QueryTriggerInteraction.Ignore) && h.point.y > at.y + 0.1f) who = "a step: " + h.collider.name; }
            var b = Blocked.GetValueOrDefault(who); Blocked[who] = (b.times + 1, at); Trace?.Invoke($"STUCK at {at:0.0} by {who}, wants to {go:0.0}, next corner {(_at < _count ? _corners[_at] : at):0.0} of {_count - _at}, goal {_goal:0.0}");
        }

        static Vector2 Off(Vector3 view, Vector3 want) { want = want.sqrMagnitude < 1e-6f ? view : want.normalized; return new Vector2(Mathf.DeltaAngle(Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg, Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg), (Mathf.Asin(Mathf.Clamp(want.y, -1, 1)) - Mathf.Asin(Mathf.Clamp(view.y, -1, 1))) * Mathf.Rad2Deg); }
        /// <summary>A boss draws back and one stands where he will strike: noticed after a moment, most of the time, and then straight out of there.</summary>
        bool Dodge(Vector3 at, float now)
        {
            var boss = ZmBosses.Here; if (!boss || !boss.Threatens(at)) { if (_threat && now < _threatAt + 0.15f) return _dodges && _aside != Vector3.zero; _threat = false; return false; }
            if (!_threat) { _threat = true; _threatAt = now + React * Random.Range(0.8f, 1.5f); _dodges = Random.value < Care; _aside = Vector3.zero; } if (!_dodges || now < _threatAt) return false;
            if (_aside != Vector3.zero && (!boss.Threatens(at + _aside * 0.8f) || Time.frameCount % 12 != 0)) return true;
            var top = float.MinValue; var last = _aside;
            for (var i = 0; i < 12; i++)
            {
                var d = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward; var way = 9f; for (var k = 1; k <= 4; k++) if (!boss.Threatens(at + d * (k * 0.7f))) { way = k * 0.7f; break; }
                var score = 10f - way * 2f + Vector3.Dot(d, last) - (NavMesh.Raycast(at, at + d * 2f, out _, NavMesh.AllAreas) ? 6f : 0f) + Mathf.Min(3f, Room(at + d * 2f)) + Mathf.Min(4f, Flat(boss.transform.position - at - d * 2f).magnitude) * 0.5f; if (score > top) { top = score; _aside = d; }
            }
            return true;
        }
        static float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-6f, Random.value))) * Mathf.Cos(Random.value * Mathf.PI * 2f);
        static void Set(ref Button b, bool now) => b.Set(now, now && !b.Held);
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
