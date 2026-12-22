using UnityEngine;

namespace Melha
{
    /// <summary>A cookie that shakes, falls when stepped on, and grows back.</summary>
    public class Crumbler : MonoBehaviour
    {
        public float delay = 0.75f, back = 3f;
        Vector3 basePos, baseScale; float t = -1f; Collider[] cols; bool fallen;
        void Awake() { basePos = transform.position; baseScale = transform.localScale; cols = GetComponentsInChildren<Collider>(); }
        public void Step() { if (t < 0f) { t = 0f; var gm = GameManager.I; gm.Play(gm.clipCrumble, 0.5f); } }
        void Update()
        {
            if (t < 0f) return;
            t += Time.deltaTime;
            if (t < delay) transform.position = basePos + new Vector3(Mathf.Sin(t * 70f), 0f, Mathf.Cos(t * 57f)) * 0.07f;
            else if (t < delay + back)
            {
                if (!fallen) { fallen = true; foreach (var c in cols) c.enabled = false; FX.Burst(basePos, new Color(0.8f, 0.55f, 0.3f), 16, 4f, 0.35f, 0.7f, 1.2f); }
                float k = t - delay; transform.position = basePos + Vector3.down * (14f * k * k);
            }
            else
            {
                float k = Mathf.Clamp01((t - delay - back) / 0.3f); transform.position = basePos; transform.localScale = baseScale * Mathf.Max(0.01f, k);
                if (k >= 1f) { foreach (var c in cols) c.enabled = true; fallen = false; t = -1f; }
            }
        }
    }
}
