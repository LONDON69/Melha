using UnityEngine;

namespace Melha
{
    /// <summary>Sugar crystal: spins, bobs and heals a little.</summary>
    public class SugarPickup : MonoBehaviour
    {
        public float spin = 90f, bob = 0.25f;
        Vector3 basePos; float phase; bool magnet;

        void Start() { basePos = transform.position; phase = Random.value * 6f; }

        void Update()
        {
            if (magnet) { var pl = GameManager.I.player.transform.position + Vector3.up * 0.5f; transform.position = Vector3.MoveTowards(transform.position, pl, 20f * Time.deltaTime); if ((pl - transform.position).sqrMagnitude < 0.2f) Take(); return; }
            transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.2f + phase) * bob);
        }

        void OnTriggerEnter(Collider c)
        {
            var gm = GameManager.I;
            if (c.GetComponent<PlayerController>() && gm && gm.State == GameState.Playing) magnet = true;   // fly to the hero
        }

        void Take()
        {
            GameManager.I.AddSugar(transform.position);
            FX.Burst(transform.position, new Color(1f, 0.88f, 0.5f), 14, 4f, 0.28f, 0.6f, 0.4f);
            Destroy(gameObject);
        }
    }
}
