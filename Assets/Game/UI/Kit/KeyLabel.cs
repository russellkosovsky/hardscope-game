using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The name of a key in plain type, for the corner of a button. Follows the device in use.</summary>
    public class KeyLabel : MonoBehaviour
    {
        TextMeshProUGUI _text; string _action; int _version = -1;
        public static KeyLabel Make(TextMeshProUGUI text, string action) { var k = text.gameObject.AddComponent<KeyLabel>(); k._text = text; k._action = action; k.Update(); return k; }
        void Update() { if (_version == InputHints.Version) return; _version = InputHints.Version; _text.text = InputHints.Key(_action); }
    }
}
