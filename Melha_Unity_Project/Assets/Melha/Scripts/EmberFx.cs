using UnityEngine;

namespace Melha
{
    /// <summary>Glowing sparks that rise from the bottom of the oven.</summary>
    public class EmberFx : MonoBehaviour
    {
        public float radius = 20f, rate = 14f;
        void Start() { FX.Loop(transform.position, new Color(1f, 0.5f, 0.15f), radius, rate, transform, false, 5f, 2.5f); }
    }
}
