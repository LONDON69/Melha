using UnityEngine;

namespace Melha
{
    /// <summary>A grumpy ant. Walks back and forth. Jump on its head!</summary>
    public class Ant : MonoBehaviour
    {
        public Vector3 walk = new Vector3(4f, 0f, 0f); public float speed = 3f, damage = 20f; public Transform visual;
        Vector3 basePos, scale0; float t, dead = -1f; Quaternion rot0;
        void Awake() { basePos = transform.position; scale0 = visual.localScale; rot0 = Quaternion.Euler(0f, 180f, 0f) * visual.rotation; }
        void Update()
        {
            if (dead >= 0f)
            {
                dead += Time.deltaTime; visual.localScale = Vector3.Scale(scale0, new Vector3(1.4f, 0.15f, 1.4f)) * Mathf.Clamp01(1.6f - dead * 2f);
                if (dead > 0.8f) Destroy(gameObject); return;
            }
            float len = walk.magnitude * 2f; t += speed * Time.deltaTime;
            float a = Mathf.PingPong(t, len) - len * 0.5f, dir = Mathf.Repeat(t, len * 2f) < len ? 1f : -1f; Vector3 n = walk.normalized;
            transform.position = basePos + n * a + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.1f);
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(n * dir) * rot0, 10f * Time.deltaTime);
        }
        void OnTriggerEnter(Collider c) { Touch(c); }
        void OnTriggerStay(Collider c) { Touch(c); }
        void Touch(Collider c)
        {
            var p = c.GetComponent<PlayerController>(); if (!p || dead >= 0f) return;
            var gm = GameManager.I; if (gm.State != GameState.Playing) return;
            if (p.VelocityY < -1f && !p.Grounded && p.transform.position.y > basePos.y + 0.45f)
            {
                dead = 0f; p.Bounce(11f); gm.Play(gm.clipStomp, 0.9f); gm.cam.Shake(0.12f);
                FX.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.4f, 0.3f), 20, 5f, 0.35f, 0.7f, 0.8f);
            }
            else if (!gm.Invulnerable)
            {
                gm.Damage(damage, "The ants got you!");
                Vector3 d = p.transform.position - transform.position; d.y = 0f; p.Push(d.normalized * 13f + Vector3.up * 3f);
            }
        }
    }
}
