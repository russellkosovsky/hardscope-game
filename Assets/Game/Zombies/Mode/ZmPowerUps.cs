using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    public enum ZmPowerUp { Resupply, Deathblow, DoublePay, Nuke, Barricade, CrateSale }

    /// <summary>What the dead leave behind: when it drops, what it does and how long it lasts.</summary>
    public sealed class ZmPowerUps
    {
        public static readonly string[] Ids = { "resupply", "deathblow", "doublepay", "nuke", "barricade", "cratesale" };
        public static readonly string[] Titles = { "Resupply", "Deathblow", "Double Pay", "Nuke", "Barricade", "Crate Sale" };
        static readonly string[] Lines = { "Every magazine filled", "Every hit kills", "Everything pays double", "Nobody left standing", "All windows boarded up", "Every crate open for 10" };
        /// <summary>Each has a colour of its own: that of its rim, its beam and its pool of light. As light, so nearly pure: the night makes strong light paler than it is.</summary>
        public static readonly Color[] Lights = { new(0.02f, 1f, 0.04f), new(1f, 0.005f, 0.002f), new(1f, 0.5f, 0.006f), new(1f, 0.2f, 0f), new(0.01f, 0.2f, 1f), new(0.75f, 0.02f, 1f) };

        readonly ZombiesMode _mode; readonly float[] _until = new float[6]; readonly List<ZmPowerUp> _bag = new(); readonly List<ZmPowerUpToken> _live = new(); readonly Stack<ZmPowerUpToken>[] _free = new Stack<ZmPowerUpToken>[6];
        int _dropsThisRound; float _forceAt = 2000f, _forceStep = 2000f; bool _shownDeathblow;
        public int Collected { get; private set; }
        public IReadOnlyList<ZmPowerUpToken> Live => _live;

        public ZmPowerUps(ZombiesMode mode) => _mode = mode;
        public bool Active(ZmPowerUp p) => Time.time < _until[(int)p];
        public bool Deathblow => Active(ZmPowerUp.Deathblow);
        public bool DoublePay => Active(ZmPowerUp.DoublePay);
        public bool CrateSale => Active(ZmPowerUp.CrateSale);

        public void NewRound() => _dropsThisRound = 0;

        /// <summary>A few kills in a hundred drop something, and earning enough points always does in the end.</summary>
        public void Consider(Vector3 at, float chance = ZmRules.DropChance)
        {
            if (_dropsThisRound >= ZmRules.DropsPerRound) return;
            var due = _mode.Hero.Stats.Score >= _forceAt; if (!due && Random.value > chance) return;
            if (due) { _forceStep *= 1.14f; _forceAt = _mode.Hero.Stats.Score + _forceStep; }
            _dropsThisRound++; Drop(Next(), at);
        }

        ZmPowerUp Next()
        {
            for (var tries = 0; tries < 12; tries++)
            {
                if (_bag.Count == 0) { for (var i = 0; i < 6; i++) _bag.Insert(Random.Range(0, _bag.Count + 1), (ZmPowerUp)i); }
                var p = _bag[^1]; _bag.RemoveAt(_bag.Count - 1);
                if (p == ZmPowerUp.Barricade && _mode.BrokenWindows < 5 || p == ZmPowerUp.CrateSale && !_mode.Crates.HasMoved) continue;
                return p;
            }
            return ZmPowerUp.Resupply;
        }

        public ZmPowerUpToken Drop(ZmPowerUp p, Vector3 at)
        {
            at = _mode.Reachable(at);
            var pool = _free[(int)p] ??= new Stack<ZmPowerUpToken>(); var t = pool.Count > 0 ? pool.Pop() : ZmPowerUpToken.Create(p, _mode.WorldRoot);
            t.Show(at); _live.Add(t); return t;
        }

        public void Tick(float dt, float now)
        {
            var hero = _mode.Hero;
            for (var i = _live.Count - 1; i >= 0; i--)
            {
                var t = _live[i]; var taken = _mode.HeroUp && t.Touches(hero); if (taken) Collect(t.Kind, t.transform.position); if (!taken && !t.Tick(dt, now)) continue;
                t.Hide(taken); _live.RemoveAt(i); _free[(int)t.Kind].Push(t);
            }
            if (Deathblow != _shownDeathblow) { _shownDeathblow = Deathblow; _mode.Perks.Apply(); }
            var list = HudState.PowerUps; list.Clear();
            for (var i = 0; i < 6; i++) if (_until[i] > now) list.Add(new HudState.ActivePowerUp { Id = Ids[i], Title = Titles[i], Left = _until[i] - now, Duration = ZmRules.PowerUpSeconds });
        }

        public void Collect(ZmPowerUp p, Vector3 at)
        {
            Collected++; if (p != ZmPowerUp.Nuke) GameEvents.RaiseMoment(WorldMoment.PowerUp, at); Services.Audio.Play2D(Cues.ZmPowerUpGrab); Services.Vfx.Play("zm/powerup_grab", at + Vector3.up, Quaternion.identity); GameEvents.Announce(Titles[(int)p].ToUpperInvariant(), Lines[(int)p], AnnounceKind.Good);
            switch (p)
            {
                case ZmPowerUp.Resupply: _mode.Player.RefillAmmo(true); break;
                case ZmPowerUp.Nuke: _mode.Detonate(at); break;
                case ZmPowerUp.Barricade: foreach (var b in _mode.Barriers) b.NailAll(); _mode.Earn(ZmRules.BarricadePoints, "Barricade"); break;
                default: _until[(int)p] = Time.time + ZmRules.PowerUpSeconds; break;
            }
        }
    }
}
