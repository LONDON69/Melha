using UnityEngine;

namespace Melha
{
    /// <summary>Sugar crystal: spins, bobs and heals a little.</summary>
    public class SugarPickup : MonoBehaviour
    {
        public float spin = 90f, bob = 0.25f;
        Vector3 basePos; float phase;

        void Start() { basePos = transform.position; phase = Random.value * 6f; }

        void Update()
        {
            transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.2f + phase) * bob);
        }

        void OnTriggerEnter(Collider c)
        {
            if (!c.GetComponent<PlayerController>()) return;
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) return;
            gm.AddSugar(transform.position);
            FX.Burst(transform.position, new Color(1f, 0.88f, 0.5f), 22, 5f, 0.3f, 0.7f, 0.4f);
            Destroy(gameObject);
        }
    }
}
