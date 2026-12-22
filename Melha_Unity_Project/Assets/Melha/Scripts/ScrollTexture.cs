using UnityEngine;

namespace Melha
{
    /// <summary>Moves a surface texture: water ripples and glowing embers.</summary>
    public class ScrollTexture : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.01f, 0.02f); Material m;
        void Start() { m = GetComponent<Renderer>().material; }
        void Update() { m.SetTextureOffset("_BaseMap", speed * Time.time); }
    }
}
