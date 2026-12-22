using UnityEngine;

namespace Melha
{
    /// <summary>A squishy sponge that throws the player up.</summary>
    public class BouncePad : MonoBehaviour
    {
        public float power = 18f; public Transform visual;
        Vector3 s0; float squash;
        void Awake() { s0 = visual.localScale; }
        void Update() { squash = Mathf.Lerp(squash, 0f, 7f * Time.deltaTime); float w = Mathf.Sin(Time.time * 22f) * squash * 0.35f; visual.localScale = Vector3.Scale(s0, new Vector3(1f + squash * 0.25f, 1f - squash * 0.6f + w, 1f + squash * 0.25f)); }
        void OnTriggerEnter(Collider c) { Hit(c); }
        void OnTriggerStay(Collider c) { Hit(c); }
        void Hit(Collider c)
        {
            var p = c.GetComponent<PlayerController>(); if (!p || p.VelocityY > 1f) return;
            p.Bounce(power); squash = 1f; var gm = GameManager.I; gm.Play(gm.clipBounce, 0.8f);
            FX.Burst(p.transform.position, new Color(0.9f, 1f, 1f), 16, 4f, 0.3f, 0.6f, -0.1f);
        }
    }
}
