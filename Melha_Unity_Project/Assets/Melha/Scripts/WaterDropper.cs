using UnityEngine;

namespace Melha
{
    /// <summary>Spawns water drops from a tap.</summary>
    public class WaterDropper : MonoBehaviour
    {
        public Transform emitter;
        public GameObject dropTemplate;
        public float interval = 1.6f, spread = 1.4f, damage = 34f;
        public Material puddleMat, shadowMat;
        float t;

        void Start() { t = Random.Range(0.2f, interval); }

        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0f) return;
            t = interval * Random.Range(0.7f, 1.3f);
            Vector3 p = emitter.position + new Vector3(Random.Range(-spread, spread), 0f, Random.Range(-spread, spread));
            var d = Instantiate(dropTemplate, p, dropTemplate.transform.rotation);
            d.GetComponent<FallingDrop>().dropper = this;
            d.SetActive(true);
        }
    }
}
