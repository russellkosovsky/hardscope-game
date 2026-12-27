using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hardscope
{
    /// <summary>The Zombies page with one map, two and three (a build without the White House borrows other maps for it), and the record of each. python3 -I Tools/app.py play NightPage .swarm/np</summary>
    public class NightPage : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        public override IEnumerator Run(ScenarioRunner t)
        {
            var d = GameSettings.Data; d.zmBestRound = 17; d.zmBestScore = 31840; d.KeepRecord("MP_Drydock", 8, 9120); d.KeepRecord("MP_Drydock", 5, 12600); t.Expect(d.Record("MP_Drydock").round == 8 && d.Record("MP_Drydock").score == 12600 && d.Record("ZM_Blackridge").round == 17 && d.Record("ZM_Nowhere").round == 0, "every map has a record of its own");
            var again = JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(d)); t.Expect(again.Record("MP_Drydock").round == 8 && again.Record("ZM_Blackridge").score == 31840, "and it is saved"); t.Expect(JsonUtility.FromJson<SettingsData>("{\"zmBestRound\":12}").Record("ZM_Blackridge").round == 12, "a record from before there were two maps is Blackridge's");
            // An evening with beta 1, which knows neither the records of later maps nor their lanterns and leaves them out of what it saves.
            d.zmSecrets.Add("MP_Drydock"); d.playerName = "Sam"; var kept = GameSettings.Later(d); var beta = GameSettings.From("{\"zmBestRound\":19,\"zmBestScore\":40000,\"xp\":900}"); t.Expect(beta.Record("MP_Drydock").round == 0, "beta 1 forgets the later map"); GameSettings.Later(beta, kept);
            t.Expect(beta.Record("MP_Drydock").round == 8 && beta.Record("MP_Drydock").score == 12600 && beta.zmSecrets.Contains("MP_Drydock") && beta.playerName == "Sam" && beta.Record("ZM_Blackridge").round == 19 && beta.xp == 900, "afterwards its record, its lantern and the name are back, and what was reached in beta 1 counts"); t.Expect(GameSettings.Later(GameSettings.From("{\"xp\":5}"), "{broken").xp == 5 && GameSettings.Later(GameSettings.From(""), "").zmRecords.Count == 0, "a damaged or missing second copy harms nothing"); d.zmSecrets.Clear(); d.playerName = "";
            var c = MapCatalog.Instance; var was = c.maps; MapEntry Lend(string scene, string name, string line) { var m = was.First(x => x.scene == scene); return new MapEntry { scene = scene, displayName = name, description = line, preview = m.preview, zombies = true }; } var real = was.Where(m => m.zombies).ToArray(); foreach (var m in real) d.KeepRecord(m.scene, 1, 1); /* a map nobody has played is picked by itself, and a press on it starts it */ var h = MenuHost.I; yield return MenuGallery.Wait(1f); h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.5f); if (h.Showing<IntroOffer>()) h.Back();
            foreach (var n in new[] { 1, 2, 3 })
            {
                c.maps = real.Take(n).Concat(new[] { Lend("MP_Drydock", "White House", "The last gala was three weeks ago. The guests stayed."), Lend("MP_Highline", "Third", "Only to see whether three fit.") }.Take(Mathf.Max(0, n - real.Length))).ToArray();
                // A page of our own beside the host's, which would keep the first one it built: so the host neither fades it in nor darkens the room behind it.
                h.Top.Root.Show(false); var page = new ZombiesScreen(); page.Show((RectTransform)h.Top.Root.parent); var dark = Ui.Box(page.Root, "Dark", Style.Ink.A(page.Scrim)); dark.Fill(-20, -20, -20, -20); dark.transform.SetAsFirstSibling(); page.Arrive(1); yield return null; page.Tick(0); yield return null; t.Expect(page.Fade.alpha == 1, "the page is really in view"); foreach (var (w, k) in new[] { (1728, 1117), (1280, 800), (2560, 1440) }) t.Shot($"maps{n}_{w}", w: w, h: k);
                var cards = page.Root.GetComponentsInChildren<MenuEntry>().Where(e => c.maps.Any(m => m.scene == e.name)).ToArray(); t.Expect(cards.Length == n, $"{n} cards"); if (n > 1) { ExecuteEvents.Execute(cards[1].gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler); yield return null; t.Expect(cards[1].GetComponentsInChildren<Shape>().Any(s => s.name == "Picked" && s.enabled) && !cards[0].GetComponentsInChildren<Shape>().Any(s => s.name == "Picked" && s.enabled), "a press picks the other map and does not start it"); t.Shot($"maps{n}_picked"); }
                page.Hide(true); h.Top.Root.Show(true);
            }
            c.maps = was;
        }
    }
}
