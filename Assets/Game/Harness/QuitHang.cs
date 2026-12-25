using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Hangs on purpose while the game quits, for a minute. QuitInTime has to end it after five seconds, with exit code -14 (ended by the system's alarm).
    ///   python3 -I Tools/app.py play QuitHang .swarm/quit --seconds 5
    /// </summary>
    public class QuitHang : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        public override IEnumerator Run(ScenarioRunner t) { yield return null; t.Expect(!Application.isEditor, "only means something in the finished game"); if (!Application.isEditor) Application.quitting += () => System.Threading.Thread.Sleep(60000); }
    }
}
