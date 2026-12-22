using UnityEngine;

namespace Melha
{
    /// <summary>Sends tin cans rolling towards the player in three lanes.</summary>
    public class CanRoller : MonoBehaviour
    {
        public GameObject template; public float interval = 1.5f, speed = 11f, length = 40f, laneWidth = 3f; float t; int last;
        void Update()
        {
            var gm = GameManager.I; if (!gm || gm.State != GameState.Playing) return;
            float dz = transform.position.z - gm.player.transform.position.z; if (dz > length + 14f || dz < -2f) return;
            t -= Time.deltaTime; if (t > 0f) return; t = interval;
            int lane = Random.Range(-1, 2); if (lane == last) lane = (lane + 2) % 3 - 1; last = lane;
            var g = Instantiate(template, transform.position + new Vector3(lane * laneWidth, 0f, 0f), template.transform.rotation);
            var r = g.GetComponent<RollingCan>(); r.speed = speed; r.length = length; g.SetActive(true);
        }
    }
}
