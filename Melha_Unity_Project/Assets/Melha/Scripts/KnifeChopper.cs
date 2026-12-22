using UnityEngine;

namespace Melha
{
    /// <summary>A knife that chops up and down. Pass under it while it is up.</summary>
    public class KnifeChopper : MonoBehaviour
    {
        public float upHeight = 6f, waitUp = 1.5f, downTime = 0.12f, holdDown = 0.5f, upTime = 0.75f;
        public float offset, damage = 45f;
        Vector3 basePos; float t, h = 1f;
        bool wasDown;

        void Start() { basePos = transform.position; t = offset; }

        void Update()
        {
            t += Time.deltaTime;
            float cycle = waitUp + downTime + holdDown + upTime;
            float c = Mathf.Repeat(t, cycle);
            if (c < waitUp) h = 1f;
            else if (c < waitUp + downTime) h = 1f - (c - waitUp) / downTime;
            else if (c < waitUp + downTime + holdDown) h = 0f;
            else { float k = (c - waitUp - downTime - holdDown) / upTime; h = k * k * (3f - 2f * k); }
            transform.position = basePos + Vector3.up * (h * upHeight);

            bool down = h <= 0.001f;
            if (down && !wasDown)
            {
                FX.Burst(basePos + Vector3.up * 0.2f, new Color(0.75f, 0.55f, 0.35f), 14, 4f, 0.25f, 0.5f, 1.5f);
                var gm = GameManager.I;
                if (gm && gm.player && gm.cam && gm.State == GameState.Playing && Vector3.Distance(gm.player.transform.position, basePos) < 18f) gm.cam.Shake(0.15f);
            }
            wasDown = down;
        }

        void OnTriggerStay(Collider c)
        {
            var p = c.GetComponent<PlayerController>();
            if (!p || h > 0.35f) return;
            var gm = GameManager.I;
            if (!gm || gm.Invulnerable) return;
            gm.Damage(damage, "Chopped by the knife!");
            float dir = Mathf.Sign(p.transform.position.z - basePos.z);
            if (dir == 0f) dir = -1f;
            p.Push(new Vector3(0f, 3f, dir * 14f));
        }
    }
}
