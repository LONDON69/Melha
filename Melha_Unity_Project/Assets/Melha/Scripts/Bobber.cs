using UnityEngine;

namespace Melha
{
    /// <summary>Gentle floating for decoration.</summary>
    public class Bobber : MonoBehaviour
    {
        public float height = 0.3f, tilt = 3f, speed = 1f; Vector3 p; Quaternion r; float ph;
        void Start() { p = transform.position; r = transform.rotation; ph = p.x * 1.7f + p.z; }
        void Update() { float t = Time.time * speed + ph; transform.position = p + Vector3.up * Mathf.Sin(t) * height; transform.rotation = Quaternion.Euler(Mathf.Sin(t * 0.8f) * tilt, 0f, Mathf.Cos(t * 0.7f) * tilt) * r; }
    }
}
