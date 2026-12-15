using UnityEngine;

namespace Melha
{
    /// <summary>Makes a UI text gently pulse.</summary>
    public class Blink : MonoBehaviour
    {
        UnityEngine.UI.Graphic g;
        void Awake() { g = GetComponent<UnityEngine.UI.Graphic>(); }
        void Update()
        {
            if (!g) return;
            var c = g.color; c.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.5f)); g.color = c;
        }
    }
}
