using UnityEngine;

namespace Melha
{
    /// <summary>Slides between two points. Carries the player (see PlayerController).</summary>
    [DefaultExecutionOrder(-50)]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 offset = new Vector3(6f, 0f, 0f); public float period = 4f, phase;
        public Vector3 Delta { get; private set; }
        Vector3 basePos; float t;
        void Awake() { basePos = transform.position; t = phase * period; }
        void Update()
        {
            t += Time.deltaTime;
            Vector3 p = basePos + offset * (0.5f - 0.5f * Mathf.Cos(t / period * Mathf.PI * 2f));
            Delta = p - transform.position; transform.position = p;
        }
    }
}
