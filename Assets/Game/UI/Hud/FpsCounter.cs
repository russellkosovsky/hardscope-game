using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Frames a second, and with other people how long a word to the host and back takes.</summary>
    public class FpsCounter : HudPart
    {
        readonly TextMeshProUGUI _t; int _frames; float _time, _worst;
        public FpsCounter(RectTransform parent) { _t = Ui.Text(parent, "Fps", "", 17, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true); _t.Place(Ui.TopLeft, new Vector2(Style.Margin, -14), new Vector2(200, 18)); _t.enabled = false; }
        public override void Tick(float dt)
        {
            var on = GameSettings.Data.showFps; if (_t.enabled != on) _t.enabled = on; if (!on) return; _frames++; _time += Time.unscaledDeltaTime; _worst = Mathf.Max(_worst, Time.unscaledDeltaTime); if (_time < 0.5f) return; var ping = Online.Guest && Online.Current.Me is { } me ? me.Ping : 0; if (ping > 0) _t.SetText("{0} fps, slowest {1:1} ms, ping {2} ms", Mathf.RoundToInt(_frames / _time), _worst * 1000, ping); else _t.SetText("{0} fps, slowest {1:1} ms", Mathf.RoundToInt(_frames / _time), _worst * 1000); _frames = 0; _time = _worst = 0;
        }
    }
}
