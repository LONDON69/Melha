using UnityEngine;

namespace Melha
{
    /// <summary>A rolling pin that sweeps around. Jump over it.</summary>
    public class Spinner : MonoBehaviour
    {
        public float degreesPerSecond = 110f, damage = 20f;
        void Update() { transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World); }
        void OnTriggerStay(Collider c)
        {
            var p = c.GetComponent<PlayerController>(); var gm = GameManager.I; if (!p || gm.Invulnerable) return;
            gm.Damage(damage, "Flattened by the rolling pin!");
            Vector3 d = p.transform.position - transform.position; d.y = 0f; Vector3 side = Vector3.Cross(Vector3.up, d.normalized) * Mathf.Sign(degreesPerSecond);
            p.Push(side * 12f + Vector3.up * 4f);
        }
    }
}
