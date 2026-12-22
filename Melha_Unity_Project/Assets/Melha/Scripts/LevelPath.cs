using UnityEngine;

namespace Melha
{
    /// <summary>The intended route through a level. The automatic tester follows it to prove the level can be finished.</summary>
    public class LevelPath : MonoBehaviour
    {
        [System.Serializable] public class Point { public Transform on; public Vector3 pos; public bool jump, bounce; public Vector3 World => on ? on.position + pos : pos; }
        public System.Collections.Generic.List<Point> points = new System.Collections.Generic.List<Point>();
    }
}
