using UnityEngine;

namespace Melha
{
    public class RollingCan : MonoBehaviour
    {
        public float speed = 11f, length = 40f, radius = 1f, damage = 25f; public Transform visual; float gone, fall;
        void Update()
        {
            float d = speed * Time.deltaTime; gone += d; transform.position += Vector3.back * d; visual.Rotate(Vector3.right, -d / radius * Mathf.Rad2Deg, Space.World);
            if (gone > length) { fall += 30f * Time.deltaTime; transform.position += Vector3.down * fall * Time.deltaTime; if (gone > length + 30f) Destroy(gameObject); }
        }
        void OnTriggerStay(Collider c)
        {
            var p = c.GetComponent<PlayerController>(); var gm = GameManager.I; if (!p || gm.Invulnerable) return;
            gm.Damage(damage, "Run over by a tin can!"); p.Push(new Vector3(Mathf.Sign(p.transform.position.x - transform.position.x) * 6f, 4f, -9f));
        }
    }
}
