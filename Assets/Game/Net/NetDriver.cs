using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Gives NetSession its frames, its time and the scenes. Reads what has arrived before every other Update; NetFlush sends after the last LateUpdate.</summary>
    [DefaultExecutionOrder(-300)]
    public sealed class NetDriver : MonoBehaviour
    {
        public static NetSession Session { get; private set; }
        string _auto, _address; double _tryAt, _giveUp;

        /// <summary>No socket is opened here, only when somebody presses Host, Join or looks for games.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            // Scripted runs never listen on the real network: macOS would ask the owner of this Mac.
            var local = Has("-hsNetLocal") || !GameSettings.Persist; _version = $"{Application.version} ({Commit()})";
            var s = Session = new NetSession(() => new UdpLink(), () => new LanBeacon(local), () => Time.realtimeSinceStartupAsDouble, _version, NetSession.Shape())
            {
                Local = local, Port = int.TryParse(Arg("-hsNetPort"), out var p) && p is > 0 and < 65536 ? p : 0, Enter = GameSession.Start, ToMenu = GameSession.ToMenu, KnowsMap = Knows, NoWay = l => l is UdpLink { NoWay: true }, Mute = b => b is LanBeacon { NoWay: true }, SavedName = () => GameSettings.Data.playerName,
                SaveName = n => { if (GameSettings.Data.playerName == n) return; GameSettings.Data.playerName = n; GameSettings.Save(); }, Log = m => Debug.Log("[net] " + m), Failed = Debug.LogException
            };
            s.Live = on => { NetBus.Current = on ? s : null; if (on) return; Actor.Gate = null; Time.timeScale = 1f; };
            // Tests: for so many seconds macOS seems to turn every packet away, as it does until somebody has answered its question about the local network.
            if (Arg("-hsNetShut") is { } shut && float.TryParse(shut, out var until)) UdpWire.Shut = () => Time.realtimeSinceStartupAsDouble < until;
            if (Arg("-hsNetName") is { } name) s.CallMe(name); Online.Current = s;
            var go = new GameObject("Net") { hideFlags = HideFlags.HideInHierarchy }; DontDestroyOnLoad(go); var d = go.AddComponent<NetDriver>(); go.AddComponent<NetFlush>(); d._auto = Arg("-hsNet"); d._address = Arg("-hsNetAddress"); d._giveUp = Time.realtimeSinceStartupAsDouble + 60;
        }
        static string _version;
        /// <summary>For tests: one more Mac in this process, only on 127.0.0.1. Whoever asks for it gives it its frames (Poll, Flush).</summary>
        public static NetSession Another() => new(() => new UdpLink(), () => new LanBeacon(true), () => Time.realtimeSinceStartupAsDouble, _version, NetSession.Shape()) { Local = true, Failed = Debug.LogException };
        static bool Knows(string scene) { var c = MapCatalog.Instance; return c && Array.Exists(c.maps, m => m.scene == scene && !m.zombies) && Application.CanStreamedLevelBeLoaded(scene); }
        /// <summary>The commit this build was made from, see BuildCommit.</summary>
        static string Commit() { try { return File.ReadAllText(Application.streamingAssetsPath + "/commit.txt").Trim(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "unknown"; } }
        static bool Has(string arg) => Array.IndexOf(Environment.GetCommandLineArgs(), arg) >= 0;
        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        void OnEnable() => SceneManager.sceneLoaded += OnScene;
        void OnDisable() => SceneManager.sceneLoaded -= OnScene;
        static void OnScene(Scene s, LoadSceneMode m) { if (m == LoadSceneMode.Single) Session?.MapIn(s.name); }
        void Update() { if (Session == null) return; Session.Poll(); if (_auto != null) Auto(); }
        /// <summary>-hsNet host or guest: a test game that hosts or joins by itself. A guest tries again until the host is there.</summary>
        void Auto()
        {
            var now = Time.realtimeSinceStartupAsDouble; if (Session.Role != NetRole.Solo || now > _giveUp) { _auto = null; return; } if (now < _tryAt || Session.State == OnlineState.Connecting) return; _tryAt = now + 1;
            if (_auto == "host") Session.Host(GameSession.Config); else if (_auto == "guest") Session.Join(_address ?? (Session.Port != 0 ? "127.0.0.1:" + Session.Port : "127.0.0.1")); else _auto = null;
        }
        /// <summary>Says goodbye, but loads no menu any more.</summary>
        void OnApplicationQuit() { if (Session == null) return; Session.ToMenu = () => { }; Session.Leave(); }
        void OnDestroy() { if (Session == null) return; Session.ToMenu = () => { }; Session.Leave(); if (Online.Current == (IOnline)Session) Online.Current = null; Session = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Session = null;
    }
}
