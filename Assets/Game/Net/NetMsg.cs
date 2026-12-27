namespace Hardscope
{
    /// <summary>Every kind of message there is. The byte on the wire is the number; add at the end of your block only, both sides always run the same version. Who answers for a block is in docs/MULTIPLAYER.md.</summary>
    public enum NetMsg : byte
    {
        // session (NetSession)
        Hello = 1, Welcome, Refused, Lobby, Rename, ChangeTeam, Launch, Loaded, ToLobby, Bye, Ping, Pong,
        // people and bots in motion (NetPoses)
        MyPose = 32, World, Act, Holds,
        // fighting (NetCombat, NetThrows)
        Shot = 64, Claim, Hurt, Died, Thrown, WentOff, Stuck,
        // the match (NetMatch)
        Roster = 96, Phase, Score, SpawnAt, WantSpawn, Points, Medal, Announce, Result, StreakReady, UseStreak, Streak, StreakShell, GunshipPose, Nuke,
        // the map (NetPanes)
        Pane = 160, Panes,
        // the undead (NetUndead)
        UndeadPoses = 192, UndeadBorn, UndeadDoes, UndeadStruck, MyHealth,
        // the house and the night (NetZombies)
        HouseSays, HouseAsks, Hands
    }

    /// <summary>Loose: may get lost, may be overtaken; for what the next one replaces. Sure: arrives, once, and in order among all Sure messages.</summary>
    public enum Lane : byte { Loose, Sure }
}
