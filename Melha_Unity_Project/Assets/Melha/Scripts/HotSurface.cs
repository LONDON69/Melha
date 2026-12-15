using UnityEngine;

namespace Melha
{
    /// <summary>Hot frying pan. Standing on it burns salt every second.</summary>
    public class HotSurface : MonoBehaviour
    {
        public float damagePerSecond = 26f;
        public Renderer glowRenderer;
        Material mat;

        void Start()
        {
            if (glowRenderer) mat = glowRenderer.material;
            FX.Loop(transform.position + Vector3.up * 0.5f, new Color(1f, 0.55f, 0.2f), 9f, 6f, transform);
        }

        void Update()
        {
            if (!mat) return;
            float k = 0.6f + 0.4f * Mathf.Sin(Time.time * 3f);
            mat.SetColor("_EmissionColor", new Color(1f, 0.25f, 0.05f) * (0.35f * k));
        }
    }
}
