using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hardscope
{
    /// <summary>
    /// Every page of the menus, measured: can the highlight get to every part and back again with four directions, can a pointer hit every part, is it inside the screen and large enough.
    ///   python3 -I Tools/u.py play Reach .swarm/reach
    /// </summary>
    public class Reach : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        const float Smallest = 40; // units, about a centimetre on a 14 inch screen
        readonly List<RaycastResult> _hits = new();

        public override IEnumerator Run(ScenarioRunner t)
        {
            var h = MenuHost.I; var known = new HashSet<Type>(); T Open<T>() where T : MenuScreen, new() { var w = System.Diagnostics.Stopwatch.StartNew(); var page = h.Open<T>(); if (known.Add(typeof(T))) t.Log($"{typeof(T).Name} built and opened in {w.Elapsed.TotalMilliseconds:0} ms"); return page; } // in the editor, about three times slower than in a build
            InputHints.Forced = Device.Trackpad; MenuHooks.TrackpadForce = () => new Vector2(0.3f, 0.45f); MenuHooks.TrackpadCalibrate ??= done => done(); MenuHooks.TrackpadCheck ??= done => done(); Haptics.SystemClick ??= new MenuGallery.PretendClick();
            yield return MenuGallery.Wait(0.3f); h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.5f); if (!h.Showing<IntroOffer>()) Open<IntroOffer>(); yield return Page(t, "introduction offer"); h.Back(); yield return Page(t, "main menu"); yield return Meter(t);
            Open<PlayScreen>(); foreach (var m in Play.Modes) { MenuGallery.Find(h.Top, m.name).GetComponent<MenuEntry>().Click(); yield return Page(t, "multiplayer, " + m.name); } h.Back();
            Open<ZombiesScreen>(); yield return Page(t, "zombies"); h.Back(); Open<ClassEditor>(); foreach (var slot in new[] { "Primary0", "Secondary1", "Lethal2", "Tactical3", "Perk4", "Muzzle0", "Camo0", "Magazine1", "Camo1" }) { MenuGallery.Find(h.Top, slot).GetComponent<MenuEntry>().Click(); yield return Page(t, "class editor, " + slot); } h.Back();
            foreach (var scheme in new[] { TrackpadScheme.TwoFinger, TrackpadScheme.Squeeze }) { GameSettings.Data.trackpadScheme = scheme; Open<SettingsScreen>().Go("Trackpad", true); yield return Page(t, "settings, trackpad, " + scheme); h.Back(); } GameSettings.Data.trackpadScheme = TrackpadScheme.TwoFinger;
            Open<SettingsScreen>(); foreach (var p in new[] { "Mouse", "Gamepad", "Keys", "Game", "Picture", "Sound" }) { h.Page<SettingsScreen>().Go(p); yield return Page(t, "settings, " + p); } h.Back(); Open<CreditsScreen>(); yield return Page(t, "credits"); h.Back();
            foreach (var d in new[] { Device.Mouse, Device.Gamepad }) { InputHints.Forced = d; yield return MenuGallery.Wait(0.1f); Open<SettingsScreen>().Go("Trackpad", true); yield return Page(t, "settings, trackpad, on a " + d); h.Back(); }

            // Playing together, with a pretend network.
            InputHints.Forced = Device.Trackpad; var was = Online.Current; var net = new FakeOnline(); Online.Current = net; Open<TogetherScreen>(); yield return Page(t, "play together, nobody there"); net.Offer(); yield return Page(t, "play together, four games"); MenuGallery.Find(h.Top, "Host a game").GetComponent<MenuEntry>().Click(); foreach (var m in Together.Modes) { yield return MenuGallery.Wait(0.1f); MenuGallery.Find(h.Top, m.name).GetComponent<MenuEntry>().Click(); yield return Page(t, "lobby of the host, " + m.name); if (m.mode == GameMode.TeamDeathmatch) net.Fill(11); }
            Online.Current.Leave(); yield return null; net.Join("1.2.3.4"); net.Fill(2); yield return Page(t, "lobby of a guest"); net.Leave(); yield return null; h.Back(); Online.Current = was;

            // The pages over a match, with a pretend one.
            InputHints.Forced = Device.Trackpad; var g = new FakeGame(Local.View); HudState.Alive = false; g.Phase = MatchPhase.Loading; Open<ClassPicker>().Opening = true; yield return Page(t, "class picker, before the match"); h.CloseAll(); HudState.Alive = true; g.Phase = MatchPhase.Playing;
            Open<PauseMenu>(); yield return Page(t, "pause"); MenuGallery.Find(h.Top, "Leave").GetComponent<MenuEntry>().Click(); yield return Page(t, "pause, asking"); h.Back(); Open<ClassPicker>().Opening = false; yield return Page(t, "class picker, from the pause"); h.CloseAll();
            Open<EndScreen>(); yield return MenuGallery.Wait(1); yield return Page(t, "end of a match"); g.Mode = GameMode.Zombies; h.CloseAll(); Open<EndScreen>(); yield return Page(t, "end of Zombies"); h.CloseAll(); HudState.Clear();
        }

        /// <summary>Does it notice? A speck outside the screen, a button under another one, a highlight that cannot move.</summary>
        IEnumerator Meter(ScenarioRunner t)
        {
            var top = MenuHost.I.Top; var speck = MenuEntry.Make(Ui.Rect(top.Root, "Speck", Ui.TopRight, new Vector2(30, 0), new Vector2(20, 20))); var under = MenuEntry.Make(Ui.Rect(top.Root, "Under", Ui.TopLeft, new Vector2(100, -300), new Vector2(200, 50))); under.transform.SetAsFirstSibling(); yield return null; Canvas.ForceUpdateCanvases();
            var all = top.Root.GetComponentsInChildren<MenuEntry>().ToList(); var bad = new List<string>(); yield return Pointing(top, all, bad); var said = string.Join("; ", bad); t.Expect(said.Contains("\"Speck\" is only") && said.Contains("\"Speck\" sticks out") && said.Contains("\"Under\" is covered"), "the meter sees what is wrong: " + said); UnityEngine.Object.Destroy(speck.gameObject); UnityEngine.Object.Destroy(under.gameObject); yield return null;
            var nav = top.First.navigation; var none = nav; none.mode = UnityEngine.UI.Navigation.Mode.None; top.First.navigation = none; bad.Clear(); Directions(top.First, top.Root.GetComponentsInChildren<MenuEntry>().ToList(), bad); top.First.navigation = nav; t.Expect(bad.Count >= 5, $"and a highlight that is stuck ({bad.Count})");
        }

        IEnumerator Page(ScenarioRunner t, string page)
        {
            yield return MenuGallery.Wait(0.25f); Canvas.ForceUpdateCanvases(); var top = MenuHost.I.Top; var bad = new List<string>(); var all = top.Root.GetComponentsInChildren<MenuEntry>().Where(e => e.IsInteractable()).ToList();
            Directions(top.First, all, bad); yield return Pointing(top, all, bad); t.Expect(bad.Count == 0, $"{page}: {all.Count} parts in reach{(bad.Count > 0 ? ", but " + string.Join("; ", bad.Take(12)) : "")}");
        }

        /// <summary>Where a press of an arrow leads. Left and right belong to a row that they adjust.</summary>
        public static MenuEntry Beside(MenuEntry e, MoveDirection d) => (d switch { MoveDirection.Up => e.FindSelectableOnUp(), MoveDirection.Down => e.FindSelectableOnDown(), _ when e.Adjust != null => null, MoveDirection.Left => e.FindSelectableOnLeft(), _ => e.FindSelectableOnRight() }) as MenuEntry;
        public static readonly MoveDirection[] Ways = { MoveDirection.Up, MoveDirection.Down, MoveDirection.Left, MoveDirection.Right };

        static void Directions(MenuEntry first, List<MenuEntry> all, List<string> bad)
        {
            if (!first || !first.IsActive()) { bad.Add("nothing has the highlight"); return; }
            var next = all.ToDictionary(e => e, e => Ways.Select(w => Beside(e, w)).Where(n => n).ToList()); HashSet<MenuEntry> From(MenuEntry e, Func<MenuEntry, IEnumerable<MenuEntry>> step) { var seen = new HashSet<MenuEntry> { e }; var todo = new Queue<MenuEntry>(seen); while (todo.Count > 0) foreach (var n in step(todo.Dequeue())) if (seen.Add(n)) todo.Enqueue(n); return seen; }
            var there = From(first, e => next.TryGetValue(e, out var n) ? n : Enumerable.Empty<MenuEntry>()); var back = From(first, e => all.Where(a => next[a].Contains(e))); bad.AddRange(all.Where(e => !there.Contains(e)).Select(e => $"no way to \"{e.name}\"")); bad.AddRange(all.Where(e => there.Contains(e) && !back.Contains(e)).Select(e => $"no way back from \"{e.name}\"")); bad.AddRange(there.Where(e => !all.Contains(e)).Select(e => $"the highlight can leave the page for \"{e.name}\""));
        }

        IEnumerator Pointing(MenuScreen page, List<MenuEntry> all, List<string> bad)
        {
            var c = new Vector3[4]; var parts = all.Select(e => (r: (RectTransform)e.transform, tap: false)).Concat(page.Root.GetComponentsInChildren<Tap>().Where(x => x.GetComponentInParent<CanvasGroup>() is not { interactable: false }).Select(x => (r: (RectTransform)x.transform, tap: true))).ToList();
            foreach (var (r, tap) in parts)
            {
                if (!r) continue; var name = tap ? r.parent.parent.name + " / " + r.name : r.name; var list = r.GetComponentInParent<ScrollList>(); if (list) { Transform row = r; while (row.parent != list.Content) row = row.parent; list.Reveal((RectTransform)row); list.Offset = list.Offset; Canvas.ForceUpdateCanvases(); }
                if (Mathf.Min(r.rect.width, r.rect.height) < Smallest) bad.Add($"\"{name}\" is only {r.rect.width:0} x {r.rect.height:0}");
                var frame = list ? (RectTransform)list.transform : (RectTransform)MenuHost.I.Canvas.transform; frame.GetWorldCorners(c); var a = (Vector2)c[0]; var b = (Vector2)c[2]; r.GetWorldCorners(c); if (c[0].x < a.x - 2 || c[0].y < a.y - 2 || c[2].x > b.x + 2 || c[2].y > b.y + 2) bad.Add($"\"{name}\" sticks out of the {(list ? "list" : "screen")}");
                var at = new PointerEventData(EventSystem.current) { position = (c[0] + c[2]) / 2 }; _hits.Clear(); EventSystem.current.RaycastAll(at, _hits); if (_hits.Count == 0) bad.Add($"\"{name}\" cannot be hit"); else if (!_hits[0].gameObject.transform.IsChildOf(r)) bad.Add($"\"{name}\" is covered by \"{_hits[0].gameObject.transform.parent.name}\"");
            }
            yield break;
        }
    }
}
