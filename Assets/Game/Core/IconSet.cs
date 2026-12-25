using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Pictograms by name, for hints in any module: IconSet.Get("pad_press"). One asset at Resources/IconSet, built by the UI module. White, so tint them.
    /// Trackpad gestures, 3:2 wide: pad_look (one finger) pad_aim (second finger down) pad_press pad_deep (press harder) pad_tap pad_tap2 (two-finger tap) pad_spread pad_flick pad_edge pad_scroll pad_empty.
    /// Square: mouse_left mouse_right mouse_wheel, stand crouch prone slide, frag sticky flash smoke knife headshot explosion death fire, recon mortar gunship nuke, check lock star chevron.
    /// In colour: medal_{id}, perk_{id}, power_{id} with the ids from Interface.cs.
    /// </summary>
    public class IconSet : ScriptableObject
    {
        public Sprite[] sprites = Array.Empty<Sprite>();
        static Dictionary<string, Sprite> _map;

        /// <summary>Null when there is no such icon.</summary>
        public static Sprite Get(string name)
        {
            if (_map == null)
            {
                _map = new Dictionary<string, Sprite>(); var set = Resources.Load<IconSet>("IconSet");
                if (set) foreach (var s in set.sprites) if (s) _map[s.name] = s;
            }
            return name != null && _map.TryGetValue(name, out var hit) ? hit : null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => _map = null;
    }
}
