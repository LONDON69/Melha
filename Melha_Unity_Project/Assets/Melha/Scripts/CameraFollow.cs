using UnityEngine;

namespace Melha
{
    /// <summary>Third-person orbit camera that never goes through walls.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float distance = 7.5f;
        public float height = 1.3f;
        public float sensitivity = 0.12f;
        public float minPitch = -10f, maxPitch = 65f;
        public LayerMask collisionMask = ~(1 << 2);

        public float Yaw { get; private set; }
        float pitch = 20f;
        Vector3 vel;
        float shake;

        void Start()
        {
            if (target) transform.position = Want(target.position + Vector3.up * height, distance);
        }

        public void ResetView() { Yaw = 0f; pitch = 20f; }

        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        Vector3 Want(Vector3 focus, float d)
        {
            return focus + Quaternion.Euler(pitch, Yaw, 0f) * Vector3.back * d;
        }

        void LateUpdate()
        {
            if (!target) return;
            var gm = GameManager.I;
            float dt = Time.deltaTime;
            float dist = distance;

            if (gm && gm.State == GameState.Title)
            {
                Yaw += 9f * dt; pitch = 14f; dist = distance * 1.15f;
            }
            else if (gm && gm.State == GameState.Playing && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = Inputs.Look();
                Yaw += look.x * sensitivity;
                pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
            }
            else if (gm && (gm.State == GameState.Won || gm.State == GameState.Lost))
            {
                Yaw += 14f * dt; dist = distance * 0.8f;
            }

            Vector3 focus = target.position + Vector3.up * height;
            Vector3 dir = Quaternion.Euler(pitch, Yaw, 0f) * Vector3.back;
            if (Physics.SphereCast(focus, 0.3f, dir, out RaycastHit hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(1.2f, hit.distance - 0.1f);

            Vector3 want = focus + dir * dist;
            transform.position = Vector3.SmoothDamp(transform.position, want, ref vel, 0.06f);
            transform.rotation = Quaternion.LookRotation(focus - transform.position);

            if (shake > 0f)
            {
                transform.position += Random.insideUnitSphere * shake;
                shake = Mathf.MoveTowards(shake, 0f, dt * 2f);
            }
        }
    }
}
