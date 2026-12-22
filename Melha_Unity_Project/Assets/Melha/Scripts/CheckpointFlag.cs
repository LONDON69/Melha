using UnityEngine;

namespace Melha
{
    public class CheckpointFlag : MonoBehaviour
    {
        public Renderer cloth; public Material onMat; public Transform visual; bool used; float pop;
        void Update() { pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 1.6f); visual.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 2f) * 8f + pop * 720f, 0f); }
        void OnTriggerEnter(Collider c)
        {
            if (used || !c.GetComponent<PlayerController>()) return;
            used = true; pop = 1f; cloth.sharedMaterial = onMat; GameManager.I.Checkpoint(new Vector3(transform.position.x * 0.4f, transform.position.y, transform.position.z));
            FX.Burst(transform.position + Vector3.up * 2f, new Color(0.5f, 1f, 0.6f), 26, 5f, 0.35f, 0.9f, 0.5f);
        }
    }
}
