using UnityEngine;

namespace Melha
{
    /// <summary>Gas flame that turns on and off. It glows before it fires.</summary>
    public class FlameJet : MonoBehaviour
    {
        public float period = 3f, onTime = 1.2f, offset, damage = 30f; public Transform flame; public Renderer burner; public Light glow;
        float t; Material mat; bool on; Vector3 s0;
        void Start() { t = offset; s0 = flame.localScale; mat = burner.material; mat.EnableKeyword("_EMISSION"); }
        void Update()
        {
            t += Time.deltaTime; float c = Mathf.Repeat(t, period); bool now = c < onTime; float warn = Mathf.Clamp01((c - (period - 0.7f)) / 0.7f);
            var gm = GameManager.I;
            if (now && !on) gm.PlayAt(gm.clipFire, transform.position, 0.45f);
            on = now; float k = on ? Mathf.Clamp01(Mathf.Min(c / 0.12f, (onTime - c) / 0.15f)) : 0f;
            flame.gameObject.SetActive(k > 0.02f);
            flame.localScale = Vector3.Scale(s0, new Vector3(1f, k * (0.9f + 0.15f * Mathf.Sin(Time.time * 31f)), 1f)); flame.Rotate(0f, 400f * Time.deltaTime, 0f, Space.World);
            mat.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.08f) * (on ? 3f : 0.15f + warn * 2.2f * (0.6f + 0.4f * Mathf.Sin(Time.time * 30f))));
            if (glow) glow.intensity = on ? 6f : warn * 2f;
        }
        void OnTriggerStay(Collider c) { if (on && c.GetComponent<PlayerController>()) GameManager.I.Damage(damage, "Too hot! The flames got you!"); }
    }
}
