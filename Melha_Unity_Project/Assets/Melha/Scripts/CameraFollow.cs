using UnityEngine;

namespace Melha
{
    /// <summary>Mobile-style chase camera: always behind the hero, looks ahead, follows height softly.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float distance = 11.5f, pitch = 30f, lookAhead = 3f;
        Vector3 focus, vel; float shake, yaw, orbit, zoom = 1f;

        void Start() { Snap(); }

        public void Snap()
        {
            if (!target) return;
            focus = target.position; vel = Vector3.zero; Place();
        }

        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        void Place()
        {
            Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = focus + Vector3.up * 1.2f + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (lookAhead * zoom) - q * Vector3.forward * (distance * zoom);
            transform.rotation = q;
            if (shake > 0f) transform.position += Random.insideUnitSphere * shake;
        }

        void LateUpdate()
        {
            if (!target) return;
            var gm = GameManager.I; float dt = Time.deltaTime;
            bool done = gm && (gm.State == GameState.Won || gm.State == GameState.Lost);
            zoom = Mathf.Lerp(zoom, done ? 0.7f : 1f, 3f * dt);
            if (gm && gm.State == GameState.Won) { orbit += dt; yaw = Mathf.Sin(orbit * 0.6f) * 24f; }
            Vector3 want = target.position; want.x *= 0.75f; want.y = Mathf.Max(want.y, gm ? gm.fallY + 3f : want.y);
            focus = Vector3.SmoothDamp(focus, want, ref vel, 0.13f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.2f);
            Place();
        }
    }
}
