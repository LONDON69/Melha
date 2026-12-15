using UnityEngine;

namespace Melha
{
    /// <summary>The blender: spinning blades and a vortex that pulls the player in.</summary>
    public class MixerVortex : MonoBehaviour
    {
        public Transform blades;
        public float radius = 15f, pullStrength = 7.5f, killRadius = 6.6f;

        void Start()
        {
            FX.Loop(transform.position + Vector3.up * 1f, new Color(0.85f, 0.9f, 1f), radius * 0.7f, 10f, transform, swirl: true);
        }

        void Update()
        {
            if (blades) blades.RotateAround(transform.position, Vector3.up, 1400f * Time.deltaTime);
            var gm = GameManager.I;
            if (!gm || gm.State != GameState.Playing || !gm.player) return;
            Vector3 d = transform.position - gm.player.transform.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist < radius)
            {
                float k = 1f - dist / radius;
                Vector3 n = d / Mathf.Max(0.01f, dist);
                gm.player.pull += n * pullStrength * (0.3f + k) + Vector3.Cross(Vector3.up, n) * pullStrength * 0.5f * k;
            }
            if (dist < killRadius && gm.player.transform.position.y < transform.position.y + 8f)
                gm.Damage(1000f, "You got sucked into the blender!", true);
        }
    }
}
