using UnityEngine;

namespace Melha
{
    public class Puddle : MonoBehaviour
    {
        public float life = 2.8f, damagePerSecond = 20f;
        float t;

        void Update()
        {
            t += Time.deltaTime;
            float k = 1f - t / life;
            transform.localScale = Vector3.one * Mathf.Max(0.01f, k);
            if (t >= life) Destroy(gameObject);
        }

        void OnTriggerStay(Collider c)
        {
            if (c.GetComponent<PlayerController>() && GameManager.I)
                GameManager.I.Damage(damagePerSecond * Time.deltaTime, "You stepped in a puddle and melted!", true);
        }
    }
}
