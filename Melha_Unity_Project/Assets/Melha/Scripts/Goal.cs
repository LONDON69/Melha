using UnityEngine;

namespace Melha
{
    /// <summary>The salt shaker. Touch it to win.</summary>
    public class Goal : MonoBehaviour
    {
        public Transform glow;
        void Update()
        {
            if (glow) glow.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.time * 3f));
        }
        void OnTriggerEnter(Collider c)
        {
            if (c.GetComponent<PlayerController>() && GameManager.I) GameManager.I.Win();
        }
    }
}
