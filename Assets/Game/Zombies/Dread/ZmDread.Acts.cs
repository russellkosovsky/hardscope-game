using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>The frights themselves. Each has a question (is there a place for it right now? it remembers it) and a course of a few seconds. All of them end by themselves, and at once when the player shoots or a fight begins.</summary>
    public sealed partial class ZmDread
    {
        sealed class Act { public string Kind; public float Weight; public int From; public Func<bool> Find; public Func<IEnumerator> Play; /// <summary>Changes something behind the player's back; needs no quiet eye.</summary>
            public bool Secretly; }
        readonly List<Act> _acts = new(); readonly List<string> _kinds = new(); readonly List<float> _weights = new(); readonly List<int> _places = new(); readonly List<Act> _able = new();
        DreadPiece _piece; Vector3 _spot, _to; Quaternion _turnTo; ZmGate _gate; int _place; int _seedNow;
        static readonly int PassId = Shader.PropertyToID("_Pass"), CloseId = Shader.PropertyToID("_Close"), GlowId = Shader.PropertyToID("_Glow"), WayId = Shader.PropertyToID("_Way");

        partial void Learn()
        {
            void A(string kind, float weight, int from, Func<bool> find, Func<IEnumerator> play, bool secretly = false) => _acts.Add(new Act { Kind = kind, Weight = weight, From = from, Find = find, Play = play, Secretly = secretly });
            A("pane", 3f, 1, () => Piece(DreadPiece.What.Pane, 3.5f, 15f, true), Pane); A("figure", 1f, 2, FindEnd, Figure); A("crossing", 2.2f, 1, FindCrossing, Crossing); A("window", 2f, 1, FindWindow, Passer); A("hands", 3.5f, 2, () => Piece(DreadPiece.What.Hands, 1.8f, 9f, true), Hands);
            A("steps", 0.6f, 1, FindCeiling, Steps); A("door", 2.5f, 1, () => Piece(DreadPiece.What.Door, 3f, 15f, true), Door); A("knock", 1f, 1, FindGate, Knock); A("chair", 2.5f, 1, () => Piece(DreadPiece.What.Chair, 2.5f, 12f, true), Chair); A("candles", 2f, 1, () => Piece(DreadPiece.What.Candles, 1.5f, 10f, true), Candles);
            A("sheet_breath", 2.5f, 1, () => Piece(DreadPiece.What.Body, 1.2f, 6f, true) && _piece.Seen == false, SheetBreath); A("sheet_gone", 1f, 2, () => Piece(DreadPiece.What.Body, 5f, 20f, false) && _piece.Seen, SheetGone, true); A("painting", 1.2f, 1, () => Piece(DreadPiece.What.Painting, 2.5f, 18f, false), Painting, true);
            A("moved", 1.2f, 1, () => Piece(DreadPiece.What.Moves, 3f, 18f, false), Moved, true); A("coats", 3f, 1, () => Piece(DreadPiece.What.Coats, 2f, 14f, true), Coats); A("lamps_behind", 2.5f, 1, FindDark, LampsBehind); A("edge", 4f, 1, FindEdge, Edge); A("front_door", 3f, 1, FindFront, FrontDoor);
        }

        /// <summary>For tests and films: this kind now, if there is a place for it.</summary>
        public bool Do(string kind) { if (_busy) return false; foreach (var a in _acts) if (a.Kind == kind && a.Find()) { StartCoroutine(Run(a)); return true; } return false; }
        public IEnumerable<string> Kinds { get { foreach (var a in _acts) yield return a.Kind; } }
        public Vector3 LastSpot => _spot;

        bool Something()
        {
            _kinds.Clear(); _weights.Clear(); _places.Clear(); _able.Clear(); foreach (var a in _acts) { if (a.Secretly || _mode.Round < a.From || !a.Find()) continue; _able.Add(a); _kinds.Add(a.Kind); _weights.Add(a.Weight); _places.Add(_place); }
            // What works anywhere waits a while for what belongs to a place: he may be on his way to it.
            var special = false; foreach (var k in _kinds) if (k is not ("steps" or "figure" or "knock")) special = true; if (!special && Time.time < Mind.DueSince + Patience) return false;
            var i = Mind.Pick(_kinds, _weights, _places, Random.value); if (i < 0 || !_able[i].Find()) return false; StartCoroutine(Run(_able[i])); return true;
        }
        const float Patience = 25f;
        /// <summary>What changes behind his back has a clock of its own: it costs nobody a fright, and he may find it or not.</summary>
        void Quietly(float now)
        {
            if (now < _nextQuiet) return; _nextQuiet = now + 4f; var from = Random.Range(0, _acts.Count); for (var i = 0; i < _acts.Count; i++) { var a = _acts[(from + i) % _acts.Count]; if (!a.Secretly || a.Kind == _lastQuiet || _mode.Round < a.From || !a.Find()) continue; _lastQuiet = a.Kind; _nextQuiet = now + Random.Range(45f, 80f); Diary.Add(new Event { At = now, Kind = a.Kind, Where = _spot, Round = _mode.Round, Tension = Mind.Tension, Quietly = true }); StartCoroutine(a.Play()); return; }
        }
        float _nextQuiet = 20f; string _lastQuiet = "";
        IEnumerator Run(Act a)
        {
            _busy = true; _seedNow = Random.Range(0, 1 << 20); HouseMood.LastScare = Time.time; Diary.Add(new Event { At = Time.time, Kind = a.Kind, Where = _spot, Round = _mode.Round, Tension = Mind.Tension }); Mind.Done(a.Kind, _place, Time.time, _mode.Round, Random.value);
            var e = a.Play(); while (true) { bool more; try { more = e.MoveNext(); } catch (Exception x) { Debug.LogException(x); more = false; } if (!more) break; yield return e.Current; }
            Guest.Hide(); _busy = false;
        }
        /// <summary>He has other worries now.</summary>
        bool Broken => Mind.Tension > 0.55f || Time.time - _shotAt < 0.25f || _mode.Phase != MatchPhase.Playing || ZmBosses.Here;

        // ---- looking

        float Off(Vector3 p) => Vector3.Angle(_look, p - _eye);
        bool Clear(Vector3 p) => !Physics.Linecast(_eye, p, Layers.SightMask, QueryTriggerInteraction.Ignore);
        bool Sees(Vector3 p, float within = 36f) => Off(p) < within && Clear(p);
        bool Hidden(Vector3 p) => Off(p) > 62f || !Clear(p) && !Clear(p + Vector3.up * 0.5f);
        /// <summary>Not where the secret has its things: nobody shall take one for the other. Nor among the dead.</summary>
        bool Away(Vector3 p, float far = 4f) { foreach (var s in _secret) if ((s - p).sqrMagnitude < far * far) return false; foreach (var z in _mode.Undead.Alive) if (z && z.IsAlive && (z.transform.position - p).sqrMagnitude < 16f) return false; return true; }
        static int Code(Vector3 p) => Mathf.RoundToInt(p.x * 2f) * 73856093 ^ Mathf.RoundToInt(p.y) * 19349663 ^ Mathf.RoundToInt(p.z * 2f) * 83492791 | 1;
        int _from;
        bool Piece(DreadPiece.What what, float near, float far, bool seen)
        {
            var all = DreadPiece.All; if (all.Count == 0) return false; _from = Random.Range(0, all.Count); for (var i = 0; i < all.Count; i++)
            {
                var p = all[(_from + i) % all.Count]; if (p.what != what || Code(p.transform.position) == Mind.LastPlace) continue; var d = Vector3.Distance(_eye, p.Middle); if (d < near || d > far || Mathf.Abs(p.Middle.y - _eye.y) > (seen ? 2.4f : 3f)) continue; var front = what is DreadPiece.What.Pane or DreadPiece.What.Hands or DreadPiece.What.Door or DreadPiece.What.Painting ? p.Middle + p.transform.forward * 0.25f : p.Over; if (seen ? !Sees(front) : !Hidden(front)) continue; if (!Away(p.Middle, 3f)) continue; _piece = p; _spot = p.Middle; _place = Code(p.transform.position); return true;
            }
            return false;
        }

        // ---- a shadow behind frosted glass

        IEnumerator Pane()
        {
            var p = _piece; var close = Random.Range(0.25f, 0.6f); p.Say(CloseId, close); p.Say(WayId, Random.value < 0.5f ? 1f : -1f); var stops = Random.value < 0.45f; Services.Audio.Play2D(WhCues.ScareShadow, 0.8f); for (var k = 0f; k < (stops ? 0.5f : 1f); k += Time.deltaTime / 3.6f) { p.Say(PassId, k); if (Broken) break; yield return null; }
            if (stops && !Broken)
            {
                // It has heard something. It comes up to the glass, and the light behind it dies.
                yield return new WaitForSeconds(0.7f); for (var t = 0f; t < 1.3f && !Broken; t += Time.deltaTime) { p.Say(CloseId, Mathf.Lerp(close, 1f, t / 1.3f)); yield return null; } Services.Audio.PlayAt(WhCues.ScareBreath, p.Middle, 0.9f); for (var t = 0f; t < 1.6f && !Broken; t += Time.deltaTime) yield return null; foreach (var g in Dying) { p.Say(GlowId, g); yield return new WaitForSeconds(0.06f); } p.Say(PassId, -1f); yield return new WaitForSeconds(2.5f); for (var t = 0f; t < 2f; t += Time.deltaTime) { p.Say(GlowId, t / 2f); yield return null; }
            }
            p.Say(PassId, -1f); p.Say(GlowId, 1f);
        }
        static readonly float[] Dying = { 0.3f, 1.1f, 0.15f, 0.7f, 0.05f, 0f };

        // ---- somebody at the end of a hall

        /// <summary>Where a light burns behind him, as seen from here: only then one sees more than a dark speck.</summary>
        bool FindEnd()
        {
            if (!Guest.Ready) return false; _allLamps ??= FindObjectsByType<Light>(FindObjectsInactive.Exclude); var most = 0.35f; var found = false; for (var i = 0; i < DreadPlaces.Ends.Length + 14; i++)
            {
                // The known ends of halls, and any floor ahead of him: furniture moves, the list does not know.
                Vector3 p; if (i < DreadPlaces.Ends.Length) p = DreadPlaces.Ends[i]; else { p = _eye + Quaternion.Euler(0f, Random.Range(-24f, 24f), 0f) * Flat(_look).normalized * Random.Range(10f, 17f); p.y = _mode.HeroGround.y; }
                var d = Vector3.Distance(p, _eye); if (d < 9f || d > 18.5f || Mathf.Abs(p.y + 1.6f - _eye.y) > 1.6f || Code(p) == Mind.LastPlace || !Sees(p + Vector3.up * 1.6f, 30f) || !Clear(p + Vector3.up * 0.9f) || !Away(p, 3f)) continue;
                if (!NavMesh.SamplePosition(p, out var hit, 0.8f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - p.y) > 0.4f) continue; var score = Behind(p) * Random.Range(0.7f, 1.3f); if (score < most) continue; most = score; _spot = hit.position; _place = Code(p); found = true;
            }
            return found;
        }
        Light[] _allLamps;
        float Behind(Vector3 p)
        {
            var sum = 0f; var way = Flat(p - _eye).normalized; foreach (var l in _allLamps) { if (!l || !l.isActiveAndEnabled || l.type == LightType.Directional) continue; var to = l.transform.position - (p + Vector3.up * 1.3f); if (to.sqrMagnitude > 49f || Mathf.Abs(to.y) > 3.5f) continue; sum += l.intensity / (1f + to.sqrMagnitude) * (Vector3.Dot(Flat(to).normalized, way) > 0.1f ? 1f : 0.25f); } return sum;
        }
        IEnumerator Figure()
        {
            // He was not there before the lights blinked, and will not be after they do it again.
            Blink(0.1f); yield return new WaitForSeconds(0.05f); Guest.Show(_spot, Quaternion.LookRotation(Flat(_eye - _spot)), DreadPlaces.Clothes(_mode.HeroZone), _seedNow); var seen = 0f; var said = false;
            for (var t = 0f; t < 6f; t += Time.deltaTime) { Guest.Body.Watch(_eye); Guest.Face(_eye - _spot, Time.deltaTime * 0.8f); if (Sees(Guest.Chest, 24f)) { seen += Time.deltaTime; if (!said && seen > 0.25f) { said = true; Services.Audio.Play2D(WhCues.ScareShadow); } } if (seen > 2.1f || Broken || (_eye - _spot).sqrMagnitude < 42f) break; yield return null; }
            Blink(0.16f); yield return new WaitForSeconds(0.05f); Guest.Hide(); yield return new WaitForSeconds(0.5f);
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-4f ? Vector3.forward : v; }

        // ---- somebody runs across, far off

        bool FindCrossing()
        {
            if (!Guest.Ready) return false; var all = DreadPlaces.Crossings; var from = Random.Range(0, all.Length); for (var i = 0; i < all.Length; i++)
            {
                var (a, b) = all[(from + i) % all.Length]; if (Mathf.Abs(a.y + 1.6f - _eye.y) > 1.6f) continue; var mid = (a + b) * 0.5f; var d = Vector3.Distance(mid, _eye); if (d < 6.5f || d > 17f || Off(mid) > 34f || Code(mid) == Mind.LastPlace || !Away(mid, 2.5f)) continue; if (Random.value < 0.5f) (a, b) = (b, a);
                if (!Hidden(a + Vector3.up * 1.2f) || !Hidden(b + Vector3.up * 1.2f)) continue; var open = 0; for (var k = 1; k < 8; k++) if (Clear(Vector3.Lerp(a, b, k / 8f) + Vector3.up * 1.2f)) open++; if (open is 0 or > 6) continue;
                if (!NavMesh.SamplePosition(a, out var ha, 1f, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var hb, 1f, NavMesh.AllAreas) || (ha.position - _mode.Hero.transform.position).sqrMagnitude < 25f) continue; _spot = ha.position; _to = hb.position; _place = Code(mid); return true;
            }
            return false;
        }
        IEnumerator Crossing()
        {
            Guest.Show(_spot, Quaternion.LookRotation(Flat(_to - _spot)), DreadPlaces.Clothes(_mode.HeroZone), _seedNow); Guest.Go(_to, UndeadGait.Jog, 1.3f); var said = false;
            for (var t = 0f; t < 9f && Guest.Going; t += Time.deltaTime) { if ((Guest.At.position - _mode.Hero.transform.position).sqrMagnitude < 20f) break; Guest.Step(Time.deltaTime); if (!said && Sees(Guest.Chest, 40f)) { said = true; Services.Audio.Play2D(WhCues.ScareShadow, 0.9f); } yield return null; }
            for (var t = 0f; t < 1.5f && !Hidden(Guest.Chest); t += Time.deltaTime) yield return null; if (!Hidden(Guest.Chest)) { Blink(0.12f); yield return new WaitForSeconds(0.05f); }
        }

        // ---- somebody outside, passing the windows

        bool FindWindow()
        {
            if (!Guest.Ready) return false; var best = false; var most = 0f; foreach (var (a, b) in DreadPlaces.Outside)
            {
                if (Mathf.Abs(a.y + 1.6f - _eye.y) > 2f) continue; var way = (b - a).normalized; var len = (b - a).magnitude; var along = Mathf.Clamp(Vector3.Dot(_eye + Flat(_look).normalized * 3f - a, way), 0f, len);
                for (var s = -3f; s <= 3f; s += 1f) { var at = a + way * Mathf.Clamp(along + s, 0f, len); var p = at + Vector3.up * 1.5f; var d = Vector3.Distance(p, _eye); if (d < 2.2f || d > 8f || !Sees(p, 32f) || Code(at) == Mind.LastPlace || Boarded(at)) continue; var from = Mathf.Clamp(along + s - 4.5f, 0f, len); var to = Mathf.Clamp(along + s + 4.5f, 0f, len); if (Random.value < 0.5f) (from, to) = (to, from); if (Mathf.Abs(to - from) < 5f || Clear(a + way * from + Vector3.up * 1.4f) && Off(a + way * from) < 62f) continue; var score = Random.value + 4f / d; if (score < most) continue; most = score; _spot = a + way * from; _to = a + way * to; _place = Code(at); best = true; }
            }
            return best;
        }
        IEnumerator Passer()
        {
            // The wall hides his legs, so he may stand a hand higher: head and one shoulder show over the sill. In the middle of the window he stops, turns his head, and goes on.
            Guest.Show(_spot + Vector3.up * Taller, Quaternion.LookRotation(_to - _spot), "garden", _seedNow); Guest.Go(_to + Vector3.up * Taller, UndeadGait.Walk, 1.1f, true); var said = false; var looked = false; var before = 180f;
            for (var t = 0f; t < 10f && Guest.Going; t += Time.deltaTime)
            {
                var seen = Sees(Guest.Head, 38f); if (seen && !said) { said = true; Services.Audio.Play2D(WhCues.ScareShadow, 0.8f); } var off = Off(Guest.Head); if (seen && !looked && off > before && off < 22f) { looked = true; for (var w = 0f; w < 1.1f && !Broken; w += Time.deltaTime) { Guest.Body.Watch(_eye); if (w > 0.25f) Guest.Face(_eye - Guest.At.position, Time.deltaTime * 1.6f); yield return null; } } before = off;
                Guest.Step(Time.deltaTime); yield return null;
            }
            for (var t = 0f; t < 4f && !Hidden(Guest.Head); t += Time.deltaTime) yield return null; if (!Hidden(Guest.Head)) { Blink(0.12f); yield return new WaitForSeconds(0.05f); }
        }
        const float Taller = 0.3f;
        /// <summary>Behind planks one sees a belly at best.</summary>
        bool Boarded(Vector3 at) { foreach (var b in _mode.Barriers) if (b && b.PlanksLeft > 1 && Flat(b.transform.position - at).sqrMagnitude < 3.2f && Mathf.Abs(b.transform.position.y - at.y) < 3f) return true; return false; }

        // ---- somebody looks down through a hole in the ceiling, and draws back

        bool FindEdge()
        {
            if (!Guest.Ready) return false; foreach (var (c, half) in DreadPlaces.Holes)
            {
                if (_eye.y > c.y - 1.5f || c.y - _eye.y > 6f || Code(c) == Mind.LastPlace) continue; var way = Flat(c - _eye); if (way.magnitude < 1.5f || way.magnitude > 5.4f || Off(c) > 52f) continue; way.Normalize(); var out_ = Mathf.Min(half.x / Mathf.Max(0.05f, Mathf.Abs(way.x)), half.y / Mathf.Max(0.05f, Mathf.Abs(way.z))); var at = c + way * (out_ + 0.35f);
                if (!NavMesh.SamplePosition(at, out var hit, 0.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - c.y) > 0.5f || !Clear(hit.position + Vector3.up * 1.5f)) continue; _spot = hit.position; _to = _spot + way * 1.9f; _place = Code(c); return true;
            }
            return false;
        }
        IEnumerator Edge()
        {
            Guest.Show(_to, Quaternion.LookRotation(Flat(_spot - _to)), DreadPlaces.Clothes("upstairs"), _seedNow); Guest.Body.SetGait(UndeadGait.Shamble, 1f); Trickle(_spot + Vector3.down * 0.65f - Flat(_to - _spot).normalized * 0.4f); var t = 0f; for (; t < 1f; t += Time.deltaTime / 1.7f) { Guest.At.position = Vector3.Lerp(_to, _spot, Mathf.SmoothStep(0f, 1f, t)); Guest.Body.Watch(_eye); yield return null; }
            var seen = 0f; for (t = 0f; t < 4f && seen < 1.3f && !Broken; t += Time.deltaTime) { Guest.Body.Watch(_eye); if (Sees(Guest.Head, 20f)) { if (seen == 0f) Services.Audio.PlayAt(WhCues.ScareBreath, Guest.Head); seen += Time.deltaTime; } yield return null; }
            for (t = 0f; t < 1f; t += Time.deltaTime / 0.75f) { Guest.At.position = Vector3.Lerp(_spot, _to, t * t); Guest.Body.Watch(_eye); yield return null; } Services.Audio.PlayAt(WhCues.ScareFall, _to, 0.5f);
        }

        // ---- something outside wants in

        bool FindFront()
        {
            _piece = null; foreach (var x in DreadPiece.All) if (x.what == DreadPiece.What.Planks && Mathf.Abs(x.Middle.y - _eye.y) < 2.5f) { var far = Vector3.Distance(x.Middle, _eye); if (far > 3f && far < 15f && Sees(x.Middle + x.transform.forward * 0.6f, 50f) && Code(x.transform.position) != Mind.LastPlace) _piece = x; }
            if (!_piece) return false; _spot = _piece.Middle; _place = Code(_piece.transform.position); return true;
        }
        /// <summary>Sand out of a joint: here a little, there more, never in step.</summary>
        IEnumerator Along(Vector3 middle, Vector3 way, float half, int times) { for (var i = 0; i < times; i++) { Trickle(middle + way * Random.Range(-half, half)); yield return new WaitForSeconds(Random.Range(0.02f, 0.16f)); } }
        /// <summary>Three blows from outside, the last one with a run: the planks jump, dust falls from the frame, a suitcase tips over.</summary>
        IEnumerator FrontDoor()
        {
            var p = _piece; var way = p.transform.forward; for (var i = 0; i < 3 && !Broken; i++)
            {
                var hard = i == 2 ? 1f : 0.65f; Services.Audio.PlayAt(Cues.ZmBoardBreak, _spot, 0.6f * hard, 0.55f); Services.Vfx.Shake(_spot, 0.22f * hard, 16f); StartCoroutine(Along(_spot + Vector3.up * 1.45f + way * 0.15f, p.transform.right, 1.25f, i == 2 ? 6 : 3)); Push(_spot, 9f, 0.35f * hard); var over = i == 2 && p.after && !p.Seen; if (over) p.Seen = true;
                for (var t = 0f; t < (i == 1 ? 1.5f : 0.8f); t += Time.deltaTime) { p.mover.localPosition = p.Home + Vector3.forward * (0.055f * hard * Mathf.Exp(-t * 9f) * Mathf.Cos(t * 34f)); p.mover.localRotation = Quaternion.Euler(0f, 0f, 1.6f * hard * Mathf.Exp(-t * 7f) * Mathf.Sin(t * 27f)); if (over) { var f = Mathf.Clamp01((t - 0.06f) / 0.42f); p.after.transform.localRotation = Quaternion.Euler(86f * f * f, 0f, 0f); if (f >= 1f) { over = false; Services.Audio.PlayImpact(SurfaceType.Wood, p.after.transform.position); } } yield return null; }
                p.mover.localPosition = p.Home; p.mover.localRotation = Quaternion.identity;
            }
        }

        // ---- hands through a gap

        IEnumerator Hands()
        {
            var p = _piece.transform; var hole = p.position + p.up * 1.12f; var right = p.right; var way = p.forward; Guest.Show(p.position - way * 0.45f - p.up * 0.11f, Quaternion.LookRotation(way), DreadPlaces.Clothes(_mode.HeroZone), _seedNow); Services.Audio.PlayAt(WhCues.ScareHands, hole); var plaster = false;
            const float len = 4.2f; for (var t = 0f; t < len; t += Time.deltaTime)
            {
                var k = Mathf.SmoothStep(0f, 1f, t / 0.28f) * (1f - Mathf.SmoothStep(0f, 1f, (t - len + 0.5f) / 0.45f)); if (Broken && t < len - 0.5f) t = len - 0.5f; if (!plaster && t > 0.15f) { plaster = true; Trickle(hole + p.up * 0.42f + way * 0.08f); Trickle(hole + p.up * 0.38f + way * 0.08f + right * 0.35f); }
                var a = t * 5.3f; Vector3 Hand(float side, float ph) => hole + right * (side * (0.21f + 0.07f * Mathf.Sin(a * 0.7f + ph))) + p.up * (0.09f * Mathf.Sin(a + ph * 1.7f)) + way * (Mathf.Lerp(-0.12f, 0.34f, k) + 0.12f * Mathf.Sin(a * 1.3f + ph)); Guest.Body.Watch(_eye); Guest.Body.Hold(Hand(-1f, 0f), Hand(1f, 2.1f), (way - p.up * (0.25f + 0.3f * Mathf.Sin(a))).normalized, p.up, 1f); yield return null;
            }
        }

        // ---- somebody runs on the floor above

        bool FindCeiling()
        {
            if (!Physics.Raycast(_eye, Vector3.up, out var h, 5.5f, Layers.SightMask, QueryTriggerInteraction.Ignore) || h.distance < 0.6f || _eye.y > 5.4f) return false; var side = Vector3.Cross(Vector3.up, Flat(_look)).normalized * (Random.value < 0.5f ? 1f : -1f); var mid = _eye + Flat(_look).normalized * 2.6f; mid.y = h.point.y; _spot = mid - side * 3.2f; _to = mid + side * 3.2f; _place = Code(mid); return Away(mid, 2f);
        }
        IEnumerator Steps()
        {
            Services.Audio.PlayAt(WhCues.ScareRun, (_spot + _to) * 0.5f + Vector3.up * 0.4f); var side = Vector3.Cross(Vector3.up, (_to - _spot).normalized) * 0.14f; for (var i = 0; i < 8 && !Broken; i++) { var p = Vector3.Lerp(_spot, _to, (i + Random.Range(-0.35f, 0.35f)) / 7f) + side * (i % 2 == 0 ? 1f : -1f) * Random.Range(0.6f, 1.8f) + Vector3.down * 0.5f; if (Physics.Raycast(p, Vector3.up, out var h, 1.2f, Layers.SightMask, QueryTriggerInteraction.Ignore)) Trickle(h.point + Vector3.down * 0.01f); Push(p, 5f, 0.1f + 0.03f * i); yield return new WaitForSeconds(0.24f); }
            yield return new WaitForSeconds(2f);
        }

        // ---- doors

        IEnumerator Door()
        {
            var m = _piece.mover; var home = m.localRotation; Services.Audio.PlayAt(WhCues.LampSwing, _piece.Middle, 0f); var open = Random.Range(14f, 22f); for (var t = 0f; t < 1.6f; t += Time.deltaTime) { m.localRotation = home * Quaternion.Euler(0f, -open * Mathf.SmoothStep(0f, 1f, t / 1.6f), 0f); yield return null; } for (var t = 0f; t < 1.1f && !Broken; t += Time.deltaTime) yield return null;
            var shut = Quaternion.identity; var was = m.localRotation; for (var t = 0f; t < 0.16f; t += Time.deltaTime) { m.localRotation = Quaternion.Slerp(was, shut, t * t / 0.0256f); yield return null; } m.localRotation = shut; Services.Audio.PlayAt(WhCues.ScareDoor, _piece.Middle, 1f, 0.95f); Services.Vfx.Dust(SurfaceType.Wood, _piece.Middle + _piece.transform.forward * 0.1f, _piece.transform.forward, 0.8f); Push(_spot, 6f, 0.3f);
            yield return new WaitForSeconds(20f); for (var t = 0f; t < 5f; t += Time.deltaTime) { m.localRotation = Quaternion.Slerp(shut, home, t / 5f); yield return null; }
        }
        bool FindGate()
        {
            foreach (var g in _mode.Gates) { if (!g || g.IsOpen) continue; var p = g.transform.position + Vector3.up * 1.3f; var d = Vector3.Distance(p, _eye); if (d < 2f || d > 9f || Mathf.Abs(p.y - _eye.y) > 1.5f || Code(p) == Mind.LastPlace || Off(p) > 70f || !Away(p, 2.5f)) continue; _gate = g; _spot = p; _place = Code(p); return true; }
            return false;
        }
        IEnumerator Knock()
        {
            // The leaves hang under the marker: they jump a finger's breadth with every blow, and stand as before afterwards.
            MapMarker marker = null; foreach (var m in MapMarker.Find(MarkerType.ZmDoor)) if ((m.transform.position - _gate.transform.position).sqrMagnitude < 0.05f) marker = m; Services.Audio.PlayAt(WhCues.ScareKnock, _spot); if (!marker) { yield return new WaitForSeconds(2f); yield break; } var n = marker.transform.childCount; var home = new Vector3[n]; for (var i = 0; i < n; i++) home[i] = marker.transform.GetChild(i).localPosition; var side = Vector3.Dot(_eye - _spot, marker.transform.forward) > 0 ? 1f : -1f;
            for (var t = 0f; t < 1.9f && !_gate.IsOpen; t += Time.deltaTime) { var beat = t / 0.55f; var k = beat < 3f ? Mathf.Exp(-(beat - Mathf.Floor(beat)) * 14f) : 0f; for (var i = 0; i < n; i++) marker.transform.GetChild(i).localPosition = home[i] + Vector3.forward * (side * 0.022f * k); yield return null; } if (!_gate.IsOpen) for (var i = 0; i < n; i++) marker.transform.GetChild(i).localPosition = home[i];
        }

        // ---- small things in the room

        IEnumerator Chair() { var p = _piece; p.Kick = 1f; p.loop = null; Services.Audio.PlayAt(WhCues.ScareShadow, p.Middle, 0.5f); for (var t = 0f; t < 8f; t += Time.deltaTime) { if ((p.Middle - _eye).sqrMagnitude < 5f || Broken) { p.Kick = 0f; p.mover.localRotation = Quaternion.identity; break; } yield return null; } }
        IEnumerator Candles() { StartCoroutine(Gutter(_piece)); Services.Audio.PlayAt(WhCues.ScareBreath, _piece.Middle); yield return new WaitForSeconds(3f); }
        /// <summary>Blown out by nobody. They catch again after a while.</summary>
        IEnumerator Gutter(DreadPiece p) { if (p.Level < 1f) yield break; for (var t = 0f; t < 0.5f; t += Time.deltaTime) { p.Flames(1f - t * 2f * (0.8f + 0.4f * Random.value)); yield return null; } p.Flames(0f); yield return new WaitForSeconds(Random.Range(7f, 11f)); for (var t = 0f; t < 1.5f; t += Time.deltaTime) { p.Flames(Mathf.Clamp01(t / 1.5f)); yield return null; } p.Flames(1f); }

        /// <summary>Behind his back it has turned: a chair, a shape under a dust sheet. A little, and always towards him.</summary>
        IEnumerator Moved() { var p = _piece; var m = p.mover; var to = Quaternion.LookRotation(Flat(_eye - m.position)); m.rotation = Quaternion.RotateTowards(m.rotation, to, Random.Range(28f, 65f)); var on = p.transform.position + Flat(_eye - p.transform.position).normalized * 0.22f; if (p.after == null && p.before) m.position = new Vector3(on.x, m.position.y, on.z); yield break; }
        /// <summary>Rail after rail, from the far end towards him, as if somebody walked along behind the coats.</summary>
        IEnumerator Coats()
        {
            _row.Clear(); foreach (var p in DreadPiece.All) if (p.what == DreadPiece.What.Coats && (p.Middle - _piece.Middle).sqrMagnitude < 100f && Mathf.Abs(p.Middle.y - _eye.y) < 2.5f) _row.Add(p); _row.Sort((a, b) => (b.Middle - _eye).sqrMagnitude.CompareTo((a.Middle - _eye).sqrMagnitude));
            foreach (var p in _row) { if (Broken) break; p.Kick = 1f; Services.Audio.PlayAt(WhCues.Curtain, p.Middle, 0f); Services.Audio.PlayFootstep(SurfaceType.Wood, p.Middle + Vector3.down, 0.5f, false); yield return new WaitForSeconds(0.55f); } yield return new WaitForSeconds(1f);
        }
        readonly List<DreadPiece> _row = new();

        // ---- in the tunnel: the lamps he has passed go out, one after the other, and come nearer

        bool FindDark()
        {
            if (_mode.HeroZone != "tunnel" || LampsLocked) return false; _lamps.Clear(); foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) { if (l.type == LightType.Directional || !l.isActiveAndEnabled || l.intensity < 0.05f || l.bakingOutput.lightmapBakeType == LightmapBakeType.Baked) continue; var d = l.transform.position - _eye; if (Mathf.Abs(d.y) > 3f || d.sqrMagnitude > 30f * 30f || Vector3.Dot(Flat(d).normalized, Flat(_look).normalized) > 0.1f) continue; _lamps.Add((l, l.intensity, d.sqrMagnitude)); } if (_lamps.Count < 2) return false; _lamps.Sort((a, b) => b.d.CompareTo(a.d)); _spot = _lamps[^1].l.transform.position; _place = Code(_spot); return true;
        }
        readonly List<(Light l, float full, float d)> _lamps = new();
        IEnumerator LampsBehind()
        {
            foreach (var (l, _, _) in _lamps) { if (Broken || LampsLocked) break; if (l) { l.intensity = 0f; Services.Audio.PlayAt(Cues.ZmRelay, l.transform.position, 0.9f, 0.8f); } yield return new WaitForSeconds(0.6f); }
            Sink(2.6f, 0.9f); for (var t = 0f; t < 4f && !LampsLocked && !Broken; t += Time.deltaTime) yield return null; foreach (var (l, full, _) in _lamps) if (l) l.intensity = full; Services.Audio.PlayAt(WhCues.LampsBack, _spot);
        }

        const int BreathShape = 0;
        IEnumerator SheetBreath()
        {
            var p = _piece; p.Seen = true; var s = p.before ? p.before.GetComponent<SkinnedMeshRenderer>() : null; if (!s) yield break; Services.Audio.PlayAt(WhCues.ScareBreath, p.Middle, 0.7f); for (var t = 0f; t < 6.4f; t += Time.deltaTime) { var k = Mathf.Sin(t / 3.2f * Mathf.PI * 2f - Mathf.PI * 0.5f) * 0.5f + 0.5f; s.SetBlendShapeWeight(BreathShape, k * 100f * Mathf.Clamp01((6.4f - t) * 2f)); if (Broken) break; yield return null; } s.SetBlendShapeWeight(BreathShape, 0f);
        }
        IEnumerator SheetGone() { if (_piece.after) { _piece.before.SetActive(false); _piece.after.SetActive(true); } _piece.what = DreadPiece.What.Still; yield break; }
        IEnumerator Painting()
        {
            var p = _piece; if (p.after) { var gone = p.before.activeSelf; p.before.SetActive(!gone); p.after.SetActive(gone); } var until = Time.time + 25f; while (Time.time < until) { if (Sees(p.Middle + p.transform.forward * 0.2f, 24f) && (p.Middle - _eye).sqrMagnitude < 49f) { yield return new WaitForSeconds(0.5f); if (HouseMood.MayScare) { HouseMood.LastScare = Time.time; Services.Audio.PlayAt(WhCues.ScareBreath, p.Middle, 0.8f); } break; } if (Broken) break; yield return null; }
        }
    }
}
